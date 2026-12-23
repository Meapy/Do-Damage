using System;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds
{
    // Now and then the realm comes apart where an event fell, and The Glitch gets in: a side quest, as the Lost
    // Sentry is (light blue on the map, not counted for the realm's closing), whose death leaves the only portal
    // to The Machine. One at a time, and it isn't kept when the realm moves to a new server.
    public sealed partial class RealmManager
    {
        internal const double GlitchChance = 0.15;
        private const int GlitchAfterMs = 6000;
        private bool _glitchComing;

        private bool GlitchHere => _sideQuests.Any(e => !e.Dead && e.World == World && e.ObjectDesc.IdName == Glitch.Id);

        // an event fell at `at`
        private void MaybeGlitch(Entity at, bool certain = false)
        {
            if (at == null || DisableSpawning || World.Closed || _glitchComing || GlitchHere || !certain && Random.Shared.NextDouble() >= GlitchChance)
                return;
            _glitchComing = true;
            var (x, y) = (at.X, at.Y);
            RealmBroadcast("Something is wrong with the world where that fell...");
            World.StartNewTimer(GlitchAfterMs, (w, t) =>
            {
                _glitchComing = false;
                if (!World.Closed)
                    SpawnGlitch(x, y);
            });
        }

        private void SpawnGlitch(float x, float y)
        {
            // the nearest square to stand on, so its portal can be reached
            var spot = Enumerable.Range(-12, 25).SelectMany(dx => Enumerable.Range(-12, 25).Select(dy => (X: (int)x + dx, Y: (int)y + dy, D: dx * dx + dy * dy)))
                .Where(s => World.Map.Contains(s.X, s.Y) && World.IsPassable(s.X, s.Y, true) && World.IsPassable(s.X + 2, s.Y, true))
                .OrderBy(s => s.D).Select(s => ((int X, int Y)?)(s.X, s.Y)).FirstOrDefault();
            if (spot is not { } at || Entity.Resolve(World.GameServer, Glitch.Id) is not Enemy glitch)
                return;
            glitch.Move(at.X + 0.5f, at.Y + 0.5f);
            World.EnterWorld(glitch);
            _sideQuests.Add(glitch);
            RealmBroadcast("The Glitch has broken into the realm! Defeat it and see what's behind it. (A side quest: light blue on your map.)");
            SendEventLists();
        }

        private bool GlitchFell(Enemy enemy)
        {
            if (enemy.ObjectDesc.IdName != Glitch.Id)
                return false;
            _sideQuests.Remove(enemy);
            RealmBroadcast("The Glitch is gone, and the hole it came through is still open. It leads into The Machine!");
            SendEventLists();
            return true;
        }

        /// <summary>`/glitch`: one by the player, now.</summary>
        internal string GlitchNow(Entity at)
        {
            if (_sideQuests.FirstOrDefault(e => !e.Dead && e.World == World && e.ObjectDesc.IdName == Glitch.Id) is { } here)
                return $"There is one already, at {(int)here.X}, {(int)here.Y}.";
            MaybeGlitch(at, true);
            return _glitchComing ? "On its way." : "Not in this realm now.";
        }
    }
}
