using System.Linq;
using System.Xml.Linq;

namespace Shared.resources
{
    // <RandomLayout> on a world: build a new layout from the rooms of its map for every instance
    public sealed class RandomLayoutDesc
    {
        // the widest passage in the map that still counts as a corridor rather than part of a room
        public readonly int Passage;
        // width of the corridors that join the rooms
        public readonly int Corridor;
        // empty tiles between two joined rooms
        public readonly int MinGap;
        public readonly int MaxGap;
        // share of the rooms on the way to the goal rooms; the rest become side rooms
        public readonly double MainPath;
        // a room holding one of these objects ends a branch (the boss room, a key room)
        public readonly string[] Goals;
        // how many rooms lie between the start and a goal (<Goal path="5">), where the map has them;
        // without it a goal's branch gets its share of MainPath
        public readonly System.Collections.Generic.Dictionary<string, int> GoalPaths;
        // share of the map's other rooms (not the spawn or goal rooms) used by a small, medium and
        // large layout; each instance picks a size, small 30%, medium 60% and large 10% of the time
        public readonly double Small;
        public readonly double Medium;
        public readonly double Large;
        // objects that block the way only for a while (a wall a drill breaks, breakable blocks): the
        // rooms on either side of them are cut as one room, with the objects inside it
        public readonly string[] Keep;
        // a room holding one of these objects is only joined to the rest through the side nearest it
        // (the drill room's way in, so nobody walks round the wall into the boss's chamber)
        public readonly string[] Entrance;
        // empty tiles kept round the layout (<RandomLayout margin="56">): room for what's built in
        // the dark round it later (the Elder Tomb's Hall of Judgement, core/resurrection/TombCourt.cs)
        public readonly int Margin;
        // the share of corridors that bend (<RandomLayout winding="0.8">): the room they lead to is
        // set off to one side, and the corridor turns once or twice on its way there, now and then
        // through a small landing at a turn. 0, every corridor straight, door to door
        public readonly double Winding;
        // each room may be laid mirrored, left to right and top to bottom (<RandomLayout mirror="1">)
        public readonly bool Mirror;
        // a dungeon laid out from its own rooms rather than cut from its map (<RandomLayout
        // generator="Manor">, terrain/RoomLayouts.cs), its Elder version with elder="1"; the map is
        // then only used when that fails
        public readonly string Generator;
        public readonly bool Elder;

        public RandomLayoutDesc(XElement e)
        {
            Generator = e.GetAttribute("generator", "");
            if (Generator.Length == 0)
                Generator = null;
            Elder = e.GetAttribute("elder", 0) != 0;
            Keep = Split(e.GetAttribute("keep", ""));
            Entrance = Split(e.GetAttribute("entrance", ""));
            Margin = e.GetAttribute("margin", 4);
            Winding = System.Math.Clamp(e.GetAttribute("winding", 0.0), 0.0, 1.0);
            Mirror = e.GetAttribute("mirror", 0) != 0;
            Small = e.GetAttribute("small", 0.4);
            Medium = e.GetAttribute("medium", 0.65);
            Large = e.GetAttribute("large", 1.0);
            Passage = e.GetAttribute("passage", 2);
            Corridor = e.GetAttribute("corridor", 2);
            MinGap = e.GetAttribute("minGap", 3);
            MaxGap = e.GetAttribute("maxGap", 9);
            MainPath = e.GetAttribute("mainPath", 0.6);
            Goals = e.Elements("Goal").Select(g => g.Value.Trim()).ToArray();
            GoalPaths = e.Elements("Goal").Where(g => g.Attribute("path") != null)
                .ToDictionary(g => g.Value.Trim(), g => (int)g.Attribute("path"), System.StringComparer.OrdinalIgnoreCase);
        }

        private static string[] Split(string list) =>
            list.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
    }
}
