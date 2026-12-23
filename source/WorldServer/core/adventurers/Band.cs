using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// Some of the Lantern Company with players in a dungeon (World.Band): those who were by a
    /// player who went in from Realm 2, those /help brought, and on Oryx's chain, from the castle a
    /// realm's close leads to, as many as there's room for. They follow a player and back them up: a
    /// monster is theirs to shoot once a player has hit it, or another of its kind here, so nobody's
    /// boss is woken and no puzzle spoilt. They go on to the next stage, or dungeon, with the players
    /// once this one is done, and home when nobody is left, or somebody says /dismiss.
    /// </summary>
    public sealed class Band : Party
    {
        private readonly List<(int Who, float In)> _due = new List<(int Who, float In)>();
        private readonly HashSet<ushort> _known = new HashSet<ushort>();    // kinds of monster players have hit here
        private readonly HashSet<int> _bosses = new HashSet<int>();         // bosses they've had a word about
        private Player _leader;
        private float _second, _alone;
        private bool _hello;

        private Band(World world) : base(world)
        {
        }

        /// <summary>Whether they go into a place: dungeons and Oryx's chain, not the Arena, the minigames, a
        /// climb, or what's for one player or for admins.</summary>
        public static bool Goes(World world) =>
            Player.KindOf(world) == VisitRules.Kind.Instance && world.InstanceType == Shared.resources.WorldResourceInstanceType.Dungeon
            && world.OwnedBy == 0 && world.MaxPlayers != 1 && !world.Begun && !world.DisableShooting && !world.DefeatToNexus
            && !world.IdName.Contains("Arena") && !world.IdName.Contains("Zombies") && world.IdName != "Trial of Souls"
            && world.GetType().Namespace is { } from && !from.Contains("doomed") && !from.Contains("crucible")
            && SealedDungeons.WhyAdminsOnly(world.IdName) == null;

        private static bool Open(World world) => world.GameServer.Company.On && !world.GameServer.Draining;

        // ---- how they come to be here

        /// <summary>A player has come into a world: whoever was with them follows, a moment later.</summary>
        public static void PlayerIn(World world, Player player)
        {
            if (!Open(world) || player.IsHardMode || !Goes(world))
                return;
            // (by then the world they left has seen them go: PlayerOut)
            world.StartNewTimer(2500, (w, t) =>
            {
                if (!Here(player, world) || !Open(world))
                    return;
                var company = world.GameServer.Company;
                var room = CompanyRules.InDungeon(world.Players.Count, OryxChain.IsStage(world)) - (world.Band?.Count ?? 0);
                var who = company.Follow(player.AccountId, world, room);
                // a realm's close: all of them, whoever they were with
                if (who.Length == 0 && world.Band == null && OryxChain.IsStage(world) && world.ParentWorld is RealmWorld { HasNexusPortal: true })
                    who = company.Take(room, world, true);
                if (who.Length > 0)
                    (world.Band ??= new Band(world)).Bring(player, who, 0.5f);
            });
        }

        /// <summary>A player has left a world: those with them may follow, where that's to a dungeon.</summary>
        public static void PlayerOut(World world, Player player)
        {
            if (player.IsHardMode)
                return;
            var with = world is RealmWorld realm ? realm.Company?.With(player) : world.Band is { } band && (band.Finished = band.Done) ? band.Members.Keys.ToArray() : null;
            if (with is { Length: > 0 })
                world.GameServer.Company.Invite(player.AccountId, with);
        }

        /// <summary>/help: those who are free come. What to tell whoever called, or null when nobody does.</summary>
        public static string Help(Player player)
        {
            var world = player.World;
            if (player.IsHardMode || !Open(world) || !Goes(world))
                return null;
            var room = CompanyRules.ForHelp(world.Players.Count, OryxChain.IsStage(world)) - (world.Band?.Count ?? 0);
            var who = world.GameServer.Company.Take(room, world, false);
            if (who.Length == 0)
                return world.Band?.Count > 0 ? "The Lantern Company is with you already." : null;
            (world.Band ??= new Band(world)).Bring(player, who, 2.5f);
            return $"{List(who)} of the Lantern Company {(who.Length == 1 ? "is" : "are")} on the way.";
        }

        private int Count => Members.Count + _due.Count;

        /// <summary>For another thread: this place is done, and they may go on with whoever leaves it.</summary>
        public bool Finished { get; private set; }

        private void Bring(Player player, int[] who, float after)
        {
            _leader ??= player;
            _alone = 0;
            _hello = false;
            foreach (var w in who)
            {
                _due.Add((w, after));
                after += 0.6f + (float)Random.Shared.NextDouble() * 1.4f;
            }
        }

        // this place is done, or empty: time to go on
        private bool Done => World.Players.Count == 0 || World.StageBossDown || World.QuestKills > 0 && World.Quests.Values.All(q => q.Dead);

        // ---- each tick of the world's

        public void Update(ref TickTime time)
        {
            if (Count == 0)
                return;
            Begin(ref time);
            var dt = time.DeltaTime;
            _second -= dt;
            if (_second <= 0)
            {
                _second = 1;
                Attend();
            }
            if (_leader == null)
                return;
            for (var i = _due.Count - 1; i >= 0; i--)
            {
                _due[i] = (_due[i].Who, _due[i].In - dt);
                if (_due[i].In > 0 || Near(_leader, 3, _due[i].Who * MathF.PI / 4) is not { } at)
                    continue;
                Add(_due[i].Who, at);
                _due.RemoveAt(i);
            }
            foreach (var m in Members.Values)
            {
                if (m.Entity.World == null || Jumping(m, dt))
                    continue;
                Accompany(m, _leader, dt);
                if (m.Foe != null && Boss(m.Foe) && _bosses.Add(m.Foe.Id))
                    Talk.Say(m.Entity, CompanyLines.When.Boss, now: true);
            }
        }

        // each second: whom they follow, who has been called away, and whether to go home
        private void Attend()
        {
            Finished = Done;
            foreach (var who in Members.Keys.Where(w => !Company.IsIn(w, World)).ToArray())
                Remove(who);
            _due.RemoveAll(d => !Company.IsIn(d.Who, World));
            if (!Company.On || World.GameServer.Draining)
            {
                GoHome();
                return;
            }
            if (!Here(_leader, World))
                _leader = World.Players.Values.Where(p => Here(p, World) && !p.IsHardMode)
                    .OrderBy(p => Members.Values.Select(m => m.Entity.DistTo(p)).DefaultIfEmpty(0).Min()).FirstOrDefault();
            _alone = _leader == null ? _alone + 1 : 0;
            if (_alone >= CompanyRules.WaitS)
            {
                GoHome();
                return;
            }
            if (_leader == null)
                return;
            foreach (var e in World.EnemiesCollision.HitTest(_leader.X, _leader.Y, 15))
                if (e is Enemy foe && !Boss(foe) && HitByPlayers(foe))
                    _known.Add(foe.ObjectType);
            if (!_hello && Members.Values.FirstOrDefault() is { } first && _due.Count == 0)
                _hello = Talk.Say(first.Entity, CompanyLines.When.Join, now: true);
            else if (Members.Count > 0 && Random.Shared.NextDouble() < 0.05)
                Chatter(Members.Values.ElementAt(Random.Shared.Next(Members.Count)));
        }

        public void GoHome()
        {
            foreach (var who in Members.Keys.ToArray())
                Remove(who);
            _due.Clear();
            Company.Release(World);
        }

        /// <summary>A boss has fallen: one of them cheers.</summary>
        public void BossDown() => World.StartNewTimer(2500, (w, t) =>
        {
            if (Members.Count > 0)
                Talk.Say(Members.Values.ElementAt(Random.Shared.Next(Members.Count)).Entity, CompanyLines.When.Event, now: true);
        });

        protected override bool Fair(Enemy foe) => HitByPlayers(foe) || !Boss(foe) && _known.Contains(foe.ObjectType);

        protected override (int Hit, int Floor) Share(Enemy foe, float cadence) => Boss(foe)
            ? (CompanyRules.BossHit(foe.MaxHealth, cadence, Members.Count), CompanyRules.BossFloor(foe.MaxHealth))
            : (CompanyRules.DungeonHit(foe.MaxHealth, cadence), 0);

        public string Status() => $"with {_leader?.Name ?? "nobody"}: {Where()}{(_due.Count > 0 ? $", coming: {List(_due.Select(d => d.Who))}" : "")}";
    }
}
