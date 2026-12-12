using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared.pets;
using Shared.resources;
using WorldServer.core;
using WorldServer.core.worlds;
using WorldServer.logic;
using WorldServer.logic.loot;
using Xunit;

namespace Tests
{
    [Collection("BehaviorDb")]
    public class ChristmasOryxTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));
        private static readonly Lazy<BehaviorDb> Db = new Lazy<BehaviorDb>(() =>
        {
            var server = (GameServer)RuntimeHelpers.GetUninitializedObject(typeof(GameServer));
            typeof(GameServer).GetProperty(nameof(GameServer.Resources)).SetValue(server, Res.Value);
            var db = new BehaviorDb(server);
            db.Initialize();
            return db;
        });

        private static DateTime Utc(int year, int month, int day, int hour = 0) =>
            new DateTime(year, month, day, hour, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<State> AllStates(State state) =>
            new[] { state }.Concat(state.States.SelectMany(AllStates));

        [Fact]
        public void ChristmasOryxReplacesOryxOneOnlyInDecember()
        {
            Assert.Equal(OryxChain.ChamberBoss, OryxChain.BossFor("Oryx's Chamber", Utc(2026, 11, 30, 23)));
            Assert.Equal(OryxChain.ChristmasBoss, OryxChain.BossFor("Oryx's Chamber", Utc(2026, 12, 1)));
            Assert.Equal(OryxChain.ChristmasBoss, OryxChain.BossFor("Oryx's Chamber", Utc(2026, 12, 31, 23)));
            Assert.Equal(OryxChain.ChamberBoss, OryxChain.BossFor("Oryx's Chamber", Utc(2027, 1, 1)));
            Assert.Equal(OryxChain.ChamberBoss, OryxChain.BossFor("Christmas Oryxs Chamber", Utc(2026, 12, 8)));
        }

        [Fact]
        public void ChristmasOryxUsesTheChamberFightAndDropsItsMaxLevelPet()
        {
            var data = Res.Value.GameData;
            var bossType = data.IdToObjectType[OryxChain.ChristmasBoss];
            var boss = Db.Value.Definitions[bossType];
            Assert.Contains(AllStates(boss.Item1), s => s.Name == "Pre Hadouken");
            Assert.Equal(200000, data.ObjectDescs[bossType].MaxHP);
            Assert.Equal(35, data.ObjectDescs[bossType].Defense);
            Assert.Equal(180, data.ObjectDescs[bossType].Size);

            var bossProjectiles = data.ObjectDescs[bossType].Projectiles;
            var chamberProjectileIds = Enumerable.Range(0, 10).Concat(Enumerable.Range(12, 8));
            Assert.All(chamberProjectileIds, id => Assert.Contains(id, bossProjectiles.Keys));
            Assert.All(bossProjectiles.Values, projectile =>
                Assert.Contains(projectile.ObjectId, data.IdToObjectType.Keys));

            var drops = new List<LootDef>();
            foreach (var drop in boss.Item2)
                drop.Populate(drops);
            var petDrop = Assert.Single(drops.Where(d => d.Item == "Lil' Christmas Oryx Generator"));
            Assert.Equal(0.03, petDrop.Probabilty);
            Assert.Equal(0.01, petDrop.RepeatProbability);
            Assert.Equal("christmas-oryx-pet", petDrop.SeasonalKey);
            Assert.Equal(0.05, petDrop.Threshold);
            Assert.Equal(0.015, petDrop.Probabilty * Loot.PetDropRate);
            Assert.Equal(0.005, petDrop.RepeatProbability * Loot.PetDropRate);
            var untieredPool = Assert.Single(drops.Where(d => d.UntieredPool));
            Assert.Equal(0.01, untieredPool.Probabilty);
            Assert.Equal(0.05, untieredPool.Threshold);

            var generator = data.Items[data.IdToObjectType["Lil' Christmas Oryx Generator"]];
            var petType = data.IdToObjectType["Lil' Christmas Oryx"];
            Assert.Equal(70, data.ObjectDescs[petType].Size);
            var effect = Assert.Single(generator.ActivateEffects);
            Assert.Equal(ActivateEffects.PermaPet, effect.Effect);
            Assert.True(effect.MaxPetLevel);
            Assert.Equal("Lil' Christmas Oryx", effect.ObjectId);
            Assert.Equal("Huge", effect.PetSize);
            Assert.Equal(PetLevels.MaxLevel(effect.PetSize), PetLevels.LevelFor(
                PetLevels.XpAt(PetLevels.MaxLevel(effect.PetSize)), PetLevels.MaxLevel(effect.PetSize)));
            Assert.Contains(Db.Value.Definitions, d => d.Key == petType);
        }

        [Fact]
        public void ChristmasOryxChamberHasASeasonalMap()
        {
            const string map = "Dungeons/Oryx's Chamber.jm";
            var eventMap = MapEvents.EventMap(map, MapEvents.Christmas);
            Assert.Equal("Dungeons/Oryx's Chamber Christmas.jm", eventMap);
            Assert.NotNull(Res.Value.GameData.GetWorldData(eventMap));
        }
    }
}
