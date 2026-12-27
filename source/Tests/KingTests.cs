using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.logic;
using Xunit;

namespace Tests
{
    // The King's Royal Decree (Player.Decree.cs).
    public class KingTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // the King's ability slot is the scepters' own (no longer the Priest's tome), and he starts
        // with the lowest
        [Fact]
        public void TheKingHoldsAScepter()
        {
            var data = Data.Value;
            var king = data.ObjectDescs[data.IdToObjectType["King"]] as PlayerDesc;
            Assert.NotNull(king);
            Assert.Equal(134, king.SlotTypes[1]);
            Assert.Equal(17, king.SlotTypes[0]);
            var start = data.Items[(ushort)king.Equipment[1]];
            Assert.Equal(134, start.SlotType);
            Assert.Equal(0, start.Tier);
        }

        // nine scepters, T0 to T8, each a Royal Decree stronger than the one below
        [Fact]
        public void EveryScepterIsARoyalDecree()
        {
            var data = Data.Value;
            var scepters = data.Items.Values.Where(i => i.SlotType == 134 && i.Tier >= 0).OrderBy(i => i.Tier).ToList();
            Assert.Equal(Enumerable.Range(0, 9), scepters.Select(s => s.Tier));
            ActivateEffect before = null;
            foreach (var s in scepters)
            {
                var eff = Assert.Single(s.ActivateEffects);
                Assert.Equal(ActivateEffects.RoyalDecree, eff.Effect);
                Assert.True(eff.Radius > 0 && eff.MaximumDistance > 0, s.ObjectId);
                Assert.True(eff.ImpactDamage > 0 && eff.DurationMS > 0 && eff.TributeMp > 0, s.ObjectId);
                Assert.True(s.MpCost > eff.TributeMp * Player.TributeMpKills / 2, s.ObjectId + ": the tribute mustn't pay for the decree twice over");
                if (before != null)
                    Assert.True(eff.ImpactDamage > before.ImpactDamage && eff.DurationMS > before.DurationMS
                        && eff.Radius >= before.Radius && eff.TributeMp >= before.TributeMp, s.ObjectId);
                before = eff;
            }
            Assert.Equal(9, Player.DecreeColors.Length);
        }

        // each stack of Tribute is 10 more on a shot, up to ten stacks; the Rust client adds the same
        [Fact]
        public void TributeStacksToTen()
        {
            Assert.Equal(0, Player.TributeBonus(0));
            Assert.Equal(30, Player.TributeBonus(3));
            Assert.Equal(100, Player.TributeBonus(Player.TributeMax));
            Assert.Equal(100, Player.TributeBonus(25));
            Assert.Equal(10, Player.TributeMax);
            Assert.Equal(10_000, Player.TributeHoldMs);
        }

        // a Condemned enemy takes a little more from every hit, not the Curse's quarter
        [Fact]
        public void CondemnedIsFivePercent()
        {
            Assert.Equal(5, Player.CondemnedPercent);
        }

        // the Frozen Court's white bag: a Royal Decree that slows and spreads, a T8's power or near it,
        // in the tomb's frost (its own colour) rather than a tier's
        [Fact]
        public void TheEdictSpreadsTheDecree()
        {
            var data = Data.Value;
            var edict = data.Items[data.IdToObjectType["Edict of the Frozen Court"]];
            Assert.Equal(134, edict.SlotType);
            Assert.Equal(-1, edict.Tier);
            Assert.Equal(6, edict.BagType);
            var eff = Assert.Single(edict.ActivateEffects);
            Assert.Equal(ActivateEffects.RoyalDecree, eff.Effect);
            Assert.Equal(3.5f, eff.Spread);
            Assert.Equal(2f, eff.EffectDuration);
            Assert.Equal(0x9FE8FFu, eff.Color);
            var t8 = data.Items.Values.Single(i => i.SlotType == 134 && i.Tier == 8).ActivateEffects[0];
            Assert.True(eff.ImpactDamage < t8.ImpactDamage && eff.Radius < t8.Radius,
                "the Edict pays for its spreading with a smaller seal than the T8's");
            // the ordinary scepters don't spread
            Assert.All(data.Items.Values.Where(i => i.SlotType == 134 && i.Tier >= 0), s => Assert.Equal(0f, s.ActivateEffects[0].Spread));
        }

        // the Elder Forgotten King's white bag: a Royal Decree that calls the Royal Guard, Tom and
        // Jerry (Player.RoyalGuard.cs), in the old King's red, its icon the last of the scepters'
        [Fact]
        public void TheUnforgottenScepterCallsTheGuard()
        {
            var data = Data.Value;
            var scepter = data.Items[data.IdToObjectType["The Unforgotten Scepter"]];
            Assert.Equal(134, scepter.SlotType);
            Assert.Equal(-1, scepter.Tier);
            Assert.Equal(6, scepter.BagType);
            var eff = Assert.Single(scepter.ActivateEffects);
            Assert.Equal(ActivateEffects.RoyalDecree, eff.Effect);
            Assert.Equal(20000, eff.GuardMs);
            Assert.Equal(Player.GuardColor & 0xFFFFFF, eff.Color);
            var t8 = data.Items.Values.Single(i => i.SlotType == 134 && i.Tier == 8).ActivateEffects[0];
            if (!(eff.ImpactDamage < t8.ImpactDamage && eff.Radius < t8.Radius))
                Assert.Fail("the Unforgotten Scepter pays for its guard with a smaller seal than the T8's");
            // both guards are allies the client knows, not monsters
            foreach (var id in new[] { Player.TomId, Player.JerryId })
            {
                var desc = data.ObjectDescs[data.IdToObjectType[id]];
                Assert.False(desc.Enemy, id);
                Assert.True(desc.Projectiles.Count > 0, id);
            }
            // no other scepter calls them
            Assert.All(data.Items.Values.Where(i => i.SlotType == 134 && i != scepter), s => Assert.Equal(0, s.ActivateEffects[0].GuardMs));
        }

        // a decree's first TributeMpKills enemies to fall pay the King mana, the rest only heal
        [Fact]
        public void OnlyTheFirstFewPayMana()
        {
            Assert.Equal(12, Player.TributeMana(0, 12));
            Assert.Equal(12, Player.TributeMana(Player.TributeMpKills - 1, 12));
            Assert.Equal(0, Player.TributeMana(Player.TributeMpKills, 12));
            Assert.Equal(0, Player.TributeMana(0, -5));
        }

        // the King earns assist credit (AssistCredit) for his decree: a debuffer's share of what
        // others hit a Condemned enemy for, nothing for his own hits, and a buffer's share of what
        // those carrying his Tribute hit anything for
        [Fact]
        public void TheKingEarnsAssistCredit()
        {
            var world = Bare<World>();
            var king = Fighter(world);
            var ally = Fighter(world);

            var condemned = Foe(world);
            condemned.Condemn(new Player.Decree { King = king, Until = Environment.TickCount64 + 5000 });
            condemned.DamageCounter.HitBy(ally, 1000);
            condemned.DamageCounter.HitBy(king, 1000);
            Assert.Equal(1000 * AssistCredit.DebuffRate, condemned.DamageCounter.GetAssists().Single().Value);
            Assert.True(condemned.DamageCounter.AssistedBy(king));

            // his own Tribute earns him nothing on his own hits
            king.GainTribute(king);
            ally.GainTribute(king);
            var other = Foe(world);
            other.DamageCounter.HitBy(king, 1000);
            Assert.False(other.DamageCounter.AssistedBy(king));
            other.DamageCounter.HitBy(ally, 1000);
            Assert.Equal(1000 * AssistCredit.HelpRate, other.DamageCounter.GetAssists().Single().Value);
            Assert.True(other.DamageCounter.AssistedBy(king));
        }

        // a decree that has run out earns nothing
        [Fact]
        public void ASpentDecreeEarnsNoAssistCredit()
        {
            var world = Bare<World>();
            var king = Fighter(world);
            var foe = Foe(world);
            foe.Condemn(new Player.Decree { King = king, Until = Environment.TickCount64 - 1 });
            foe.DamageCounter.HitBy(Fighter(world), 1000);
            Assert.False(foe.DamageCounter.AssistedBy(king));
        }

        // players and enemies with only what a hit needs, without a server or a client behind them
        private static T Bare<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

        private static void Put(object on, string member, object value)
        {
            for (var type = on.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    ?? type.GetField($"<{member}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null)
                    continue;
                field.SetValue(on, value);
                return;
            }
            Assert.Fail($"{on.GetType().Name} has no {member}");
        }

        private static Player Fighter(World world)
        {
            var player = Bare<Player>();
            Put(player, "World", world);
            Put(player, "Helpers", new AssistCover());
            Put(player, "_tribute", new StatTypeValue<int>(player, StatDataType.Tribute, 0));
            var fame = Bare<FameCounter>();
            Put(fame, "Stats", new FameStats());
            Put(player, "FameCounter", fame);
            return player;
        }

        private static Enemy Foe(World world)
        {
            var enemy = Bare<Enemy>();
            Put(enemy, "World", world);
            Put(enemy, "_condemned", new StatTypeValue<int>(enemy, StatDataType.Condemned, 0));
            Put(enemy, "_maximumHP", new StatTypeValue<int>(enemy, StatDataType.MaximumHealth, 100_000));
            Put(enemy, "DamageCounter", new DamageCounter(enemy));
            return enemy;
        }
    }
}
