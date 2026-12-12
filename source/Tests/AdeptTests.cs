using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // The Adept: the glyphs drawn with their feet, their quills and the spells they had before
    // (Player.Glyph.cs, Player.Inventory.cs).
    public class AdeptTests
    {
        private static readonly Lazy<XmlData> Data = new Lazy<XmlData>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false).GameData);

        private static PlayerDesc Adept => (PlayerDesc)Data.Value.ObjectDescs[Data.Value.IdToObjectType["Adept"]];

        // walked in steps of about `step` tiles round a circle; the loops closed
        private static List<List<(float X, float Y)>> Circle(Player.GlyphLine line, float r, float turns, float step)
        {
            var loops = new List<List<(float X, float Y)>>();
            for (var a = 0f; a <= turns * MathF.PI * 2; a += step / r)
                if (line.Walk(r * MathF.Cos(a), r * MathF.Sin(a)) is { } loop)
                    loops.Add(loop);
            return loops;
        }

        [Fact]
        public void TheAdeptFightsWithAQuill()
        {
            Assert.Equal(new[] { 2, Player.QuillSlotType, 6, 9 }, Adept.SlotTypes.Take(4));
            var start = Data.Value.Items[(ushort)Adept.Equipment[1]];
            Assert.Equal("Goose Quill", start.ObjectId);
            Assert.Equal(ActivateEffects.DrawGlyph, Assert.Single(start.ActivateEffects).Effect);
        }

        // the quills, T0 to T8, each stronger than the one below, on a cooldown longer than the line
        // lasts, and their line long enough to close a loop
        [Fact]
        public void EveryTieredQuillDrawsGlyphs()
        {
            var quills = Data.Value.Items.Values.Where(i => i.SlotType == Player.QuillSlotType && i.Tier >= 0)
                .OrderBy(i => i.Tier).ToList();
            Assert.Equal(Enumerable.Range(0, 9), quills.Select(q => q.Tier));
            ActivateEffect before = null;
            foreach (var q in quills)
            {
                var eff = Assert.Single(q.ActivateEffects);
                Assert.Equal(ActivateEffects.DrawGlyph, eff.Effect);
                Assert.True(q.Cooldown * 1000 > eff.DurationMS, q.ObjectId);
                Assert.True(eff.MaximumDistance >= 2 * Player.GlyphMinLine, q.ObjectId);
                if (before != null)
                    Assert.True(eff.ImpactDamage > before.ImpactDamage && eff.MaximumDistance > before.MaximumDistance, q.ObjectId);
                before = eff;
            }
            Assert.Equal(9, Player.QuillColors.Length);
        }

        // round an enemy once: one glyph, with the enemy in it and one outside not, at any pace
        // from a new Adept's to a Speedy maxed one's
        [Theory]
        [InlineData(0.5f)]
        [InlineData(1f)]
        [InlineData(1.5f)]
        public void ACircleClosesOneGlyph(float step)
        {
            var loops = Circle(new Player.GlyphLine(2.2f, 0, 16), 2.2f, 1.02f, step);
            var loop = Assert.Single(loops);
            Assert.InRange(Player.GlyphArea(loop), 0.7f * MathF.PI * 2.2f * 2.2f, 1.05f * MathF.PI * 2.2f * 2.2f);
            Assert.True(Player.GlyphHolds(loop, 0, 0));
            Assert.False(Player.GlyphHolds(loop, 3.2f, 0));
        }

        // round and round: a glyph each time, the line used up by the last one
        [Fact]
        public void EachLapIsAGlyphOfItsOwn()
        {
            var loops = Circle(new Player.GlyphLine(2, 0, 16), 2, 3.3f, 1f);
            Assert.Equal(3, loops.Count);
        }

        // a figure of eight closes two: the second crossing a loop of what's walked since
        [Fact]
        public void AFigureOfEightClosesTwo()
        {
            var line = new Player.GlyphLine(0, 0, 24);
            var closed = 0;
            for (var t = 0f; t <= MathF.PI * 2 + 0.1f; t += 0.15f)
                if (line.Walk(3.5f * MathF.Sin(t), 2.5f * MathF.Sin(2 * t)) != null)
                    closed++;
            Assert.Equal(2, closed);
        }

        // out and back along one line, or wiggling on the spot, closes nothing
        [Fact]
        public void PacingClosesNothing()
        {
            var line = new Player.GlyphLine(0, 0, 24);
            for (var lap = 0; lap < 3; lap++)
            {
                for (var x = 0f; x <= 6; x += 0.8f)
                    Assert.Null(line.Walk(x, 0));
                for (var x = 6f; x >= 0; x -= 0.8f)
                    Assert.Null(line.Walk(x, 0.1f));
            }
            Assert.Empty(Circle(new Player.GlyphLine(0.4f, 0, 24), 0.4f, 6, 0.3f));
        }

        // the line is never longer than the quill's: a circle too big for it closes nothing
        [Fact]
        public void TheLineFadesFromItsFarEnd()
        {
            var line = new Player.GlyphLine(5, 0, 16);
            Assert.Empty(Circle(line, 5, 1.2f, 1));
            Assert.InRange(Player.GlyphLength(line.Points), 15.9f, 16.01f);
        }

        // out of time: the line tied off if there's anything in it
        [Fact]
        public void ALineIsTiedOff()
        {
            var line = new Player.GlyphLine(3, 0, 16);
            Assert.Empty(Circle(line, 3, 0.6f, 1));
            var knot = line.Knot();
            Assert.NotNull(knot);
            Assert.True(Player.GlyphHolds(knot, 0, 1.2f));
            var straight = new Player.GlyphLine(0, 0, 16);
            for (var x = 1f; x < 12; x++)
                straight.Walk(x, 0);
            Assert.Null(straight.Knot());
        }

        [Fact]
        public void EachGlyphHitsHarder()
        {
            Assert.Equal(new[] { 60, 100, 130, 160 }, Enumerable.Range(0, 4).Select(Player.GlyphPercent));
            // the Rust client reads both (particles/glyph.rs)
            Assert.Equal(1 + 2 * 2 + 8 * 8 + 256 * 24, Player.GlyphStat(2, 8, 24));
            Assert.Equal(8 + 16 * 3, Player.GlyphLookCode(8, 3));
        }

        // an Adept from before the quills gets the quill of their spell's tier; nobody else does
        [Theory]
        [InlineData("Fire Spray Spell", 0)]
        [InlineData("Elemental Detonation Spell", 6)]
        [InlineData("Spell of Galactic Creation", 8)]
        [InlineData("Thousand Suns Spell", 6)]
        public void ASpellIsMatchedByAQuill(string spell, int tier)
        {
            var data = Data.Value;
            var item = data.Items[data.IdToObjectType[spell]];
            Assert.Equal(tier, Player.QuillForSpell(data, Adept.SlotTypes, item).Tier);
            var wizard = (PlayerDesc)data.ObjectDescs[data.IdToObjectType["Wizard"]];
            Assert.Null(Player.QuillForSpell(data, wizard.SlotTypes, item));
            Assert.Null(Player.QuillForSpell(data, Adept.SlotTypes, null));
        }
    }
}
