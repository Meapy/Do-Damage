namespace Shared.terrain.rooms
{
    // A room of a generated dungeon, drawn as rows of letters, each letter one of its Cells
    // ("ground|object", either may be empty; "|" is outside the room).
    public abstract class Prefab
    {
        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public string Name;
        public string[] Cells;
        public string[] Rows;

        public int Width => Rows[0].Length;
        public int Height => Rows.Length;
        public string Cell(int x, int y) => Cells[Alphabet.IndexOf(Rows[y][x])];

        // "12.5,15.5"
        public static (float x, float y) Point(string s)
        {
            var p = s.Split(',');
            return (float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    // a Manor room: its doors ("N8": the north side, the corridor's first lane 8 cells in), the
    // monster sets it may hold ("Name@x,y;..."), the spot the spawn or boss stands on, and how often
    // it turned up (picked in proportion)
    public sealed class RoomPrefab : Prefab
    {
        public int SpotX, SpotY, Seen;
        public string[] Doors;
        public string[] Enemies;
    }

    // a room of Davy Jones' Locker: Boss, Start or Room; its one door, Door cells along its Side;
    // where a key, a treasure or the spawn or boss goes ("x,y"), and what stands in it ("Name@x,y")
    public sealed class LockerPrefab : Prefab
    {
        public string Kind, Key, Treasure, Spot;
        public char Side;
        public int Door;
        public string[] Objects;
    }
}
