using System;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl.doomed;

// States, and what a monster does when it is hit, spoken to or dies. (The engine: DoomedRuntime.cs.)
namespace WorldServer.logic.doomed
{
    internal class State : Behavior
    {
        private readonly string name;
        private readonly Behavior[] behave;
        public State(string name, params Behavior[] behave) { this.name = name; this.behave = behave; }

        protected override bool TickCore(TickTime time)
        {
            if (Host.State != name)
                return false;
            foreach (var i in behave)
                i.Tick(Host, time);
            return true;
        }
    }

    internal class SubState : Behavior
    {
        private readonly string name;
        private readonly Behavior[] behave;
        public SubState(string name, params Behavior[] behave) { this.name = name; this.behave = behave; }

        protected override bool TickCore(TickTime time)
        {
            if (Host.SubState != name)
                return false;
            foreach (var i in behave)
                i.Tick(Host, time);
            return true;
        }
    }

    internal class SetState : Behavior
    {
        private readonly string state;
        private SetState(string state) => this.state = state;
        public static SetState Instance(string state) => Cached(state, () => new SetState(state));

        protected override bool TickCore(TickTime time)
        {
            var states = state.Split('.');
            Host.State = states[0];
            if (states.Length > 1)
                Host.SubState = string.IsNullOrEmpty(states[1]) ? "1" : states[1];
            Host.StateTable.Clear();
            return true;
        }
    }

    internal class StateOnce : Behavior
    {
        private readonly Behavior[] x;
        private StateOnce(Behavior[] x) => this.x = x;
        public static StateOnce Instance(params Behavior[] x) => Cached(string.Join(",", x.Select(b => b.Key)), () => new StateOnce(x));

        protected override bool TickCore(TickTime time)
        {
            if (Host.StateTable.ContainsKey(Key))
                return false;
            foreach (var i in x)
                i.Tick(Host, time);
            Host.StateTable[Key] = true;
            return true;
        }
    }

    internal class OnDeath : ConditionalBehavior
    {
        private readonly Behavior behav;
        public OnDeath(Behavior behav) => this.behav = behav;
        public override BehaviorCondition Condition => BehaviorCondition.OnDeath;
        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player) => behav.Tick(Host, time);
    }

    internal class OnHit : ConditionalBehavior
    {
        private readonly Behavior behav;
        public OnHit(Behavior behav) => this.behav = behav;
        public override BehaviorCondition Condition => BehaviorCondition.OnHit;
        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player) => behav.Tick(Host, time);
    }

    internal class ChatEvent : ConditionalBehavior
    {
        private readonly Behavior[] behaves;
        private string[] chat = new string[0];
        private Behavior[] falseBehaves;
        private bool adminOnly;

        public ChatEvent(params Behavior[] behaves) => this.behaves = behaves;
        public override BehaviorCondition Condition => BehaviorCondition.OnChat;
        public ChatEvent SetChats(params string[] chat) { this.chat = chat; return this; }
        public ChatEvent AdminOnly() { adminOnly = true; return this; }

        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player)
        {
            if (msg == null || player == null || adminOnly && player.Client.Account.Rank < 2 && !player.Client.Account.Admin)
                return;
            if (chat.Any(s => string.Equals(msg, s, StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var i in behaves)
                    i.Tick(Host, time);
                return;
            }
            if (falseBehaves != null)
                foreach (var f in falseBehaves)
                    f.Tick(Host, time);
        }
    }

    // Bonegrind the Butcher's two lines: when a player comes near, and when its health runs low
    internal class ChefTaunt : ConditionalBehavior
    {
        private readonly int threshold;
        public ChefTaunt(int threshold) => this.threshold = threshold;
        public override BehaviorCondition Condition => BehaviorCondition.Other;

        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player)
        {
            var n = Host.StateStorage.TryGetValue(Key, out var o) ? (int)o : 0;
            var dist = 8f;
            if (n == 0 && GetNearestEntity(ref dist, null) != null)
            {
                Taunt("Ah, fresh meat for the minions!");
                Host.StateStorage[Key] = 1;
            }
            else if (n < 2 && Host.Self is Character c && c.Health < threshold)
            {
                Taunt("The meat ain't supposed to bite back! Waaaaa!!");
                Host.StateStorage[Key] = 2;
            }
        }
    }

    internal class DeathTransmute : ConditionalBehavior
    {
        private readonly ushort? objType;
        private readonly int minCount, maxCount;
        public DeathTransmute(ushort? objType, int minCount = 1, int maxCount = 1) { this.objType = objType; this.minCount = minCount; this.maxCount = maxCount; }
        public override BehaviorCondition Condition => BehaviorCondition.OnDeath;

        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player)
        {
            var c = Rng.Next(minCount, maxCount + 1);
            for (var i = 0; i < c; i++)
                DoomedRuntime.Spawn(Host.Self, objType, Host.Self.X, Host.Self.Y);
        }
    }

    internal class DeathPortal : ConditionalBehavior
    {
        private readonly ushort? objType;
        private readonly int percent, timeExist;
        public DeathPortal(ushort? objType, int percent, int timeExist) { this.objType = objType; this.percent = percent; this.timeExist = timeExist; }
        public override BehaviorCondition Condition => BehaviorCondition.OnDeath;

        protected override void BehaveCore(BehaviorCondition cond, TickTime time, string msg, Player player)
        {
            var world = Host.Self.World;
            if (world == null || objType == null || world is DoomedBattleArena)
                return;
            if (Rng.Next(1, 100) > percent)
                return;
            var portal = Entity.Resolve(Host.Self.GameServer, objType.Value);
            if (portal == null)
                return;
            portal.Move(Host.Self.X, Host.Self.Y);
            if (timeExist > 0 && world.IsRealm)
                portal.SetLifetime(timeExist * 1000);
            world.EnterWorld(portal);
            // as DropPortalOnDeath: only a portal dropped in a realm closes
            if (timeExist > 0 && world.IsRealm)
                world.StartNewTimer(timeExist * 1000, (w, t) => w.LeaveWorld(portal));
        }
    }
}
