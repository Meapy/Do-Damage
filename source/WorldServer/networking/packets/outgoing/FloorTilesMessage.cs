using System.Collections.Generic;
using Shared;

namespace WorldServer.networking.packets.outgoing
{
    // Squares of a world of stacked floors that changed (World.SetFloorTiles): each floor's square
    // and its new ground (0xFF: none now), as LAYERS sends them. The Rust client sets
    // them on its floors; the map's own (level 0) come in Update too.
    public class FloorTilesMessage : OutgoingMessage
    {
        public List<(byte Level, short X, short Y, ushort Tile)> Tiles { get; set; } = new List<(byte, short, short, ushort)>();

        public override MessageId MessageId => MessageId.FLOOR_TILES;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write((short)Tiles.Count);
            foreach (var (level, x, y, tile) in Tiles)
            {
                wtr.Write(level);
                wtr.Write(x);
                wtr.Write(y);
                wtr.Write(tile);
            }
        }
    }
}
