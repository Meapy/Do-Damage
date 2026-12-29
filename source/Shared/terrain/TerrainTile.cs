using System;
using Shared.resources;

namespace Shared.terrain
{
    public struct TerrainTile : IEquatable<TerrainTile>
    {
        public byte Elevation;
        public string Name;
        public TileRegion Region;
        public TerrainType Terrain;
        public ushort TileId;
        public string TileObj;

        public bool Equals(TerrainTile other) => TileId == other.TileId && TileObj == other.TileObj && Name == other.Name && Terrain == other.Terrain && Region == other.Region;
    }
}
