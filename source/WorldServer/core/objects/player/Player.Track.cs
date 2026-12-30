using System;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.core.worlds.realm2;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // What the player has tracked in the realm (the Track window, /track): kept for this world. The
    // client remembers it and asks again in the next, so it goes with them from realm to realm.
    public partial class Player
    {
        /// <summary>The client knows the tracking messages (TRACK).</summary>
        public bool WantsTrack { get; set; }
        public (TrackKind Kind, ushort Id) Track { get; private set; }
        /// <summary>The monster it leads to now, kept to while it lives (RealmManager.Track).</summary>
        public int TrackTarget { get; set; }
        public string TrackSent { get; set; }
        /// <summary>The land last named to the client (LAND_HERE).</summary>
        public int LandSent { get; set; } = -1;

        private long _trackListAt;
        private const int TrackListMs = 800;

        private RealmManager Realm2 => World is RealmWorld { RealmManager: { Layout: not null } manager } ? manager : null;

        public void SendTrackList()
        {
            var now = Environment.TickCount64;
            if (now - _trackListAt < TrackListMs)
                return;
            _trackListAt = now;
            Client.SendPacket(Realm2?.ListToTrack(this) ?? new TrackList { Finder = GameServer.RealmFinder });
        }

        /// <summary>Tracks this from now on; false when there's no such thing.</summary>
        public bool StartTrack(TrackKind kind, ushort id)
        {
            var finder = GameServer.RealmFinder;
            var known = kind switch
            {
                TrackKind.Dungeon => finder.Dungeons.ContainsKey(id),
                TrackKind.Monster => finder.ByType.ContainsKey(id),
                TrackKind.Land => id < RealmFinder.Lands.Length,
                _ => false,
            };
            // in the dungeon they were after: that's that
            if (!known || kind == TrackKind.Dungeon && InDungeonOf(id))
            {
                StopTrack();
                return false;
            }
            Track = (kind, id);
            TrackTarget = 0;
            TrackSent = null;
            if (Realm2 is RealmManager realm)
                realm.SendTrack(this);
            else if (WantsTrack)
                Client.SendPacket(new TrackState { Status = TrackState.Away, Kind = (byte)kind, Id = id });
            return true;
        }

        public void StopTrack()
        {
            Track = default;
            TrackTarget = 0;
            TrackSent = null;
            if (WantsTrack)
                Client.SendPacket(new TrackState());
        }

        private bool InDungeonOf(ushort portal)
        {
            var data = GameServer.Resources.GameData;
            bool Leads(ushort p) => data.Portals.TryGetValue(p, out var desc) && desc.DungeonName == World.IdName;
            return World is not RealmWorld && (Leads(portal) || Leads(ElderPortals.For(data, portal)));
        }
    }
}
