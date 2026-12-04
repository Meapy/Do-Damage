using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Shared.resources;
using WorldServer.core.resurrection;
using WorldServer.core.worlds;
using Xunit;

namespace Tests
{
    // The realm's Empowered events (core/worlds/RealmManager.Empowered.cs): which events come
    // Empowered and their lines, the shots each heart carries for it in the game data
    // (tools/realm_empowered.py, build_realm2.py), its signature phase (EmpoweredRealmPhases), how
    // often one comes, what its kills give, and a snapshot keeping it.
    public class EmpoweredEventsTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        private static Dictionary<string, string[]> EventParts() =>
            (Dictionary<string, string[]>)typeof(RealmManager).GetField("EventParts", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        // every event that comes Empowered runs in the realm and has its line; every line's event can
        // come Empowered (the Lucky Ent God and Djinn, with no line, never do)
        [Fact]
        public void EveryLineComesEmpowered()
        {
            var parts = EventParts();
            foreach (var (evt, lineEvent) in RealmManager.EmpoweredLines)
            {
                Assert.True(parts.ContainsKey(evt), $"{evt} isn't a realm event");
                Assert.Contains(RealmLines.All, l => l.Event == lineEvent);
            }
            Assert.Equal(RealmLines.All.Select(l => l.Event).OrderBy(e => e), RealmManager.EmpoweredLines.Values.OrderBy(e => e));
            Assert.DoesNotContain("Lucky Ent God", RealmManager.EmpoweredLines.Keys);
        }

        // each event's heart (the part it's counted by) has a signature phase, and with it the
        // shared phases in order; the hearts are the events' counted parts
        [Fact]
        public void EveryHeartHasItsSignaturePhase()
        {
            var parts = EventParts();
            var hearts = RealmManager.EmpoweredLines.Keys.Select(e => parts[e][0]).ToList();
            Assert.Equal(hearts.OrderBy(h => h), EmpoweredRealmPhases.Hearts.OrderBy(h => h));
            var names = new HashSet<string>();
            foreach (var heart in hearts)
            {
                var own = EmpoweredRealmPhases.For(heart).ToList();
                Assert.Single(own);
                Assert.True(names.Add(own[0].Name), $"{own[0].Name} twice");
                Assert.Equal(EmpoweredRealmPhases.Below, own[0].Below);
                Assert.NotNull(own[0].Run);
                Assert.False(string.IsNullOrEmpty(own[0].Line), $"{heart}'s phase says nothing");
                var all = EmpoweredPhases.For(new BossInfo { Boss = heart });
                Assert.Equal(5, all.Count);
                Assert.Equal(all.OrderByDescending(p => p.Below).Select(p => p.Name), all.Select(p => p.Name));
            }
            Assert.Empty(EmpoweredRealmPhases.For("Lucky Ent God"));
        }

        // every heart carries the souls' shots and its two signature shots, on the server and in the
        // client's copy, the souls' silencing; the bolt's damage in the Elder bosses' range (their
        // blasts are capped, Arena.BlastCap)
        [Fact]
        public void EveryHeartCarriesItsShots()
        {
            var data = Res.Value.GameData;
            var parts = EventParts();
            foreach (var evt in RealmManager.EmpoweredLines.Keys)
            {
                var heart = parts[evt][0];
                var desc = data.ObjectDescs[data.IdToObjectType[heart]];
                foreach (var id in new[] { Arena.Bolt, Arena.FastBolt, Arena.Orb, Arena.Shard, Arena.Sig0, Arena.Sig1 })
                    Assert.True(desc.Projectiles.ContainsKey(id), $"{heart} has no shot {id}");
                foreach (var id in new[] { Arena.Bolt, Arena.FastBolt, Arena.Orb, Arena.Shard })
                    Assert.Contains(desc.Projectiles[id].Effects, e => e.Effect == ConditionEffectIndex.Quiet);
                Assert.InRange(desc.Projectiles[Arena.Bolt].MinDamage, 20, 250);
            }
        }

        // the server's and the client's copies of the hearts' XML hold the same shots (Realm 2's
        // come from build_realm2.py, which writes both)
        [Fact]
        public void TheClientHasTheSameShots()
        {
            var root = AppContext.BaseDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "client", "src")))
                root = Path.GetDirectoryName(root);
            Assert.NotNull(root);
            var pairs = new[]
            {
                ("prod/EmbeddedData_EncountersCXML.xml", "prod/xmls/Encounters.xml"),
                ("prod/EmbeddedData_mountainTempleObjectCXML.xml", "prod/xmls/mountainTempleObject.xml"),
                ("prod/EmbeddedData_epicHiveObjectsCXML.xml", "prod/xmls/epicHiveObjects.xml"),
            };
            const string begin = "<!-- Empowered realm event";
            foreach (var (server, client) in pairs)
            {
                var s = Blocks(File.ReadAllText(Path.Combine(root, "source", "Shared", "resources", "xml", server)), begin);
                var c = Blocks(File.ReadAllText(Path.Combine(root, "client", "src", "kabam", "rotmg", "assets", client)), begin);
                Assert.NotEmpty(s);
                Assert.Equal(s, c);
            }
        }

        // each marked block's shots, the whitespace left out
        private static List<string> Blocks(string text, string begin)
        {
            var list = new List<string>();
            for (var at = text.IndexOf(begin, StringComparison.Ordinal); at >= 0; at = text.IndexOf(begin, at + 1, StringComparison.Ordinal))
            {
                var end = text.IndexOf("<!-- end of the Empowered realm event's shots -->", at, StringComparison.Ordinal);
                Assert.True(end > at);
                list.Add(string.Concat(text[at..end].Where(c => !char.IsWhiteSpace(c))));
            }
            return list;
        }

        // one in twenty comes Empowered, more with a crowd, at most one in eight or so
        [Fact]
        public void HowOftenOneComesEmpowered()
        {
            Assert.Equal(0.05, RealmLines.EmpoweredChance(1), 6);
            Assert.Equal(0.05, RealmLines.EmpoweredChance(6), 6);
            Assert.Equal(0.07, RealmLines.EmpoweredChance(10), 6);
            Assert.Equal(0.12, RealmLines.EmpoweredChance(85), 6);
            for (var n = 1; n < 100; n++)
                Assert.True(RealmLines.EmpoweredChance(n + 1) >= RealmLines.EmpoweredChance(n));
        }

        // its kills give double cores (four times on its bounty day), the Realmstone as ever
        [Fact]
        public void AnEmpoweredEventGivesDoubleCores()
        {
            foreach (var line in RealmLines.All)
            {
                var plain = RealmLines.PerKill(line, false, false);
                var empowered = RealmLines.PerKill(line, false, false, true);
                Assert.Equal(plain.Stone, empowered.Stone, 6);
                Assert.Equal(2.0, empowered.Cores * line.Kills, 6);
                Assert.Equal(4.0, RealmLines.PerKill(line, false, true, true).Cores * line.Kills, 6);
            }
            Assert.Equal(3, RealmLines.EmpoweredForged);
        }

        // a snapshot keeps that a running event came Empowered (a deploy's hand-over brings it back so)
        [Fact]
        public void ASnapshotKeepsItEmpowered()
        {
            var s = new RealmSnapshot { Key = "realm-1" };
            s.Running.Add(new RealmSnapshotEvent { Name = "Cube God", X = 10, Y = 20, Empowered = true });
            s.Running.Add(new RealmSnapshotEvent { Name = "Ghost Ship", X = 30, Y = 40 });
            var back = RealmSnapshots.Read(RealmSnapshots.Write(s));
            Assert.True(back.Running.Single(e => e.Name == "Cube God").Empowered);
            Assert.False(back.Running.Single(e => e.Name == "Ghost Ship").Empowered);
        }
    }
}
