using System;
using System.Collections.Generic;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// One of the Lantern Company guiding a new player (Guides, which moves it from the player's own
    /// tick): only that player sees it, and not the ordinary adventurer of the same name meanwhile.
    /// Made in whatever world the player is in, and gone when they are.
    /// </summary>
    public sealed class Companion : Adventurer
    {
        public Player Owner { get; }

        // what it's doing (Guides)
        public List<(float X, float Y)> Path = new List<(float X, float Y)>();
        public float SearchIn, ShotIn, HitIn, Turn, Stuck, Off = float.MaxValue;
        // its step is done: it stays this much longer
        public float? GoesIn;

        public Companion(GameServer manager, Player owner, int who) : base(manager, who, true)
        {
            Owner = owner;
            Turn = who % 2 == 0 ? 1 : -1;
            ShotIn = (float)Random.Shared.NextDouble() * 1.5f;
        }

        public override bool CanBeSeenBy(Player player) => player == Owner;

        public override void Tick(ref TickTime time)
        {
            base.Tick(ref time);
            if (World != null && (Owner.World != World || Owner.Client?.Player != Owner))
                World.LeaveWorld(this);
        }
    }
}
