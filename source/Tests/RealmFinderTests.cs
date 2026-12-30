using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Shared;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.worlds;
using WorldServer.core.worlds.realm2;
using WorldServer.logic;
using WorldServer.networking.packets.outgoing;
using Xunit;
using Xunit.Abstractions;

namespace Tests
{
    // What can be tracked in a realm (RealmFinder), read from the real behaviours.
    [Collection("BehaviorDb")]
    public class RealmFinderTests
    {
        private static readonly Lazy<(XmlData Data, PortalSources Portals, RealmFinder Finder)> Read = new(() =>
        {
            var res = GameFiles.Resources;
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, res);
            var db = new BehaviorDb(server);
            db.Initialize();
            var portals = new PortalSources(db, res.GameData, res.ResourcePath ?? Path.Combine(AppContext.BaseDirectory, "resources"));
            return (res.GameData, portals, new RealmFinder(res.GameData, portals));
        });

        private readonly ITestOutputHelper _out;

        public RealmFinderTests(ITestOutputHelper output) => _out = output;

        private static RealmFinder Finder => Read.Value.Finder;

        private static List<(string Name, double Chance, string[] Lands)> From(string dungeon) =>
            Finder.Dungeons.Single(d => d.Value.Name == dungeon) is var (portal, (_, from))
                ? from.Select(s => (s.Name, s.Portals[portal], s.Lands.Select(l => RealmFinder.Lands[l].Key).ToArray())).ToList() : null;

        // Not a check: the whole list, for reading over
        [Fact]
        public void ListThem()
        {
            foreach (var (_, (name, from)) in Finder.Dungeons.OrderBy(d => d.Value.Name))
                _out.WriteLine($"{name}: " + string.Join("; ", From(name).Select(s => $"{s.Name} {s.Chance:0.###} ({string.Join(", ", s.Lands)})")));
            _out.WriteLine($"{Finder.Sources.Count} monsters: " + string.Join(", ", Finder.Sources.Select(s => s.Name)));
        }

        [Fact]
        public void TheBeachzoneIsTheTidepoolsQuests()
        {
            var from = From("Beachzone");
            Assert.Equal(new[] { "Ancient Snapper", "Shellback Champion" }, from.Select(s => s.Name).OrderBy(n => n));
            Assert.All(from, s => Assert.Equal((0.3, "hermit"), (Math.Round(s.Chance, 3), s.Lands.Single())));
        }

        [Fact]
        public void ThePirateCaveComesFromThePiratesOnTheShore()
        {
            var from = From("Pirate Cave");
            Assert.Equal(new[] { "starter" }, from.Single(s => s.Name == "Pirate").Lands);
            Assert.Equal(0.03, from.Single(s => s.Name == "Pirate").Chance, 3);
            Assert.Equal(from.OrderByDescending(s => s.Chance).Select(s => s.Chance), from.Select(s => s.Chance));
            // a mage's warriors, who only come with one
            var warrior = Finder.Sources.Single(s => s.Name == "Goblin Warrior");
            Assert.Contains(Read.Value.Data.IdToObjectType["Goblin Mage"], warrior.Bringers);
        }

        // An event opens what its parts and helpers do, in its own name.
        [Theory]
        [InlineData("Hermit God", "Ocean Trench", "hermit")]
        [InlineData("Ghost Ship", "Davy Jones' Locker", "ship")]
        [InlineData("Garnet Statue", "Mountain Temple", "garden")]
        [InlineData("Lucky Djinn", "The Crawling Depths", "midlands")]
        [InlineData("Lost Sentry", "Lost Halls", "lost")]
        [InlineData("Mysterious Crystal", "Deadwater Docks", "godlands")]
        public void WhatABossBringsOpensInItsName(string monster, string dungeon, string land)
        {
            var source = From(dungeon).Single(s => s.Name == monster || s.Name.Contains(monster));
            Assert.Contains(land, source.Lands);
        }

        // Every monster of the realm's that opens a dungeon can be tracked, and everything tracked has a
        // land of its own, and a monster in the game's data.
        [Fact]
        public void NothingIsMissing()
        {
            Assert.All(Finder.Sources, s =>
            {
                Assert.NotEmpty(s.Lands);
                Assert.True(s.Lands.Min >= 0, s.Name);
                Assert.Contains(s.Type, s.Types);
                Assert.False(string.IsNullOrWhiteSpace(s.Name));
            });
            foreach (var theme in Realm2Themes.Events)
            {
                var land = RealmFinder.LandOf(theme.Key);
                Assert.Contains(Finder.Sources, s => s.EventId == theme.Event && s.Lands.Contains(land));
                Assert.Equal(theme.Quests.Length, Finder.Sources.Count(s => s.Kind == RealmFinder.Quest && s.Lands.Contains(land)));
                Assert.True(Finder.Dungeons.Values.Any(d => d.From.Any(s => s.Lands.Contains(land))), $"{theme.Name} leads to no dungeon");
            }
            Assert.True(Finder.Dungeons.Count > 25, $"only {Finder.Dungeons.Count} dungeons");
        }

        // the land a monster is said to live in is the one its terrain is painted in
        [Fact]
        public void TerrainsLieInTheirLands()
        {
            var (canvas, layout) = new Realm2Generator(Read.Value.Data, 11).Generate();
            foreach (var terrain in RealmManager.MonstersByTerrain.Select(m => m.Terrain).Distinct())
            {
                var on = new Dictionary<string, int>();
                for (var x = 0; x < layout.Width; x++)
                    for (var y = 0; y < layout.Height; y++)
                        if (canvas.IsSet(x, y) && canvas.At(x, y).Terrain == terrain && layout.AreaAt(x, y) is Realm2Area area)
                            on[area.Kind] = on.GetValueOrDefault(area.Kind) + 1;
                if (on.Count > 0)
                    Assert.True(on.MaxBy(o => o.Value).Key == RealmFinder.LandOf(terrain), $"{terrain}: {string.Join(", ", on)}");
            }
        }

        [Theory]
        [InlineData("beachzone", TrackKind.Dungeon, "Beachzone")]
        [InlineData("pirate cave", TrackKind.Dungeon, "Pirate Cave")]
        [InlineData("pirate", TrackKind.Monster, "Pirate")]
        [InlineData("tidepools", TrackKind.Land, "the Tidepools")]
        [InlineData("The Tidepools", TrackKind.Land, "the Tidepools")]
        [InlineData("ancient snap", TrackKind.Monster, "Ancient Snapper")]
        [InlineData("davy jones locker", TrackKind.Dungeon, "Davy Jones' Locker")]
        [InlineData("sprite world", TrackKind.Dungeon, "Sprite World")]
        public void FindsByName(string words, TrackKind kind, string name)
        {
            var found = Finder.Find(words);
            Assert.NotNull(found);
            Assert.Equal((kind, name), (found.Value.Kind, found.Value.Name));
        }

        [Fact]
        public void FindsNothingForNonsense()
        {
            Assert.Null(Finder.Find("xyzzy plugh"));
            Assert.Null(Finder.Find(" "));
        }

        // The bytes the client reads (client-rs/crates/proto): outside a realm, and a state.
        [Fact]
        public void TheListWritesWhole()
        {
            var stream = new MemoryStream();
            new TrackList { Finder = Finder }.Write(new NetworkWriter(stream));
            _out.WriteLine($"{stream.Length} bytes");
            Assert.InRange(stream.Length, 1000, 20000);
            var state = new MemoryStream();
            new TrackState { Status = 1, Kind = 1, Id = 0x742, Source = 0x794e, ObjectId = 7, X = 1.5f, Y = 2, Land = 6, Chance = 0.3, Wait = 2, Waystone = 9 }.Write(new NetworkWriter(state));
            Assert.Equal("010107427" + "94E000000073FC000004000000006012C0200000009", Convert.ToHexString(state.ToArray()));
        }
    }
}
