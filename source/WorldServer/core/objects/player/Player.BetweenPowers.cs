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
    // The Black Between's gear (tools/build_black_between.py, the Mysterious One's white bags): what
    // each does beyond its numbers, by its <RelicPower>. BetweenAbility runs when the ability is
    // used, BetweenShot when its own projectile is fired (the quiver's arrow), BetweenHit when one of
    // the ability's own shots hits an enemy, DecoyTick for the Prism's decoys.
    //
    // Their ground effects are the bosses' (ShowEffect GroundMark): a circle on the floor filling in
    // until what's coming lands, then a burst there. (AreaBlast is always drawn on the object it's
    // sent with, the player, wherever it's meant to be.)
    partial class Player
    {
        private const uint Gold = 0xFFFFD24A, Violet = 0xFFB040FF, Rift = 0xFF6A40C0;
        // the Vial's three splashes, darker and bluer each time
        private static readonly uint[] DuskShades = { 0xFFC060FF, 0xFF9A48F0, 0xFF6A50E0 };
        // a thrown trap or vial lands in this long
        private const int ThrowMs = 1000;

        // the gear's own looks (ShowEffect Relic, drawn by the Rust client). The Vial's, from 2.6.1
        // (client-rs/app/src/particles/relic.rs, looks 43-45): its flight, a splash (objectType: 0
        // the vial's, 1 the four round it, 2 the four beyond) and the dusk running out to the next
        // splash (objectType its heading in degrees, radius how far). The rest's from the release
        // after 2.7.1 (particles/between.rs, looks 104-108): the Solar Cyclone's burst, the Trinity
        // Trap (objectType one of Trap*), the Planar Rift's step, the Dawn Blade's swords and a Dusk
        // Veil decoy's cast (objectType their heading in degrees). Each is sent before the plain
        // throw, bursts and lightning older clients draw, which the new client then leaves out.
        private const int DuskThrow = 43, DuskSplash = 44, DuskFlow = 45;
        private const int SolarBurst = 104, Trinity = 105, RiftStep = 106, DawnCrest = 107, VeilCast = 108;
        private const int TrapLightning = 0, TrapVeil = 1, TrapRift = 2, TrapFlight = 3, TrapBolt = 4;

        private void BetweenFx(int look, Position at, float radius, uint color, int ms = 0, int objectType = 0) =>
            World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = Id, Pos1 = at, Pos2 = new Position(radius, look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)objectType, SourceId = Id,
            }, ref at);

        // the dusk running from `from` to `to`, getting there in `ms`
        private void DuskRun(Position from, Position to, uint color, int ms)
        {
            var (dx, dy) = (to.X - from.X, to.Y - from.Y);
            BetweenFx(DuskFlow, from, MathF.Sqrt(dx * dx + dy * dy), color, ms, Degrees(dx, dy));
        }

        // a heading on the ground, whole degrees 0-359
        private static int Degrees(float dx, float dy) =>
            ((int)MathF.Round(MathF.Atan2(dy, dx) * 180 / MathF.PI) % 360 + 360) % 360;

        // the quiver's arrow in flight: which one, and whether it has burst; where it was aimed (the
        // ability's use, which comes just before its shot), as it comes down there
        private int _cycloneFlight;
        private bool _cycloneBurst;
        private Position? _cycloneTarget;

        private void Mark(Position at, float radius, int ms, uint color, int style = 0) =>
            World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.GroundMark, TargetObjectId = Id, Pos1 = at,
                Pos2 = new Position(radius, style), Color = new ARGB(color), Duration = ms,
            }, ref at);

        private void Burst(Position at, float radius, uint color) =>
            World?.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Diffuse, TargetObjectId = Id, Pos1 = at, Pos2 = new Position(at.X + radius, at.Y), Color = new ARGB(color) }, ref at);

        // the item flies from the player to `to`, landing in ThrowMs (Duration is in seconds)
        private void Throw(Position to, uint color) =>
            World?.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Throw, TargetObjectId = Id, Pos1 = to, Color = new ARGB(color), Duration = ThrowMs / 1000 }, this);

        // the ability's projectile with this index, fired by the server from `from` (it counts as
        // the ability's, so its hits come back through BetweenHit)
        private void ShootFrom(Item item, int index, Position from, IEnumerable<float> angles)
        {
            if (World == null || item == null || item.Projectiles.Length <= index)
                return;
            var desc = item.Projectiles[index];
            var shots = new List<OutgoingMessage>();
            foreach (var angle in angles)
            {
                var roll = Random.Shared.Next(desc.MinDamage, desc.MaxDamage + 1);
                shots.Add(new ServerPlayerShoot(Id, GetNextBulletId(1, true), item.ObjectType, from, angle, (int)(roll * Stats.GetAttackMult()), desc));
            }
            World.BroadcastIfVisible(shots, ref from);
        }

        private static IEnumerable<float> Ring(int n, float start = 0) =>
            Enumerable.Range(0, n).Select(i => start + i * MathF.PI * 2 / n);

        private static float RandomTurn() => (float)(Random.Shared.NextDouble() * Math.PI * 2);

        // after `ms`, if we're still in this world
        private void After(int ms, Action<World, TickTime> then)
        {
            var world = World;
            world?.StartNewTimer(ms, (w, t) =>
            {
                if (World == world)
                    then(w, t);
            });
        }

        private void BetweenAbility(Position pos, ref TickTime time)
        {
            if (World == null)
                return;
            var item = Inventory[1];
            switch (item?.RelicPower)
            {
                // thrown; where it lands, three stages, each marked as it comes: Aurel's lightning,
                // Vesper's veil, their father's rift
                case "TrinityTrap":
                {
                    var at = pos;
                    BetweenFx(Trinity, at, 3.5f, Gold, ThrowMs, TrapFlight);
                    Throw(at, Gold);
                    Mark(at, 3.5f, ThrowMs + 300, Gold);
                    After(ThrowMs + 300, (w, t) =>
                    {
                        BetweenFx(Trinity, at, 3.5f, Gold, 0, TrapLightning);
                        Burst(at, 3.5f, Gold);
                        foreach (var e in EnemiesNear(at.X, at.Y, 3.5f))
                        {
                            BetweenFx(Trinity, new Position(e.X, e.Y), 1, Gold, 0, TrapBolt);
                            w.BroadcastIfVisible(new ShowEffect { EffectType = EffectType.Lightning, TargetObjectId = Id, Pos1 = new Position(e.X, e.Y), Pos2 = new Position(90, 0), Color = new ARGB(Gold) }, this);
                            RelicDamage(e, 600, ref t, false);
                            e.ApplyConditionEffect(ConditionEffectIndex.Paralyzed, 2000);
                        }
                        Mark(at, 3.5f, 600, Violet);
                    });
                    After(ThrowMs + 900, (w, t) =>
                    {
                        BetweenFx(Trinity, at, 3.5f, Violet, 0, TrapVeil);
                        Burst(at, 3.5f, Violet);
                        foreach (var e in EnemiesNear(at.X, at.Y, 3.5f))
                        {
                            RelicDamage(e, 600, ref t, false);
                            e.ApplyConditionEffect(ConditionEffectIndex.Slowed, 4000);
                        }
                        // the rift, opening as the Mysterious One's does
                        Mark(at, 4, 600, Rift, 1);
                    });
                    After(ThrowMs + 1500, (w, t) =>
                    {
                        BetweenFx(Trinity, at, 4, Rift, 0, TrapRift);
                        Burst(at, 4, Rift);
                        foreach (var e in EnemiesNear(at.X, at.Y, 4))
                        {
                            RelicDamage(e, 400, ref t, false);
                            e.Bleed(this, 900, 3000);
                        }
                    });
                    break;
                }
                // the Cloak: where its wearer lands (the teleport's target), the ground bursts, ten
                // sunsparks fly out and they're armored for 2 s
                case "PlanarRift":
                {
                    var at = pos;
                    BetweenFx(RiftStep, at, 3, Gold);
                    Burst(at, 3, Gold);
                    foreach (var e in EnemiesNear(at.X, at.Y, 3))
                        RelicDamage(e, 400, ref time, false);
                    ShootFrom(item, 0, at, Ring(10, RandomTurn()));
                    ApplyConditionEffect(ConditionEffectIndex.Armored, 2000);
                    break;
                }
                // the Vial, thrown: a splash, then four round it at half, then four more at half
                // again, each a shade darker; all close enough round where it lands that what it
                // lands on is in every splash, each splash's poison its own (PoisonEnemy, as every
                // poison's), so they add up, this throw's and the last's. No marks on the floor
                // before them (the owner's call: the vial's own looks show it)
                case "CascadeDusk":
                {
                    var at = pos;
                    BetweenFx(DuskThrow, at, 2.5f, DuskShades[0], ThrowMs);
                    Throw(at, DuskShades[0]);
                    After(ThrowMs, (w, t) =>
                    {
                        Splash(at, 2.5f, DuskShades[0], 0, ref t);
                        foreach (var a in Ring(4))
                            DuskRun(at, Out(at, a, DuskRound), DuskShades[1], 500);
                    });
                    After(ThrowMs + 500, (w, t) =>
                    {
                        foreach (var a in Ring(4))
                        {
                            Splash(Out(at, a, DuskRound), 3, DuskShades[1], 1, ref t);
                            // each runs on to the two beyond it either side
                            foreach (var side in new[] { -MathF.PI / 4, MathF.PI / 4 })
                                DuskRun(Out(at, a, DuskRound), Out(at, a + side, DuskBeyond), DuskShades[2], 500);
                        }
                    });
                    After(ThrowMs + 1000, (w, t) =>
                    {
                        foreach (var a in Ring(4, MathF.PI / 4))
                            Splash(Out(at, a, DuskBeyond), 3, DuskShades[2], 2, ref t);
                    });
                    break;
                }
                // the quiver: where it was aimed, for its arrow (BetweenShot)
                case "SolarCyclone":
                    _cycloneTarget = pos;
                    break;
                // the helm: its three swords rising from the crest and turning where they fly, the
                // dawn ringing out as far as its Berserk reaches
                case "DawnHelm":
                    BetweenFx(DawnCrest, new Position(X, Y), 7.5f, Gold, 0, Degrees(pos.X - X, pos.Y - Y));
                    break;
            }
        }

        private static Position Out(Position at, float angle, float dist) =>
            new Position(at.X + MathF.Cos(angle) * dist, at.Y + MathF.Sin(angle) * dist);

        // how far out from where the Vial lands its four splashes round it and its four more fall
        // (each 3 across: both rings reach over the middle)
        private const float DuskRound = 1.3f, DuskBeyond = 2.2f;

        // what each stage of the Vial's splashes does where it lands, then its poison over 6 s: the
        // first, the four round it at half, the four beyond at half again (to the nearest 10, as
        // every poison's numbers)
        private static readonly (int Impact, int Poison)[] DuskStrength = { (480, 3900), (240, 1950), (120, 980) };

        // one splash of the Vial, its poison ticking on its own beside any other
        private void Splash(Position at, float radius, uint color, int stage, ref TickTime time)
        {
            var (impact, poison) = DuskStrength[stage];
            BetweenFx(DuskSplash, at, radius, color, 0, stage);
            Burst(at, radius, color);
            foreach (var e in EnemiesNear(at.X, at.Y, radius))
            {
                RelicDamage(e, impact, ref time, false);
                PoisonEnemy(World, e, poison, 6000, radius, null);
            }
        }

        // the ability's own projectile was fired (PlayerShoot from slot 1): the quiver's arrow
        // throws sunsparks to either side as it flies, and bursts where it comes down (where it
        // was aimed, or at the first wall in the way: it passes through trees and the like, as the
        // client's arrow does, <PassesCover/>, and stops there too, <ToCursor/>) unless it burst on
        // an enemy first
        private void BetweenShot(Item item, Position start, float angle, ProjectileDesc desc)
        {
            if (World == null || item?.RelicPower != "SolarCyclone" || desc.BulletType != 0)
                return;
            var flight = ++_cycloneFlight;
            _cycloneBurst = false;
            var life = (int)desc.LifetimeMS;
            var perMs = desc.Speed / 10000f;
            Position At(int ms) => new Position(start.X + MathF.Cos(angle) * perMs * ms, start.Y + MathF.Sin(angle) * perMs * ms);
            if (_cycloneTarget is Position aim)
            {
                var (dx, dy) = (aim.X - start.X, aim.Y - start.Y);
                life = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(dx * dx + dy * dy) / perMs), 1, life);
                _cycloneTarget = null;
            }
            // the first wall: it comes down just short of it
            for (var ms = 25; ms <= life; ms += 25)
            {
                var p = At(ms);
                if (StopsShot(p.X, p.Y, desc))
                {
                    life = Math.Max(1, ms - 25);
                    break;
                }
            }
            const int Every = 200;
            void Step(int ms)
            {
                After(Every, (w, t) =>
                {
                    if (flight != _cycloneFlight || _cycloneBurst || Inventory[1] != item)
                        return;
                    var now = ms + Every;
                    if (now >= life)
                    {
                        CycloneBurst(item, At(life), ref t);
                        return;
                    }
                    var spin = now / (float)Every * 0.7f;
                    ShootFrom(item, 1, At(now), new[] { angle + MathF.PI / 2 + spin, angle - MathF.PI / 2 + spin });
                    Step(now);
                });
            }
            Step(0);
        }

        private void CycloneBurst(Item item, Position at, ref TickTime time)
        {
            _cycloneBurst = true;
            BetweenFx(SolarBurst, at, 3, Gold);
            Burst(at, 3, Gold);
            foreach (var e in EnemiesNear(at.X, at.Y, 3))
                RelicDamage(e, 4000, ref time, false);
            ShootFrom(item, 1, at, Ring(8, RandomTurn()));
        }

        // what stops a player's shot here, as the Rust client has it: off the map, no ground (but
        // in open air), or an object taking up its square (only walls and the like, for a shot
        // that passes cover)
        private bool StopsShot(float x, float y, ProjectileDesc desc)
        {
            var map = World?.Map;
            if (map == null || !map.Contains((int)x, (int)y))
                return true;
            var tile = World.GroundTile((int)x, (int)y);
            if (!tile.Exists || tile.TileId == 0xff)
                return World.Background != TurretShots.OPEN_AIR;
            if (tile.ObjType == 0 || tile.ObjDesc == null)
                return false;
            return tile.ObjDesc.EnemyOccupySquare || (!desc.PassesCover && tile.ObjDesc.OccupySquare);
        }

        // one of the ability's own shots hit an enemy for dmg
        private void BetweenHit(Enemy enemy, int dmg, ProjectileDesc desc, ref TickTime time)
        {
            if (_inRelic || World == null)
                return;
            var item = Inventory[1];
            switch (item?.RelicPower)
            {
                // the Cyclone Arrow (projectile 0, not its sunsparks) bursts on the first enemy it hits
                case "SolarCyclone":
                    if (desc.BulletType == 0 && !_cycloneBurst)
                        CycloneBurst(item, new Position(enemy.X, enemy.Y), ref time);
                    break;
                // each dawn sword heals its wielder 6% of what it does, shown over them
                case "DawnHelm":
                {
                    var heal = Math.Min(Math.Max(1, dmg * 6 / 100), Stats[0] - Health);
                    if (heal <= 0)
                        break;
                    Health += heal;
                    World.BroadcastIfVisible(new Notification { ObjectId = Id, Message = "+" + heal, Color = new ARGB(0xFF00FF00) }, this);
                    break;
                }
            }
        }

        // a Prism decoy, every tick it lasts: each one, once a second, casts Vesper's three dusk
        // bolts at the nearest enemy
        internal void DecoyTick(Decoy decoy)
        {
            var item = Inventory[1];
            if (World == null || decoy.World != World || item?.RelicPower != "DuskVeil" || Now < decoy.NextCastAt)
                return;
            var target = EnemiesNear(decoy.X, decoy.Y, 11).OrderBy(e => e.DistTo(decoy)).FirstOrDefault();
            if (target == null)
                return;
            decoy.NextCastAt = Now + 1000;
            var a = MathF.Atan2(target.Y - decoy.Y, target.X - decoy.X);
            BetweenFx(VeilCast, new Position(decoy.X, decoy.Y), 1, Violet, 0, Degrees(target.X - decoy.X, target.Y - decoy.Y));
            ShootFrom(item, 0, new Position(decoy.X, decoy.Y), new[] { a - 0.18f, a, a + 0.18f });
        }
    }
}
