using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Shared;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.logic.doomed;
using Xunit;

namespace Tests
{
    // Confused, which turned a player's keys round, is out of the game: no shot, ground or item gives
    // it, and data that names it all the same gives nothing.
    public class ConfusedTests
    {
        private static readonly Lazy<Resources> Res = new Lazy<Resources>(() =>
            new Resources(Path.Combine(AppContext.BaseDirectory, "resources"), true, false));

        // its number, which older clients still know it by
        private const ConditionEffectIndex Confused = (ConditionEffectIndex)11;

        [Fact]
        public void NoXmlNamesIt()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "resources", "xml");
            var found = new List<string>();
            foreach (var file in Directory.GetFiles(dir, "*.xml", SearchOption.AllDirectories))
            {
                XDocument doc;
                try
                {
                    doc = XDocument.Load(file);
                }
                catch
                {
                    continue;
                }
                found.AddRange(doc.Descendants()
                    .Where(e => !e.HasElements && e.Value.Trim() == "Confused" || e.Attributes().Any(a => a.Value.Trim() == "Confused"))
                    .Select(e => $"{Path.GetFileName(file)}: {e.Ancestors("Object").FirstOrDefault()?.Attribute("id")?.Value}"));
            }
            Assert.True(found.Count == 0, "still Confused: " + string.Join(", ", found));
        }

        [Fact]
        public void NothingLoadedGivesIt()
        {
            var data = Res.Value.GameData;
            Assert.DoesNotContain(data.ObjectDescs.Values.Where(o => o.Projectiles != null),
                o => o.Projectiles.Values.Any(p => p.Effects.Any(e => e.Effect == Confused)));
            Assert.DoesNotContain(data.Items.Values, i => i.Projectiles.Any(p => p.Effects.Any(e => e.Effect == Confused))
                || i.ActivateEffects.Any(e => e.ConditionEffect == Confused));
            Assert.DoesNotContain(data.Tiles.Values, t => t.Effects != null && t.Effects.Any(e => e.Effect == Confused));
        }

        [Fact]
        public void DataThatNamesItGivesNothing()
        {
            Assert.False(Enum.IsDefined(Confused));
            Assert.DoesNotContain("Confused", Enum.GetNames<ConditionEffects>());
            var shot = new ProjectileDesc(XElement.Parse(
                "<Projectile><ObjectId>Confuse Shuriken</ObjectId><Damage>50</Damage><Speed>50</Speed><LifetimeMS>1000</LifetimeMS>" +
                "<ConditionEffect duration=\"3\">Confused</ConditionEffect><ConditionEffect duration=\"2\">Slowed</ConditionEffect></Projectile>"));
            Assert.Equal(new[] { ConditionEffectIndex.Nothing, ConditionEffectIndex.Slowed }, shot.Effects.Select(e => e.Effect));
            // the rest of the shot is as it was
            Assert.Equal(50, shot.MinDamage);
        }

        [Fact]
        public void TheShotsThatGaveItStay()
        {
            var data = Res.Value.GameData;
            var star = data.ObjectDescs[data.IdToObjectType["Septavius the Ghost God"]].Projectiles.Values;
            Assert.Contains(star, p => p.MaxDamage == 65 && p.Effects.Length == 0);
            Assert.Contains(ConditionEffectIndex.Paralyzed,
                data.ObjectDescs[data.IdToObjectType["LH Marble Colossus"]].Projectiles.Values.SelectMany(p => p.Effects).Select(e => e.Effect));
            Assert.DoesNotContain(Confused, Player.NegativeEffs);
        }
    }
}
