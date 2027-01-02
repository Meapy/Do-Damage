using System;
using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    // An enemy's soul, torn half out of its body by a Palemaster (Player.PaleHand.cs). It stands
    // where it was dragged to, whatever its body does, and every shot that strikes it wounds the
    // body instead (Player.EnemyHit), against half the body's defense (DefenseOf).
    //
    // Its health is what it takes to tear it (`brim`), counted down by the wounds dealt through it:
    // at nothing it tears and bursts on its body (Player.TearSoul). Its time up first, it snaps
    // back and nothing happens.
    //
    // A StaticObject on purpose: area attacks, allies, quests and the Lantern Company look for
    // Enemies, so only shots find a soul, and nothing is struck twice by one blast. A shot that
    // pierces wounds a body once, through its soul or on itself (ValidatedProjectile.Wounded).
    //
    // The Rust client draws its body's own sprite for it, pale, with a cord between them
    // (particles/soul.rs), by the SoulOf stat: the body's id. It works out its own shots' hits by
    // the same rules (combat.rs).
    public class PaleSoul : StaticObject
    {
        public const ushort Type = 0x5921;
        // further than this from its body, the cord gives
        public const float CordLength = 18;

        public readonly Player Owner;
        public readonly Enemy Body;
        public readonly ActivateEffect Eff;
        public readonly int Tier;
        public readonly uint Color;
        public readonly int Brim;
        // what its tearing does, its Palemaster's Wisdom in it as the hand closed
        public readonly int Burst;
        // how many more souls the hand may go on to
        public readonly int Hops;

        private readonly StatTypeValue<int> _soulOf;
        private readonly StatTypeValue<int> _look;
        private readonly StatTypeValue<int> _defense;
        private int _left;

        public bool Gone { get; private set; }
        // where its body was last seen: a body that dies leaves the world before its soul's next tick
        public Position BodyAt { get; private set; }

        public PaleSoul(Player owner, Enemy body, ActivateEffect eff, int tier, uint color, int burst, int hops)
            : base(owner.GameServer, Type, Math.Max(1, eff.Brim), true, false, true)
        {
            Owner = owner;
            Body = body;
            Eff = eff;
            Tier = tier;
            Color = color;
            Brim = Math.Max(1, eff.Brim);
            Burst = burst;
            Hops = hops;
            Size = body.Size;
            BodyAt = new Position(body.X, body.Y);
            _soulOf = new StatTypeValue<int>(this, StatDataType.SoulOf, body.Id);
            _look = new StatTypeValue<int>(this, StatDataType.SoulLook, (int)(color & 0xFFFFFF));
            _defense = new StatTypeValue<int>(this, StatDataType.Defense, DefenseOf(body.Defense));
            _left = Lifetime;
        }

        public int Lifetime => Eff.DurationMS > 0 ? Eff.DurationMS : 4000;

        // The defense a body has through its soul: half its own. The Rust client's too (combat.rs).
        public static int DefenseOf(int bodyDefense) => bodyDefense / 2;

        // Nothing reaches a body through its soul while nothing could hurt the body itself.
        public static bool Shut(Entity body) =>
            body.HasConditionEffect(ConditionEffectIndex.Invulnerable) || body.HasConditionEffect(ConditionEffectIndex.Invincible)
            || body.HasConditionEffect(ConditionEffectIndex.Stasis) || body.HasConditionEffect(ConditionEffectIndex.Paused);

        public bool Holds => !Gone && World != null && !Body.Dead && Body.World == World;

        // dragged to a new spot: its time starts again, its wounds stay
        public void Drag(Position to)
        {
            Move(to.X, to.Y);
            _left = Lifetime;
        }

        // A shot through it wounded its body for `dmg`. True when that tears it.
        public bool Wound(int dmg)
        {
            if (Gone || dmg <= 0)
                return false;
            Health = Math.Max(0, Health - dmg);
            return Health == 0;
        }

        public void Leave()
        {
            if (Gone)
                return;
            Gone = true;
            if (Body.Soul == this)
                Body.Soul = null;
            World?.LeaveWorld(this);
        }

        public override void Tick(ref TickTime time)
        {
            if (World == null || Gone)
                return;
            // its Palemaster gone (died, left the world): the hand lets go
            if (Owner.World != World || Owner.Dead || Owner.Ghost)
            {
                Leave();
                return;
            }
            if (!Holds)
            {
                Owner.SoulOrphaned(this);
                return;
            }
            BodyAt = new Position(Body.X, Body.Y);
            _defense.SetValue(DefenseOf(Body.Defense));
            _left -= time.ElapsedMsDelta;
            if (_left <= 0 || this.DistTo(BodyAt.X, BodyAt.Y) > CordLength)
                Owner.SnapSoul(this);
        }

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            base.ExportStats(stats, isOtherPlayer);
            stats[StatDataType.MaximumHealth] = Brim;
            stats[StatDataType.Defense] = _defense.GetValue();
            stats[StatDataType.SoulOf] = _soulOf.GetValue();
            stats[StatDataType.SoulLook] = _look.GetValue();
        }
    }
}
