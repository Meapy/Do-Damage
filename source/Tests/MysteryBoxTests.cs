using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Shared.resources;
using WorldServer.core.objects;
using Xunit;

namespace Tests
{
    // The mystery boxes (Player.MysteryBoxes.cs): what they give is there to give.
    public class MysteryBoxTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        // any of the four pieces of the Valentine's Day Archer Set, as its description lists them
        [Fact]
        public void TheValentinesBoxGivesTheWholeSetEvenly()
        {
            var data = Res.Value.GameData;
            const string name = "Valentine's Mystery Item";
            var box = data.Items[data.IdToObjectType[name]];
            Assert.True(box.Consumable);
            Assert.Equal(ActivateEffects.MysteryDyes, Assert.Single(box.ActivateEffects).Effect);

            var pool = Player.MysteryPools(data)[name];
            // a bow, a quiver, leather armor and a ring: an Archer's four slots
            Assert.Equal(new[] { 3, 15, 6, 9 }, pool.Select(p => p.Item.SlotType));
            Assert.Single(pool.Select(p => p.Weight).Distinct());
            var listed = Regex.Matches(box.Description, @"\*([^\\*\n]+)").Select(m => m.Groups[1].Value.Trim());
            Assert.Equal(listed, pool.Select(p => p.Item.ObjectId));
        }
    }
}
