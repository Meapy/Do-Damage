using System;
using System.Collections.Generic;
using WorldServer.core.net.stats;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    // The Shield of the Broken Wall's wall (Player.DuatPowers.cs): its squares, and what they hold
    // back between them. Monsters' shots stop on its squares in every client (the type is
    // <Static/> and <EnemyOccupySquare/>, as players' shots are too), and each client that sees one
    // stop says so (OtherHit); the shot is counted once however many saw it.
    internal sealed class WardenWall
    {
        public readonly List<WallStone> Stones = new List<WallStone>();
        public int Left;
        public bool Down;
        // the shots stopped so far: (who fired it, its bullet id)
        public readonly HashSet<(int, int)> Stopped = new HashSet<(int, int)>();

        public WardenWall(int holds) => Left = holds;
    }

    // One square of the wall: it goes by itself when its time is up (a dying StaticObject's health
    // is its time left), or when the wall falls.
    internal sealed class WallStone : StaticObject
    {
        public const string ObjectId = "Warden's Wall";
        public readonly WardenWall Wall;
        public readonly Player Owner;

        public WallStone(Player owner, ushort objType, WardenWall wall, int ms) : base(owner.GameServer, objType, ms, true, true, false)
        {
            Owner = owner;
            Wall = wall;
        }
    }

    // One of the Scroll of the Ka's clones (Player.DuatPowers.cs): it keeps close beside its
    // player, a step to one side of where they last shot and a little behind, catching up quickly as
    // they move (much closer than a pet). It wears its player's look as a reflection does
    // (<Reflection/>, DuatReflection), and the Rust client draws it pale and see-through, as the ka
    // (<KaClone/>). Not static: it isn't anything on a square, so shots go through it.
    internal sealed class KaClone : StaticObject
    {
        public const string ObjectId = "Ka of the Mirror";
        // how far to the side, and behind, of its player; how quickly it catches up (ms)
        private const float Side = 0.95f, Behind = 0.35f, CatchUpMs = 80;

        public readonly Player Owner;
        private readonly int _side;

        public KaClone(Player owner, ushort objType, int side) : base(owner.GameServer, objType, null, false, false, false)
        {
            Owner = owner;
            _side = side;
            Size = owner.Size;
        }

        // where it stands to be by its player
        public (float X, float Y) Place()
        {
            var f = Owner.KaFacing;
            var (fx, fy) = (MathF.Cos(f), MathF.Sin(f));
            return (Owner.X - fy * Side * _side - fx * Behind, Owner.Y + fx * Side * _side - fy * Behind);
        }

        public override void Tick(ref TickTime time)
        {
            if (World == null)
                return;
            if (Owner.World != World)
            {
                World.LeaveWorld(this);
                return;
            }
            var (tx, ty) = Place();
            var k = 1 - MathF.Exp(-time.ElapsedMsDelta / CatchUpMs);
            Move(X + (tx - X) * k, Y + (ty - Y) * k);
            Z = Owner.Z;
            base.Tick(ref time);
        }

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            stats[StatDataType.Skin] = Owner.Skin != 0 ? Owner.Skin : Owner.ObjectType;
            stats[StatDataType.Texture1] = Owner.Texture1;
            stats[StatDataType.Texture2] = Owner.Texture2;
            base.ExportStats(stats, isOtherPlayer);
        }
    }
}
