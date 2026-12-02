using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Tests
{
    // Characters store items by type code, and the game data keeps one object per code: two objects
    // given the same code in different files (the Unforgotten Scepter and the Vaelith's first wings,
    // both written as 0x58BB on separate branches) load as one, silently.
    public class TypeCodeTests
    {
        [Fact]
        public void NoTwoObjectsShareATypeCode()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "resources", "xml");
            var seen = new Dictionary<(string Kind, int Type), (string Id, string File)>();
            var clashes = new List<string>();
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
                foreach (var e in doc.Descendants().Where(e => e.Name.LocalName is "Object" or "Ground"))
                {
                    var type = (string)e.Attribute("type");
                    var id = (string)e.Attribute("id");
                    // pets' behaviours and abilities are numbered on their own
                    var cls = (string)e.Element("Class");
                    if (type == null || id == null || cls is "PetBehavior" or "PetAbility")
                        continue;
                    var code = Convert.ToInt32(type, type.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 16 : 10);
                    var key = (e.Name.LocalName, code);
                    var name = Path.GetRelativePath(dir, file);
                    if (seen.TryGetValue(key, out var first))
                    {
                        if (first.Id != id)
                            clashes.Add($"{e.Name.LocalName} 0x{code:X4}: \"{first.Id}\" ({first.File}) and \"{id}\" ({name})");
                    }
                    else
                        seen[key] = (id, name);
                }
            }
            if (clashes.Count > 0)
                Assert.Fail("type codes used twice:\n" + string.Join("\n", clashes));
        }
    }
}
