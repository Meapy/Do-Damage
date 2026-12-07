using System.Collections.Generic;
using System.Linq;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic.transitions;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // Sets a boss's health, defense and shot damage from the behaviour instead of its XML, so a chain
    // of bosses (the Oryx endgame) can be tuned on one difficulty curve without changing the client's
    // copy of the XML. Health grows by perPlayer (a fraction of the base) for every player after the
    // first who comes within range. Walking out of range changes nothing; a counted player who leaves
    // the world (gone out, dead, disconnected) takes their share off again, the boss keeping the same
    // fraction of its health, so whoever stays never faces a boss scaled for players long gone. Shot
    // damage is the XML damage
    // times damageScale (Shoot applies Enemy.DamageScale). It also clears the random rare, epic and
    // legendary rolls that quest monsters get, which would multiply the tuned health.
    // With world set, it only applies in that world and wins over an untargeted BossStats; with arena
    // set, the same in any arena (ArenaTransition). List it before the untargeted one. `solo` is the
    // share of `health` a single player faces (the Duat's: less than all of it, so one or two
    // players aren't there all night, each player after adding perPlayer of the whole).
    internal class BossStats : Behavior
    {
        private readonly int _health;
        private readonly int _defense;
        private readonly double _damageScale;
        private readonly double _perPlayer;
        private readonly double _range;
        private readonly string _world;
        private readonly bool _arena;
        private readonly double _solo;

        public BossStats(int health, int defense, double damageScale = 1.0, double perPlayer = 0.3, double range = 30, string world = null,
            bool arena = false, double solo = 1.0)
        {
            _health = health;
            _solo = solo;
            _defense = defense;
            _damageScale = damageScale;
            _perPlayer = perPlayer;
            _range = range;
            _world = world;
            _arena = arena;
        }

        private sealed class ScaleState
        {
            public readonly HashSet<int> Counted = new HashSet<int>();
            // the health the players have added on top of the base
            public int Added;
            public int Cooldown;
        }

        private bool Targeted => _world != null || _arena;

        private bool Applies(Entity host) =>
            _arena ? ArenaTransition.InArena(host) : _world == null ? !host.StatsTunedForWorld : host.World?.IdName == _world;

        protected override void OnStateEntry(Entity host, TickTime time, ref object state)
        {
            if (state != null || host is not Enemy enemy || !Applies(host))
                return;

            if (Targeted)
                host.StatsTunedForWorld = true;

            enemy.IsLegendary = enemy.IsEpic = enemy.IsRare = false;
            enemy.GlowEnemy = 0;
            enemy.MaxHealth = Solo(_health, _solo);
            enemy.Health = enemy.MaxHealth;
            enemy.Defense = _defense;
            enemy.DamageScale = (float)_damageScale;
            state = new ScaleState();
        }

        // the health one player faces, and what `players` add on top of it
        public static int Solo(int health, double solo) => System.Math.Max(1, (int)(health * solo));

        public static int Added(int health, double perPlayer, int players) => (int)(health * perPlayer * System.Math.Max(0, players - 1));

        protected override void TickCore(Entity host, TickTime time, ref object state)
        {
            if (state is not ScaleState s || host is not Enemy enemy)
                return;

            if ((s.Cooldown -= time.ElapsedMsDelta) > 0)
                return;
            s.Cooldown = 1000;

            // those who've left the world no longer count; those who've come near do
            var world = host.World;
            if (world != null)
                s.Counted.RemoveWhere(id => !world.Players.ContainsKey(id));
            foreach (var player in host.GetNearestEntities(_range, null, true).OfType<Player>())
                s.Counted.Add(player.Id);

            // the first player is the base health (or its solo share); each one after adds perPlayer
            // of it (half as much in the hardest dungeons, GroupScaling)
            var added = Added(_health, _perPlayer * GroupScaling.Share(host), s.Counted.Count);
            if (added == s.Added)
                return;
            if (added > s.Added)
            {
                // more players: the new health is all still to be dealt
                enemy.MaxHealth += added - s.Added;
                enemy.Health += added - s.Added;
            }
            else
            {
                // fewer: the same fraction of a smaller pool
                var fraction = enemy.MaxHealth > 0 ? (double)enemy.Health / enemy.MaxHealth : 1;
                enemy.MaxHealth = System.Math.Max(1, enemy.MaxHealth - (s.Added - added));
                enemy.Health = System.Math.Clamp((int)System.Math.Round(enemy.MaxHealth * fraction), 1, enemy.MaxHealth);
            }
            s.Added = added;
        }
    }
}
