using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // Everything in the account's vault chests and gift chests, for the vault window
    // (VaultContentsHandler.cs): each chest's object id and where it stands (-1 and -1, -1 unless
    // the player is in their vault) and whether it's a gift chest (the vault chests come first),
    // then each item's chest, slot, type and imprints (Offensive, Defensive, Misc). An older client
    // never asks.
    public class VaultContents : OutgoingMessage
    {
        public (int Id, float X, float Y, bool Gift)[] Chests { get; set; }
        public (ushort Chest, byte Slot, ushort Item, int[] Imprints)[] Items { get; set; }

        // Then, for a newer client, whether each of the chests above is in the Hard Mode section
        // (HardVault), and the items a Hard Mode character sealed: chest, slot and who (the
        // character's class, level, base fame and whether it lives: ItemData.SealedBy). Last, for a
        // newer client still, whether each of those is the sealing character's own to take back: the
        // one playing (HardModeRules.Own).
        public bool[] Hard { get; set; }
        public (ushort Chest, byte Slot, int[] By, bool Own)[] Seals { get; set; }

        // Last, for a newer client still, the Shiny items' data (ItemData, whole): chest, slot, JSON.
        public (ushort Chest, byte Slot, string Data)[] Shiny { get; set; }

        public override MessageId MessageId => MessageId.VAULT_CONTENTS;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write((short)Chests.Length);
            foreach (var (id, x, y, gift) in Chests)
            {
                wtr.Write(id);
                wtr.Write(x);
                wtr.Write(y);
                wtr.Write(gift);
            }
            wtr.Write((short)Items.Length);
            foreach (var (chest, slot, item, imprints) in Items)
            {
                wtr.Write(chest);
                wtr.Write(slot);
                wtr.Write(item);
                for (var i = 0; i < 3; i++)
                    wtr.Write((byte)(imprints != null && i < imprints.Length ? imprints[i] : 0));
            }
            wtr.Write((short)Hard.Length);
            foreach (var hard in Hard)
                wtr.Write(hard);
            wtr.Write((short)Seals.Length);
            foreach (var (chest, slot, by, _) in Seals)
            {
                int Of(int i) => by != null && i < by.Length ? by[i] : 0;
                wtr.Write(chest);
                wtr.Write(slot);
                wtr.Write((ushort)Of(0));
                wtr.Write(Of(1));
                wtr.Write(Of(2));
                wtr.Write(by == null || Of(3) != 0);
            }
            wtr.Write((short)Seals.Length);
            foreach (var seal in Seals)
                wtr.Write(seal.Own);
            wtr.Write((short)Shiny.Length);
            foreach (var (chest, slot, data) in Shiny)
            {
                wtr.Write(chest);
                wtr.Write(slot);
                wtr.WriteUTF16(data);
            }
        }
    }
}
