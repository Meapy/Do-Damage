using Shared.resources;
using System;
using System.Collections.Generic;
using WorldServer.core;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // An ally's blast: minDamage-maxDamage to every enemy within radius, ignoring defense, credited to
    // the player who summoned it, every cooldown. Optionally each enemy hit gets a condition (with a
    // chance), and beam draws a bolt falling from the sky onto the host instead of the area ring.
    // fx names a look of its own (ShowEffect Relic, pos2.y) that the Rust client draws instead, from
    // 2.5.8; the lightning and ring still go out for clients before it. ring: false draws nothing, for one
    // that strikes too often to flash each time (the Oryxmas trees). The first comes after coolDownOffset,
    // each next one a tick later than its cooldown says.
    internal class AllyAOE : CycleBehavior
    {
        private readonly uint _color;
        private readonly int _minDamage;
        private readonly int _maxDamage;
        private readonly float _radius;
        private readonly Cooldown _coolDown;
        private readonly int _coolDownOffset;
        private readonly ConditionEffectIndex? _effect;
        private readonly int _effectMs;
        private readonly double _effectChance;
        private readonly bool _beam;
        private readonly byte _fx;
        private readonly bool _ring;

        public AllyAOE(int minDamage, int maxDamage, float radius, uint color = 0, Cooldown cooldown = new Cooldown(), int coolDownOffset = 0,
            ConditionEffectIndex? effect = null, int effectMs = 0, double effectChance = 1, bool beam = false, byte fx = 0, bool ring = true)
        {
            _minDamage = minDamage;
            _maxDamage = maxDamage;
            _radius = radius;
            _color = color;
            _coolDownOffset = coolDownOffset;
            _coolDown = cooldown.Normalize();
            _effect = effect;
            _effectMs = effectMs;
            _effectChance = effectChance;
            _beam = beam;
            _fx = fx;
            _ring = ring;
        }
        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            state = _coolDownOffset;
        }
        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            var cool = (int?)state ?? -1;

            Status = CycleStatus.NotStarted;

            if (cool > 0)
            {
                cool -= time.ElapsedMsDelta;
                Status = CycleStatus.InProgress;
                state = cool;
                return;
            }
            if (host == null)
                return;

            var world = host.World;
            var color = new ARGB(_color != 0 ? _color : 0xffffffff);
            // first, so the client knows to leave out the plain lightning and ring after it
            if (_fx != 0)
                world.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Relic,
                    TargetObjectId = host.Id,
                    Color = color,
                    Pos1 = new Position(host.X, host.Y),
                    Pos2 = new Position(_radius, _fx),
                    SourceId = host.AllyOwnerId > 0 ? host.AllyOwnerId : 0
                }, host);
            if (_beam)
                world.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.Lightning,
                    TargetObjectId = host.Id,
                    Color = color,
                    Pos1 = new Position() { X = host.X, Y = host.Y - 6 },
                    Pos2 = new Position() { X = 450 }
                }, host);
            if (_ring)
                world.BroadcastIfVisible(new ShowEffect()
                {
                    EffectType = EffectType.AreaBlast,
                    Color = color,
                    TargetObjectId = host.Id,
                    Pos1 = new Position() { X = _radius },
                    Pos2 = new Position() { X = host.Id, Y = 255 }
                }, host);

            var player = host.World.Players.GetValueOrDefault(host.AllyOwnerId);
            if (player == null)
                return;
            world.AOE(host.Position, _radius, false, entity =>
            {
                if (entity is not Enemy en)
                    return;
                if (_effect is ConditionEffectIndex effect && Random.NextDouble() < _effectChance)
                    en.Damage(player, ref time, host.AllyDamage(Random.Next(_minDamage, _maxDamage + 1)), true, false, new ConditionEffect(effect, _effectMs));
                else
                    en.Damage(player, ref time, host.AllyDamage(Random.Next(_minDamage, _maxDamage + 1)), true);
            });

            cool = _coolDown.Next(Random);
            Status = CycleStatus.Completed;
            state = cool;
        }

        public override void OnDeath(Entity host, ref TickTime time)
        {
        }
    }
}
