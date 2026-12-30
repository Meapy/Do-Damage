using System;
using System.Collections.Generic;
using System.Linq;
using Shared;
using WorldServer.core.worlds.realm2;

namespace WorldServer.networking.packets.outgoing
{
    // Where what the player tracks is (RealmManager.Track.cs), when it changes.
    public class TrackState : OutgoingMessage
    {
        // Off: nothing tracked (or it's done: they're in the dungeon). Here: a monster stands at X, Y.
        // Somewhere: in a camp nobody has found, only its land known. Coming: its event comes to the land
        // at X, Y after Wait others. None: none in the realm now. Away: not in a realm. TheLand: a land's
        // heart. Open: the dungeon's portal is open at X, Y.
        public const byte Off = 0, Here = 1, Somewhere = 2, Coming = 3, None = 4, Away = 5, TheLand = 6, Open = 7;

        public byte Status { get; set; }
        public byte Kind { get; set; }          // TrackKind
        public ushort Id { get; set; }          // the dungeon's portal, the monster, or the land's place in the list
        public ushort Source { get; set; }      // the monster to go to; 0: none
        public int ObjectId { get; set; }
        public float X { get; set; } = -1;      // -1: nowhere in particular
        public float Y { get; set; } = -1;
        public int Land { get; set; } = -1;
        public double Chance { get; set; }
        public int Wait { get; set; }
        public int Waystone { get; set; }       // one worth teleporting to first; 0: none

        public override MessageId MessageId => MessageId.TRACK_STATE;

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write(Status);
            wtr.Write(Kind);
            wtr.Write(Id);
            wtr.Write(Source);
            wtr.Write(ObjectId);
            wtr.Write(X);
            wtr.Write(Y);
            wtr.Write((byte)(Land < 0 ? 255 : Land));
            wtr.Write(TrackList.Share(Chance));
            wtr.Write((byte)Math.Min(Wait, 255));
            wtr.Write(Waystone);
        }
    }

    // Everything there is to track, and how it stands in this realm now. The lands and the monsters are
    // always all there; what stands where only in a realm.
    public class TrackList : OutgoingMessage
    {
        public const byte NoEvent = 0, EventComing = 1, EventHere = 2, EventGone = 3;

        public struct LandNow { public float X, Y; public byte Event; public int Wait; }
        public struct SourceNow { public byte State; public int Count, Distance; }

        public bool InRealm { get; set; }
        public RealmFinder Finder { get; set; }
        public List<LandNow> Lands { get; } = new();        // as RealmFinder.Lands; empty outside a realm
        public List<SourceNow> Sources { get; } = new();    // as Finder.Sources; empty outside a realm

        public override MessageId MessageId => MessageId.TRACK_LIST;

        /// <summary>A chance in tenths of a percent.</summary>
        public static ushort Share(double chance) => (ushort)Math.Clamp(Math.Round(chance * 1000), 0, 1000);

        public override void Write(NetworkWriter wtr)
        {
            wtr.Write((byte)(InRealm ? 1 : 0));
            wtr.Write((byte)RealmFinder.Lands.Length);
            for (var i = 0; i < RealmFinder.Lands.Length; i++)
            {
                var now = i < Lands.Count ? Lands[i] : new LandNow { X = -1, Y = -1 };
                wtr.WriteUTF16(RealmFinder.Lands[i].Name);
                wtr.Write(RealmFinder.Lands[i].Event is string evt && Finder.EventTypes.TryGetValue(evt, out var type) ? type : (ushort)0);
                wtr.Write(now.X);
                wtr.Write(now.Y);
                wtr.Write(now.Event);
                wtr.Write((byte)Math.Min(now.Wait, 255));
            }
            wtr.Write((byte)Finder.Dungeons.Count);
            foreach (var (portal, (name, _)) in Finder.Dungeons)
            {
                wtr.Write(portal);
                wtr.WriteUTF16(name);
            }
            wtr.Write((ushort)Finder.Sources.Count);
            for (var i = 0; i < Finder.Sources.Count; i++)
            {
                var source = Finder.Sources[i];
                var now = i < Sources.Count ? Sources[i] : default;
                wtr.Write(source.Type);
                wtr.Write(source.Kind);
                wtr.Write(now.State);
                wtr.Write((ushort)Math.Min(now.Count, ushort.MaxValue));
                wtr.Write((ushort)Math.Min(now.Distance, ushort.MaxValue));
                wtr.Write((byte)source.Lands.Count);
                foreach (var land in source.Lands)
                    wtr.Write((byte)land);
                wtr.Write((byte)source.Portals.Count);
                foreach (var (portal, chance) in source.Portals.OrderByDescending(p => p.Value))
                {
                    wtr.Write(portal);
                    wtr.Write(Share(chance));
                }
            }
        }
    }

    // The land the player has walked into, by its place in TRACK_LIST.
    public class LandHere : OutgoingMessage
    {
        public byte Land { get; set; }

        public override MessageId MessageId => MessageId.LAND_HERE;

        public override void Write(NetworkWriter wtr) => wtr.Write(Land);
    }
}
