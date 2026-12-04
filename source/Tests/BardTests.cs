using System;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // The Bard's Ballad (Player.Ballad.cs).
    public class BardTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        // nine lutes, T0 to T8, each a Ballad stronger than the one below, and every song a whole
        // number of beats
        [Fact]
        public void EveryLuteIsABallad()
        {
            var data = Data.Value;
            var lutes = data.Items.Values.Where(i => i.SlotType == 28 && i.Tier >= 0).OrderBy(i => i.Tier).ToList();
            Assert.Equal(Enumerable.Range(0, 9), lutes.Select(s => s.Tier));
            ActivateEffect before = null;
            foreach (var l in lutes)
            {
                var eff = Assert.Single(l.ActivateEffects);
                Assert.Equal(ActivateEffects.Ballad, eff.Effect);
                Assert.True(eff.PulseDamage > 0 && eff.NoteDamage > 0 && eff.ImpactDamage > 0 && eff.Harmony > 0, l.ObjectId);
                Assert.True(eff.Radius > 0 && eff.Range > eff.Radius && eff.Amount > 0 && eff.EffectDuration > 0, l.ObjectId);
                Assert.Equal(0, eff.DurationMS % Player.BeatMs);
                // a lute is played many times a song: no cooldown worth the name
                Assert.True(l.Cooldown <= 0.5, l.ObjectId);
                Assert.True(l.MpCost > Player.NoteMp * 4, l.ObjectId);
                if (before != null)
                    Assert.True(eff.NoteDamage > before.NoteDamage && eff.PulseDamage > before.PulseDamage
                        && eff.ImpactDamage > before.ImpactDamage && eff.DurationMS >= before.DurationMS
                        && eff.Harmony >= before.Harmony, l.ObjectId);
                before = eff;
            }
            Assert.Equal(9, Player.SongColors.Length);
        }

        // every untiered lute sings too, as well as whatever else it did
        [Fact]
        public void EveryLuteSings()
        {
            var lutes = Data.Value.Items.Values.Where(i => i.SlotType == 28).ToList();
            Assert.True(lutes.Count >= 15);
            foreach (var l in lutes)
                Assert.Contains(l.ActivateEffects, e => e.Effect == ActivateEffects.Ballad);
        }

        // the Bard starts with the lowest lute
        [Fact]
        public void TheBardStartsWithANovicesLute()
        {
            var data = Data.Value;
            var bard = data.ObjectDescs[data.IdToObjectType["Bard"]] as PlayerDesc;
            Assert.NotNull(bard);
            Assert.Equal(28, bard.SlotTypes[1]);
            Assert.Equal(0, data.Items[(ushort)bard.Equipment[1]].Tier);
        }

        // a press is judged against the nearest beat, never the strum that began it
        [Fact]
        public void NotesAreJudgedOnTheNearestBeat()
        {
            Assert.Equal((1, 0), Player.NearestBeat(1000, 8, 1000 + Player.BeatMs));
            Assert.Equal((2, 40), Player.NearestBeat(1000, 8, 1000 + 2 * Player.BeatMs - 40));
            Assert.Equal((3, 100), Player.NearestBeat(1000, 8, 1000 + 3 * Player.BeatMs + 100));
            // before the first beat: the first, far off
            Assert.Equal(1, Player.NearestBeat(1000, 8, 1000).Beat);
            Assert.Equal(Player.BeatMs, Player.NearestBeat(1000, 8, 1000).Off);
            // past the last: the last
            Assert.Equal(8, Player.NearestBeat(0, 8, 20 * Player.BeatMs).Beat);
            Assert.Equal(Player.Grade.Perfect, Player.Judge(0));
            Assert.Equal(Player.Grade.Perfect, Player.Judge(Player.PerfectMs));
            Assert.Equal(Player.Grade.Good, Player.Judge(Player.PerfectMs + 1));
            Assert.Equal(Player.Grade.Good, Player.Judge(Player.GoodMs));
            Assert.Equal(Player.Grade.Miss, Player.Judge(Player.GoodMs + 1));
            // half a beat is never in time
            Assert.True(Player.GoodMs < Player.BeatMs / 2);
        }

        // the Crescendo climbs a step a note in time, drops one for a miss, never past its ends
        [Fact]
        public void TheCrescendoClimbsAndSlips()
        {
            Assert.Equal(1, Player.NextCrescendo(0, Player.Grade.Good));
            Assert.Equal(Player.CrescendoMax, Player.NextCrescendo(Player.CrescendoMax, Player.Grade.Perfect));
            Assert.Equal(2, Player.NextCrescendo(3, Player.Grade.Miss));
            Assert.Equal(0, Player.NextCrescendo(0, Player.Grade.Miss));
            Assert.Equal(400, Player.NoteDamageFor(400, Player.Grade.Perfect));
            Assert.Equal(240, Player.NoteDamageFor(400, Player.Grade.Good));
            Assert.Equal(0, Player.NoteDamageFor(400, Player.Grade.Miss));
        }

        // the stat: never 0 while a song plays; the Rust client reads it back (particles/ballad.rs)
        [Fact]
        public void TheSongStatHoldsTierAndCrescendo()
        {
            Assert.Equal(1, Player.SongCode(0, 0));
            Assert.Equal(1 + 3 + 8 * 8, Player.SongCode(8, 3));
            Assert.Equal(1 + Player.CrescendoMax, Player.SongCode(0, 99));
            Assert.Equal(11, Player.SongBeats(8250));
            Assert.Equal(1, Player.SongBeats(0));
        }

        // Inspired sends allies' shots a quarter further, and the Crescendo further still: within
        // what the Rust client trusts of the SpeedMult stat (combat.rs, inspired_speed: 125 to 200)
        [Fact]
        public void TheCrescendoCarriesShotsFurther()
        {
            Assert.Equal(Player.InspiredSpeed, Player.InspiredReach(0));
            Assert.Equal(145, Player.InspiredReach(Player.CrescendoMax));
            Assert.Equal(Player.InspiredReach(Player.CrescendoMax), Player.InspiredReach(99));
            for (var c = 1; c <= Player.CrescendoMax; c++)
                Assert.True(Player.InspiredReach(c) > Player.InspiredReach(c - 1));
            Assert.InRange(Player.InspiredReach(Player.CrescendoMax), 125, 200);
        }
    }
}
