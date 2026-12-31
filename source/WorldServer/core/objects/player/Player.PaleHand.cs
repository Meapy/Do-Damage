using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Palemaster's pale hand (<Activate maxDistance impactDamage duration brim pull totalDamage
    // radius hops>RipSoul</Activate>, the Palemaster's grafts).
    //
    // The hand reaches for the enemy nearest where the Palemaster aims (within HandGrip of it, at
    // most `maxDistance` tiles off), and HandMs later closes: it strikes that enemy for
    // `impactDamage` and drags its soul out of it, up to `pull` tiles towards the Palemaster
    // (SoulSpot). The soul stands there for `duration` (PaleSoul.cs), and anyone's shot at it wounds
    // the body, against half its defense.
    //
    // `brim` damage through the soul before its time is up tears it: a burst of `totalDamage`, past
    // defense, on its body and every enemy within `radius` of that. Too slow, and it snaps back.
    // When its body dies first, the hand goes on to the nearest enemy's soul within HandLeap, up to
    // `hops` times a cast.
    //
    // There's no cooldown: mana paces it. Cast again on an enemy whose soul is already out, the hand
    // strikes again and drags the soul to the Palemaster's side as it is now: its time starts over
    // and its wounds stay. Cast on another, the first soul snaps back. An enemy has one soul out at
    // a time, so another Palemaster's hand only strikes it (PickBody takes one with its soul in, if
    // there is one).
    //
    // The untiered grafts: `onward` has the hand go on when a soul tears too, and `tearMp` pays the
    // Palemaster mana for each soul torn.
    //
    // Nothing invulnerable has its soul taken, nor walls, nor a boss's parts (HasSoul). A Palemaster
    // earns assist credit on what others hit the body for while its soul is out, as for a debuff.
    //
    // Its looks are the Rust client's (particles/soul.rs): a ShowEffect Relic with LOOK_SOUL in
    // pos2.y, SoulLookCode (what happens, and the graft's tier) in ObjectType, its colour
    // (GraftColors) and the Palemaster in SourceId.
    public partial class Player
    {
        public const int GraftSlotType = 140;
        public const int LOOK_SOUL = 138;
        // what happens: the hand flies from the Palemaster to the target (or pos1, when it finds
        // nobody) over Duration; it closes, and the target's soul goes to pos1 for Duration; the
        // soul at pos1 snaps back to the target; the soul at pos1 tears and bursts pos2.x across
        // the target's spot; the hand leaps from pos1 to the target over Duration
        public const int SoulHand = 0, SoulRip = 1, SoulSnap = 2, SoulTear = 3, SoulLeap = 4;

        public const float HandReach = 9, HandGrip = 3, HandLeap = 6;
        public const int HandMs = 180, LeapMs = 220;
        // a soul is dragged at least this far, and stops this far short of its Palemaster
        public const float PullMin = 1.5f, PullShort = 1.25f;

        // the grafts' colours by tier: withered grey-green, bone, ivory, grave-cold blue, gilt, the
        // Hollow Saint's rose, the Drowned Choir's teal, the Pale Court's violet, the Last Breath's
        // white; soul.rs knows them too
        public static readonly uint[] GraftColors =
        {
            0xFFA8B89A, 0xFFE0D8B8, 0xFFFFF4DC, 0xFF9CC8F0, 0xFFFFD878,
            0xFFFF9CB8, 0xFF5CE0D0, 0xFFB898FF, 0xFFE8F4FF,
        };

        private PaleSoul _soul;

        public static ushort SoulLookCode(int what, int tier) => (ushort)(what + 16 * Math.Clamp(tier, 0, 15));

        // Whether the hand can take this one's soul.
        public static bool HasSoul(Enemy e) =>
            !e.Dead && e.ObjectDesc.Enemy && !e.ObjectDesc.Static && e.PartOf == null && e.MaxHealth > 0 && e.Size > 0 && !PaleSoul.Shut(e);

        // Where a soul pulled from (bx, by) towards (px, py) comes to stand: `pull` tiles out, short of
        // the Palemaster, and before whatever stands in its way (`open`: whether a soul may stand there).
        public static Position SoulSpot(float bx, float by, float px, float py, float pull, Func<float, float, bool> open)
        {
            var (dx, dy) = (px - bx, py - by);
            var len = MathF.Sqrt(dx * dx + dy * dy);
            // right on top of it: straight down the map
            (dx, dy) = len < 0.05f ? (0, 1) : (dx / len, dy / len);
            var far = Math.Min(pull, Math.Max(PullMin, len - PullShort));
            var at = new Position(bx, by);
            for (var d = 0.25f; ; d += 0.25f)
            {
                d = Math.Min(d, far);
                var next = new Position(bx + dx * d, by + dy * d);
                if (!open(next.X, next.Y))
                    return at;
                at = next;
                if (d >= far)
                    return at;
            }
        }

        // Which of those within reach of the aim the hand takes: the nearest whose soul is in or is
        // this Palemaster's already (`mine`: aimed at by its body or its soul), else the nearest that
        // another holds, only to strike it.
        public static Enemy PickBody(IEnumerable<Enemy> near, Position aim, PaleSoul mine)
        {
            float Off(float x, float y) => MathF.Sqrt((x - aim.X) * (x - aim.X) + (y - aim.Y) * (y - aim.Y));
            float Far(Enemy e) => mine != null && e == mine.Body ? Math.Min(Off(e.X, e.Y), Off(mine.X, mine.Y)) : Off(e.X, e.Y);
            var all = near.ToList();
            if (mine != null && !all.Contains(mine.Body) && Off(mine.X, mine.Y) <= HandGrip)
                all.Add(mine.Body);
            return all.Where(HasSoul).OrderBy(e => e.Soul != null && e.Soul != mine).ThenBy(Far).FirstOrDefault();
        }

        private void AERipSoul(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var world = World;
            if (world == null)
                return;
            var spot = ClampAbilityTarget(target, eff.MaximumDistance > 0 ? eff.MaximumDistance : HandReach);
            // an untiered graft looks as grand as the last tier, in its own colour
            var tier = item.Tier < 0 ? GraftColors.Length - 1 : Math.Clamp(item.Tier, 0, GraftColors.Length - 1);
            var color = eff.Color != 0 && eff.Color != uint.MaxValue ? eff.Color | 0xFF000000 : GraftColors[tier];
            var mine = _soul is { Holds: true } s && s.World == world ? s : null;
            var body = PickBody(EnemiesNear(spot.X, spot.Y, HandGrip), spot, mine);
            var strike = AbilityDamage(eff.ImpactDamage);
            var burst = AbilityDamage(eff.TotalDamage);

            SoulFx(SoulHand, body ?? (Entity)this, body == null ? spot : new Position(body.X, body.Y), 0, tier, color, HandMs);
            if (body == null)
                return;

            After(HandMs, (w, t) =>
            {
                if (Dead || body.World != w)
                    return;
                if (body.Dead)
                {
                    LeapTo(new Position(body.X, body.Y), body, eff, tier, color, burst, eff.Hops);
                    return;
                }
                // whose soul it is may have changed on the way
                var held = _soul is { Holds: true } now && now.World == w ? now : null;
                RelicDamage(body, strike, ref t, false);
                if (body.Dead)
                {
                    // the strike killed it: on to the next, unless the soul already out has that to do
                    if (held?.Body != body)
                        LeapTo(new Position(body.X, body.Y), body, eff, tier, color, burst, eff.Hops);
                    return;
                }
                TakeSoul(body, held, eff, tier, color, burst, eff.Hops);
            });
        }

        // The hand has closed on `body`: its soul comes out, or is dragged on if it's `held` already.
        private void TakeSoul(Enemy body, PaleSoul held, ActivateEffect eff, int tier, uint color, int burst, int hops)
        {
            var world = World;
            if (world == null || !HasSoul(body) || body.Soul != null && body.Soul != held)
                return;
            var at = SoulSpot(body.X, body.Y, X, Y, eff.Pull > 0 ? eff.Pull : 4, (x, y) => world.IsPassableAt(x, y, body.Z));
            if (held != null && held.Body == body)
            {
                held.Drag(at);
                body.DamageCounter?.DebuffedBy(this, held.Lifetime);
                SoulFx(SoulRip, body, at, held.Brim, held.Tier, held.Color, held.Lifetime);
                return;
            }
            if (held != null)
                SnapSoul(held);
            var soul = new PaleSoul(this, body, eff, tier, color, burst, hops);
            soul.Move(at.X, at.Y);
            soul.Z = body.Z;
            body.Soul = soul;
            _soul = soul;
            world.EnterWorld(soul);
            body.DamageCounter?.DebuffedBy(this, soul.Lifetime);
            SoulFx(SoulRip, body, at, soul.Brim, tier, color, soul.Lifetime);
        }

        // Its time up, or its body too far: back it goes.
        internal void SnapSoul(PaleSoul soul)
        {
            if (soul.Gone)
                return;
            SoulFx(SoulSnap, soul.Body, new Position(soul.X, soul.Y), 0, soul.Tier, soul.Color, 0);
            soul.Leave();
        }

        // Its body died: the hand goes on to the next.
        internal void SoulOrphaned(PaleSoul soul)
        {
            if (soul.Gone)
                return;
            soul.Leave();
            LeapTo(soul.BodyAt, soul.Body, soul.Eff, soul.Tier, soul.Color, soul.Burst, soul.Hops);
        }

        // Shot through as far as it goes: it tears, and bursts on its body.
        internal void TearSoul(PaleSoul soul, ref TickTime time)
        {
            var world = World;
            if (soul.Gone || world == null || soul.World != world)
                return;
            var body = soul.Body;
            var at = new Position(body.X, body.Y);
            var radius = soul.Eff.Radius > 0 ? soul.Eff.Radius : 3;
            SoulFx(SoulTear, body, new Position(soul.X, soul.Y), radius, soul.Tier, soul.Color, 0);
            soul.Leave();
            foreach (var e in EnemiesNear(at.X, at.Y, radius))
                RelicDamage(e, soul.Burst, ref time, true);
            if (soul.Eff.TearMp > 0 && !Dead)
                ActivateHealMp(this, soul.Eff.TearMp);
            if (soul.Eff.Onward || body.Dead)
                LeapTo(at, body, soul.Eff, soul.Tier, soul.Color, soul.Burst, soul.Hops);
        }

        // The hand leaps from where one fell (or tore) to the nearest enemy's soul.
        private void LeapTo(Position from, Enemy last, ActivateEffect eff, int tier, uint color, int burst, int hops)
        {
            if (hops <= 0 || World == null || Dead)
                return;
            var next = EnemiesNear(from.X, from.Y, HandLeap).Where(e => e != last && e.Soul == null && HasSoul(e))
                .MinBy(e => e.DistTo(from.X, from.Y));
            if (next == null)
                return;
            SoulFx(SoulLeap, next, from, 0, tier, color, LeapMs);
            After(LeapMs, (w, t) =>
            {
                // a cast since then has the hand elsewhere
                if (!Dead && !next.Dead && next.World == w && _soul is not { Holds: true })
                    TakeSoul(next, null, eff, tier, color, burst, hops - 1);
            });
        }

        private void SoulFx(int what, Entity target, Position at, float size, int tier, uint color, int ms) =>
            World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = target.Id,
                Pos1 = at,
                Pos2 = new Position(size, LOOK_SOUL),
                Color = new ARGB(color),
                Duration = ms,
                ObjectType = SoulLookCode(what, tier),
                SourceId = Id,
            }, ref at);
    }
}
