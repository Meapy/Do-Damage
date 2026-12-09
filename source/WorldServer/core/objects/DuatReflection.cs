using System.Collections.Generic;
using WorldServer.core.net.stats;

namespace WorldServer.core.objects
{
    // A player's reflection in the Duat (the Mirror of the Ka's trial, logic/behaviors/
    // DuatKeepers.cs): it goes where the trial puts it, the mirror image of its player. Nothing
    // targets it; what lands on it hurts its player (they share one health). It wears its player's
    // look: clients draw an object's skin (stat Skin) in place of its own texture, and the Rust
    // client draws a skin's effects and a Realm Pass aura on objects tagged <Reflection/> too; the
    // type's own sprite is only a fallback.
    internal class DuatReflection : StaticObject
    {
        public readonly Player Owner;

        public DuatReflection(Player owner, ushort objType) : base(owner.GameServer, objType, null, true, false, false)
        {
            Owner = owner;
            Size = owner.Size;
        }

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            stats[StatDataType.Skin] = Owner.Skin != 0 ? Owner.Skin : Owner.ObjectType;
            stats[StatDataType.Texture1] = Owner.Texture1;
            stats[StatDataType.Texture2] = Owner.Texture2;
            if (Owner.Aura != 0)
                stats[StatDataType.Aura] = Owner.Aura;
            base.ExportStats(stats, isOtherPlayer);
        }
    }
}
