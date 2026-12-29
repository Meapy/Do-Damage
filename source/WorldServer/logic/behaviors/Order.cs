using System;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Sends the monsters of one kind within range into a state of theirs, by its name
    internal abstract class OrderBase : Behavior
    {
        private readonly double _range;
        private readonly ushort _children;
        protected readonly string _targetStateName;
        private State _targetState;

        protected OrderBase(double range, string children, string targetState)
        {
            _range = range;
            _children = GetObjType(children);
            _targetStateName = targetState;
        }

        private static State FindState(State state, string name) =>
            state.Name == name ? state : state.States.Select(i => FindState(i, name)).FirstOrDefault(s => s != null);

        protected void Send(Entity host)
        {
            if (_targetState == null && host.GameServer.BehaviorDb.Definitions.TryGetValue(_children, out var def))
                _targetState = FindState(def.Item1, _targetStateName);
            // (an object that has no behaviour, the Marble Colossus's anchor: nothing to do)
            if (_targetState == null)
                return;

            foreach (var i in host.GetNearestEntities(_range, _children))
                if (i.CurrentState != null && !i.CurrentState.Is(_targetState))
                    i.SwitchTo(_targetState);
        }
    }

    // for as long as the host is in this state
    internal sealed class Order : OrderBase
    {
        public Order(double range, string children, string targetState) : base(range, children, targetState) { }

        protected override void TickCore(Entity host, TickTime time, ref object state) => Send(host);
    }

    // as the host comes into this state
    internal sealed class OrderOnce : OrderBase
    {
        public OrderOnce(double range, string children, string targetState) : base(range, children, targetState) { }

        protected override void OnStateEntry(Entity host, TickTime time, ref object state) => Send(host);
    }

    // as the host dies (Enemy.Death calls each behaviour's OnDeath)
    internal sealed class OrderOnDeath : OrderBase
    {
        private readonly float _probability;

        public OrderOnDeath(double range, string target, string state, double probability = 1) : base(range, target, state) => _probability = (float)probability;

        public override void OnDeath(Entity host, ref TickTime time)
        {
            if (Random.NextDouble() < _probability)
                Send(host);
        }
    }
}
