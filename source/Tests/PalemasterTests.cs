using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Shared;
using Shared.resources;
using WorldServer.core.net.stats;
using WorldServer.core.objects;
using WorldServer.core.structures;
using Xunit;

namespace Tests
{
    // The Palemaster's pale hand and the souls it drags out (Player.PaleHand.cs, PaleSoul.cs).
    public class PalemasterTests
    {
        private static XmlData Data => GameFiles.Resources.GameData;
        private static PlayerDesc Palemaster => Data.ObjectDescs[Data.IdToObjectType["Palemaster"]] as PlayerDesc;
        private static List<Item> Tiered => Data.Items.Values.Where(i => i.SlotType == Player.GraftSlotType && i.Tier >= 0).OrderBy(i => i.Tier).ToList();

        // the grafts' own slot, no longer the Necromancer's skulls, and the lowest to start with
        [Fact]
        public void ThePalemasterWearsAGraft()
        {
            Assert.Equal(new[] { 17, Player.GraftSlotType, 14, 9 }, Palemaster.SlotTypes.Take(4));
            var start = Data.Items[(ushort)Palemaster.Equipment[1]];
            Assert.Equal(Player.GraftSlotType, start.SlotType);
            Assert.Equal(0, start.Tier);
            var others = Data.ObjectDescs.Values.OfType<PlayerDesc>().Where(p => p != Palemaster);
            Assert.All(others, p => Assert.NotEqual(Player.GraftSlotType, p.SlotTypes[1]));
        }

        // nine grafts, T0 to T8, each stronger than the one below, and none with a cooldown
        [Fact]
        public void EveryGraftRipsSouls()
        {
            Assert.Equal(Enumerable.Range(0, 9), Tiered.Select(i => i.Tier));
            Assert.Equal(9, Player.GraftColors.Length);
            ActivateEffect before = null;
            foreach (var g in Tiered)
            {
                var eff = Assert.Single(g.ActivateEffects);
                Assert.Equal(ActivateEffects.RipSoul, eff.Effect);
                Assert.True(eff.MaximumDistance > 0 && eff.Pull > Player.PullMin && eff.Radius > 0 && eff.Hops == 2, g.ObjectId);
                Assert.False(eff.Onward || eff.TearMp > 0, g.ObjectId);
                if (before != null)
                    Assert.True(eff.ImpactDamage > before.ImpactDamage && eff.Brim > before.Brim && eff.TotalDamage > before.TotalDamage
                        && eff.DurationMS >= before.DurationMS, g.ObjectId);
                before = eff;
            }
            Assert.All(Data.Items.Values.Where(i => i.SlotType == Player.GraftSlotType), g => Assert.True(g.Cooldown < 1, g.ObjectId));
        }

        // a perfect T8 cast pays for its mana about as the reworked classes' do, and a maxed Palemaster
        // with a T12 staff (2 shots of 152, 7.57 times a second) can tear its soul in time
        [Fact]
        public void ATopGraftIsWorthItsMana()
        {
            const double shot = 152, perSecond = 2 * 7.57, defense = 50;
            var t8 = Tiered[8];
            var eff = t8.ActivateEffects[0];
            var throughSoul = shot - PaleSoul.DefenseOf((int)defense);
            Assert.InRange(eff.Brim / (throughSoul * perSecond), 1.5, eff.DurationMS / 1000.0 * 0.75);
            var more = eff.Brim * (1 - (shot - defense) / throughSoul);
            var cast = (eff.ImpactDamage + eff.TotalDamage) * Player.WisAbilityMult(85, 85) + more;
            Assert.InRange(cast / t8.MpCost, 12, 26);
        }

        // the untiered three: one goes on when a soul tears, one pays mana, one reaches further out
        [Fact]
        public void TheUntieredGrafts()
        {
            ActivateEffect Eff(string id)
            {
                var item = Data.Items[Data.IdToObjectType[id]];
                Assert.Equal(Player.GraftSlotType, item.SlotType);
                Assert.Equal(-1, item.Tier);
                Assert.Equal(6, item.BagType);
                return Assert.Single(item.ActivateEffects);
            }
            var t8 = Tiered[8].ActivateEffects[0];
            var ghost = Eff("The Ghost God's Grasp");
            Assert.True(ghost.Onward && ghost.Hops == 4 && ghost.TotalDamage < t8.TotalDamage);
            var davy = Eff("Dead Man's Handshake");
            Assert.Equal(40, davy.TearMp);
            // never a graft that pays for itself
            Assert.True(davy.TearMp < Data.Items[Data.IdToObjectType["Dead Man's Handshake"]].MpCost / 2);
            var unborn = Eff("Hand of the Unborn");
            Assert.True(unborn.Pull > t8.Pull && unborn.DurationMS == 6000 && unborn.Brim > t8.Brim && unborn.Radius > t8.Radius);
        }

        // a soul is dragged towards its Palemaster, short of them, and never into what's in the way
        [Fact]
        public void ASoulStandsBetween()
        {
            var at = Player.SoulSpot(10, 10, 19, 10, 4, (x, y) => true);
            Assert.Equal(14f, at.X, 3);
            Assert.Equal(10f, at.Y, 3);
            // close by, it stops short of them, but always comes out
            Assert.Equal(12.75f, Player.SoulSpot(10, 10, 14, 10, 4, (x, y) => true).X, 3);
            Assert.Equal(10 + Player.PullMin, Player.SoulSpot(10, 10, 11, 10, 4, (x, y) => true).X, 3);
            Assert.Equal(10 + Player.PullMin, Player.SoulSpot(10, 10, 10, 10, 4, (x, y) => true).Y, 3);
            // a wall from x = 12 on
            Assert.InRange(Player.SoulSpot(10, 10, 19, 10, 4, (x, y) => x < 12).X, 11.5f, 11.99f);
            // walled in, it stays on its body
            Assert.Equal(10f, Player.SoulSpot(10, 10, 19, 10, 4, (x, y) => false).X, 3);
        }

        [Fact]
        public void ASoulHasHalfTheDefense()
        {
            Assert.Equal(25, PaleSoul.DefenseOf(50));
            Assert.Equal(0, PaleSoul.DefenseOf(1));
            Assert.Equal(0, PaleSoul.DefenseOf(0));
        }

        // a piercing shot wounds a body through its soul or on itself, never both; other bodies aren't
        // spared for it, and one that comes back still strikes the same one again
        [Fact]
        public void APiercingShotCountsOnce()
        {
            Player.ValidatedProjectile Shot() => (Player.ValidatedProjectile)RuntimeHelpers.GetUninitializedObject(typeof(Player.ValidatedProjectile));
            var shot = Shot();
            Assert.True(shot.Wounds(7, true));
            Assert.False(shot.Wounds(7, false));
            Assert.True(shot.Wounds(8, false));
            Assert.False(shot.Wounds(8, true));
            Assert.True(shot.Wounds(8, false));
            Assert.True(Shot().Wounds(0, false));
        }

        // the look says what happens and whose graft it is (soul.rs reads it so)
        [Fact]
        public void TheLookCarriesTheTier()
        {
            Assert.Equal(Player.SoulRip + 16 * 8, Player.SoulLookCode(Player.SoulRip, 8));
            Assert.Equal(Player.SoulLeap, Player.SoulLookCode(Player.SoulLeap, -1));
        }

        // it's an <Enemy/> to the client, so shots strike it, and nothing the server's areas look for
        [Fact]
        public void ASoulIsNoEnemyOfTheServers()
        {
            var desc = Data.ObjectDescs[PaleSoul.Type];
            Assert.Equal("Pale Soul", desc.IdName);
            Assert.True(desc.Enemy);
            Assert.False(typeof(Enemy).IsAssignableFrom(typeof(PaleSoul)));
            Assert.True(typeof(StaticObject).IsAssignableFrom(typeof(PaleSoul)));
        }

        // a Palemaster from before the grafts: a skull becomes the graft of its tier, an untiered one's
        // a T6; the Necromancer's stay skulls
        [Fact]
        public void AnOldSkullBecomesAGraft()
        {
            var necromancer = Data.ObjectDescs[Data.IdToObjectType["Necromancer"]] as PlayerDesc;
            foreach (var (id, tier) in new[] { ("Necrotic Skull", 0), ("Essence Tap Skull", 4), ("Sacrilege Skull", 8), ("Skull of Endless Torment", 6) })
            {
                var skull = Data.Items[Data.IdToObjectType[id]];
                var graft = Player.AbilityForOld(Data, Palemaster.SlotTypes, skull);
                Assert.Equal(Player.GraftSlotType, graft.SlotType);
                Assert.Equal(tier, graft.Tier);
                Assert.Null(Player.AbilityForOld(Data, necromancer.SlotTypes, skull));
            }
            Assert.Null(Player.AbilityForOld(Data, Palemaster.SlotTypes, null));
            // a spell in a Palemaster's hands was never theirs
            Assert.Null(Player.AbilityForOld(Data, Palemaster.SlotTypes, Data.Items.Values.First(i => i.SlotType == 11)));
        }

        // whose soul the hand takes: the nearest to the aim that's still in its body, a soul's own body
        // when the aim is at the soul, and one another holds only when there's nobody else
        [Fact]
        public void TheHandPicksTheNearest()
        {
            var (near, far) = (Foe(10, 10), Foe(12, 10));
            var both = new[] { far, near };
            Assert.Same(near, Player.PickBody(both, new Position(10.4f, 10), null));
            Assert.Same(far, Player.PickBody(both, new Position(11.4f, 10), null));
            Assert.Null(Player.PickBody(Array.Empty<Enemy>(), new Position(10, 10), null));

            // another's hand has the nearest: the other is taken, or it's struck if it's alone
            near.Soul = Soul(near, 7, 10);
            Assert.Same(far, Player.PickBody(both, new Position(10, 10), null));
            Assert.Same(near, Player.PickBody(new[] { near }, new Position(10, 10), null));

            // our own, aimed at by its soul 3 tiles off, with its body out of the aim's reach
            Assert.Same(near, Player.PickBody(Array.Empty<Enemy>(), new Position(7, 10), near.Soul));
            Assert.Same(near, Player.PickBody(new[] { near }, new Position(10, 10), near.Soul));
        }

        // wounds count down what it takes to tear; what doesn't hurt doesn't count
        [Fact]
        public void WoundsTearASoul()
        {
            var soul = Soul(Foe(10, 10), 7, 10, 500);
            Assert.False(soul.Wound(0));
            Assert.False(soul.Wound(-5));
            Assert.False(soul.Wound(499));
            Assert.Equal(1, soul.Health);
            Assert.True(soul.Wound(900));
            Assert.Equal(0, soul.Health);
        }

        private static Enemy Foe(float x, float y)
        {
            var foe = Bare<Enemy>();
            At(foe, x, y);
            Put(foe, "ObjectDesc", Data.ObjectDescs[Data.IdToObjectType["Pirate"]]);
            Put(foe, "_conditionEffectManager", new ConditionEffectManager(foe));
            Put(foe, "_maximumHP", new StatTypeValue<int>(foe, StatDataType.MaximumHealth, 1000));
            return foe;
        }

        private static PaleSoul Soul(Enemy body, float x, float y, int brim = 1000)
        {
            var soul = Bare<PaleSoul>();
            At(soul, x, y);
            Put(soul, "Body", body);
            Put(soul, "_hp", new StatTypeValue<int>(soul, StatDataType.Health, brim));
            return soul;
        }

        private static void At(Entity e, float x, float y)
        {
            Put(e, "_x", new StatTypeValue<float>(e, StatDataType.None, x));
            Put(e, "_y", new StatTypeValue<float>(e, StatDataType.None, y));
            Put(e, "_size", new StatTypeValue<int>(e, StatDataType.Size, 100));
        }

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
    }
}
