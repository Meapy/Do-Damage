using System.Linq;
using System.Xml.Linq;
using Shared;

namespace Shared.resources
{
    public class SkinDesc
    {
        public readonly int Cost;
        public readonly ushort PlayerClassType;
        public readonly int Size;
        public readonly ushort Type;
        public readonly int UnlockLevel;

        public string ObjectId;
        // a Realm Pass season's skin (tools/make_pass_skins.py): only the pass gives it, never sold
        public readonly bool PassSkin;
        // a skin given to players for something they did (`<Exclusive/>`): never sold
        public readonly bool Exclusive;
        // the accounts it's given to (`<GivenTo>451</GivenTo>`, one tag an account), as the account
        // server starts (Database.GiveExclusiveSkins)
        public readonly int[] GivenTo;

        public SkinDesc(ushort type, XElement e)
        {
            Type = type;
            ObjectId = e.GetAttribute<string>("id");
            PlayerClassType = e.GetValue<ushort>("PlayerClassType");
            UnlockLevel = e.GetValue<int>("UnlockLevel");
            Cost = e.GetValue("Cost", 200);
            Size = e.GetValue("Size", 100);
            PassSkin = e.Element("PassSkin") != null;
            Exclusive = e.Element("Exclusive") != null;
            GivenTo = e.Elements("GivenTo").Select(g => int.TryParse(g.Value.Trim(), out var id) ? id : 0).Where(id => id > 0).ToArray();
        }
    }
}
