using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// The Lantern Company: who they are and where each one is. One roster a server; the Nexus and
    /// the realm (each with the dungeons opened from it) tick on different threads, so it's locked, and
    /// each world makes and removes only its own objects (NexusCompany, RealmCompany, Band): one of
    /// them "goes" by being written down here as somewhere else.
    /// </summary>
    public sealed class Company
    {
        public const int Bram = 0, Tilly = 1, Fenn = 2, Oda = 3, Pip = 4, Dorrin = 5, Kestrel = 6, Morrow = 7;

        public static readonly string[] Names = { "Bram", "Tilly", "Old Fenn", "Sister Oda", "Pip", "Dorrin", "Kestrel", "Morrow" };

        // the item whose shot each one's weapon fires, how far off they stand to use it, and how fast they walk
        private static readonly (string Weapon, float Range, float Speed)[] Arms =
        {
            ("Broad Sword", 2.6f, 1.7f), ("Reinforced Bow", 6f, 2.1f), ("Firebrand Staff", 6f, 1.5f), ("Fire Wand", 6f, 1.7f),
            ("Steel Dagger", 4f, 2.3f), ("Falchion", 2.6f, 2.0f), ("Crossbow", 6f, 2.0f), ("Comet Staff", 6f, 1.7f),
        };

        // who walks and talks with whom
        private static readonly int[] Friends = { Tilly, Bram, Oda, Fenn, Dorrin, Pip, Morrow, Kestrel };

        public static int Friend(int who) => Friends[who];
        public static float Range(int who) => Arms[who].Range;
        // how long between shots, a little slower than a player's (each its own, so they don't fire as one)
        private static readonly float[] Cadences = { 0.62f, 0.7f, 0.66f, 0.58f, 0.5f, 0.54f, 0.74f, 0.64f };
        public static float Cadence(int who) => Cadences[who];

        // who has an ability to show in a fight, and its colour
        public static uint? Casts(int who) => who switch { Oda => 0xFFFFFFFF, Fenn => 0xFFFF9020, Morrow => 0xFFB060FF, _ => null };

        public static float Speed(int who) => Arms[who].Speed;
        public static ushort Weapon(GameServer server, int who) => server.Resources.GameData.IdToObjectType[Arms[who].Weapon];

        public enum Place { Away, Nexus, Realm, Dungeon }

        private readonly GameServer _server;
        private readonly object _lock = new object();
        private readonly Place[] _at = new Place[Names.Length];
        private readonly long[] _since = new long[Names.Length];
        private readonly worlds.World[] _in = new worlds.World[Names.Length];      // which dungeon
        // who may follow a player (account) into the dungeon they went to, until when
        private readonly Dictionary<int, (int[] Who, long Until)> _invited = new Dictionary<int, (int[] Who, long Until)>();
        private int _wanted;            // how many the realm has room for (0 without one)
        private volatile bool _off;     // /company off

        public Company(GameServer server) => _server = server;

        /// <summary>The server's setting, and an admin's /company off.</summary>
        public bool On
        {
            get => _server.Configuration.serverSettings.adventurers && !_off;
            set => _off = !value;
        }

        public int[] In(Place place)
        {
            lock (_lock)
                return Enumerable.Range(0, Names.Length).Where(w => _at[w] == place).ToArray();
        }

        public Place At(int who)
        {
            lock (_lock)
                return _at[who];
        }

        public void Move(int who, Place to)
        {
            lock (_lock)
                Put(who, to, null);
        }

        private void Put(int who, Place to, worlds.World dungeon)
        {
            _at[who] = to;
            _in[who] = dungeon;
            _since[who] = Environment.TickCount64;
        }

        // ---- dungeons (Band)

        /// <summary>The realm's party is with a player just now, and isn't called away from them.</summary>
        public volatile bool BusyInRealm;

        public bool IsIn(int who, worlds.World dungeon)
        {
            lock (_lock)
                return _at[who] == Place.Dungeon && _in[who] == dungeon;
        }

        /// <summary>Up to so many go to a dungeon: whoever is free first, Oda before the rest, then the realm's
        /// party (`all`: even from others' side). Never one who's in another dungeon.</summary>
        public int[] Take(int count, worlds.World dungeon, bool all)
        {
            lock (_lock)
            {
                Forget();
                var free = Shuffled().Where(w => _at[w] is Place.Away or Place.Nexus || _at[w] == Place.Realm && (all || !BusyInRealm))
                    .OrderBy(w => _at[w] == Place.Realm ? 1 : 0).ThenBy(w => w == Oda ? 0 : 1).Take(Math.Max(0, count)).ToArray();
                foreach (var who in free)
                    Put(who, Place.Dungeon, dungeon);
                return free;
            }
        }

        /// <summary>Those by a player as they left a world: they'll be let in after them.</summary>
        public void Invite(int account, int[] who)
        {
            lock (_lock)
                _invited[account] = (who, Environment.TickCount64 + 60000);
        }

        public int[] Follow(int account, worlds.World dungeon, int room)
        {
            lock (_lock)
            {
                Forget();
                if (!_invited.Remove(account, out var with) || with.Until < Environment.TickCount64)
                    return Array.Empty<int>();
                // (not one who has gone off with somebody else meanwhile)
                var who = with.Who.Where(w => _at[w] != Place.Dungeon || _in[w].Players.Count == 0 || _in[w].Band?.Finished == true).Take(Math.Max(0, room)).ToArray();
                foreach (var w in who)
                    Put(w, Place.Dungeon, dungeon);
                return who;
            }
        }

        /// <summary>A dungeon's are free again, and first in line for the realm.</summary>
        public void Release(worlds.World dungeon)
        {
            lock (_lock)
                for (var w = 0; w < _at.Length; w++)
                    if (_at[w] == Place.Dungeon && _in[w] == dungeon)
                    {
                        Put(w, Place.Away, null);
                        _since[w] = 0;
                    }
        }

        // those whose dungeon closed over them
        private void Forget()
        {
            for (var w = 0; w < _at.Length; w++)
                if (_at[w] == Place.Dungeon && (_in[w] == null || _in[w].Deleted))
                {
                    Put(w, Place.Away, null);
                    _since[w] = 0;
                }
        }

        /// <summary>The realm's room for them, told each second (RealmCompany); 0 as it closes.</summary>
        public int Wanted
        {
            get
            {
                lock (_lock)
                    return _wanted;
            }
            set
            {
                lock (_lock)
                    _wanted = value;
            }
        }

        /// <summary>
        /// The realm's turn, each second: while it has room, whoever is away is out there again, but
        /// for one who has only just gone home. The rest walk out through the Nexus's portal.
        /// </summary>
        public void FillRealm()
        {
            lock (_lock)
            {
                Forget();
                var now = Environment.TickCount64;
                foreach (var who in Shuffled())
                    if (_at[who] == Place.Away && (_since[who] == 0 || now - _since[who] > 45000) && _at.Count(p => p == Place.Realm) < _wanted)
                        Put(who, Place.Realm, null);
            }
        }

        /// <summary>
        /// The Nexus's turn, each second: brings in those who are away while it has room, and says
        /// who should walk to the portal now, if the realm wants another (one who has been here
        /// `stayed` long; the longest first).
        /// </summary>
        public int? NextForRealm(long stayed)
        {
            lock (_lock)
            {
                var now = Environment.TickCount64;
                foreach (var who in Shuffled())
                    if (_at[who] == Place.Away && _at.Count(p => p == Place.Nexus) < CompanyRules.MostInNexus)
                    {
                        _at[who] = Place.Nexus;
                        _since[who] = now;
                    }
                if (_at.Count(p => p == Place.Realm) >= _wanted)
                    return null;
                var ready = Enumerable.Range(0, Names.Length).Where(w => _at[w] == Place.Nexus && now - _since[w] >= stayed).ToList();
                return ready.Count == 0 ? null : ready.OrderBy(w => _since[w]).First();
            }
        }

        private static IEnumerable<int> Shuffled() => Enumerable.Range(0, Names.Length).OrderBy(_ => Random.Shared.Next());

        public string Status()
        {
            lock (_lock)
                return (On ? "On" : "Off") + ": " + string.Join(", ", Enumerable.Range(0, Names.Length).Select(w => $"{Names[w]} {(_at[w] == Place.Away ? "away" : _at[w] == Place.Nexus ? "in the Nexus" : _at[w] == Place.Realm ? "in Realm 2" : $"in {_in[w]?.GetDisplayName()}")}"))
                    + $"; the realm has room for {_wanted}";
        }
    }
}
