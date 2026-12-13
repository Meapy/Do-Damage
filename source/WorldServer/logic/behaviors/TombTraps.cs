using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

// The Tomb of the Ancients' pieces from Exalted Sanctum (AGPL-3.0, as this repository): its
// sarcophagi counted by the world (TombWorld), and its bomb traps.
namespace WorldServer.logic.behaviors
{
    // tells the tomb a sarcophagus has been broken (three wake the gods)
    internal class TombBroken : Behavior
    {
        public override void OnDeath(Entity host, ref TickTime time) => (host.World as TombWorld)?.SarcophagusBroken(host);

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }

    // a bomb trap going off under whoever stepped on it
    internal class TombTrapBlast : Behavior
    {
        public const double Radius = 2;
        public const int Damage = 120;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (host.World != null)
                ThicketFights.Blast(host.World, host, new Position(host.X, host.Y), Radius, Damage, 0xFFFF8A2A, ConditionEffectIndex.Nothing, 0);
        }

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
        }
    }
}
