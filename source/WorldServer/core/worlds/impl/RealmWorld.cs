using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.networking;

namespace WorldServer.core.worlds.impl
{
    public class RealmWorld : World
    {
        public bool Closed { get; private set; }
        public RealmManager RealmManager { get; private set; }

        /// <summary>The Lantern Company here, in the Nexus's own Realm 2; null in any other.</summary>
        public adventurers.RealmCompany Company { get; private set; }

        /// <summary>A realm the Nexus keeps open (RealmPortalMonitor) and sends Realm Portals to, with no portal of its own there: not Realm 2.</summary>
        public virtual bool ListedInNexus => true;

        /// <summary>
        /// A portal in the Nexus leads here (the Nexus's own Realm 2), so it stays up while nobody is
        /// in it, until it closes (Realm 2's resource doesn't persist, the realms' does).
        /// </summary>
        public bool HasNexusPortal
        {
            get => _hasNexusPortal;
            set
            {
                _hasNexusPortal = value;
                if (value)
                    Persist = true;
            }
        }
        private bool _hasNexusPortal;

        public RealmWorld(GameServer gameServer, int id, WorldResource resource) : base(gameServer, id, resource)
        {
            RealmManager = new RealmManager(this);
            IsRealm = true;
        }

        public void SetMaxPlayers(int capacity) => MaxPlayers = capacity;

        /// <summary>Set before Init: the snapshot it opens again from (RealmSnapshots), null for a new realm.</summary>
        public RealmSnapshot Restoring;

        public override void Init()
        {
            base.Init();
            RealmManager.Init();
            if (ListedInNexus)
                SetPieces.ApplySetPieces(this);
            // a snapshot that doesn't fit only leaves the realm as far as it got
            if (Restoring != null)
                try
                {
                    RealmManager.SetPiecesPlaced(PendingEntities);
                    RealmManager.Restore(Restoring);
                }
                catch (System.Exception e)
                {
                    WorldServer.utils.StaticLogger.Instance.Error($"{DisplayName}: couldn't open it again from its snapshot: {e}");
                }
            Restoring = null;
        }

        public override bool AllowedAccess(Client client) => !Closed || client.Account.Admin;
        protected override string NoEntry => $"{GetDisplayName()} is closing: nobody new can go in.";

        protected override void UpdateLogic(ref TickTime time)
        {
            if (HasNexusPortal)
            {
                if (IsPlayersMax())
                    GameServer.WorldManager.Nexus.PortalMonitor.ClosePortal(Id);
                else if (!GameServer.WorldManager.Nexus.PortalMonitor.PortalIsOpen(Id))
                    GameServer.WorldManager.Nexus.PortalMonitor.OpenPortal(Id);
            }

            RealmManager.Update(ref time);
            if (HasNexusPortal && RealmManager.Layout != null)
                (Company ??= new adventurers.RealmCompany(this)).Update(ref time);
            base.UpdateLogic(ref time);

            // players who typed /godlands outside the realm land in the godlands once they're in
            foreach (var player in Players.Values)
                commands.player.GodlandsCommand.Arrived(player, time);
        }

        protected override bool WakesBySight => true;

        public override void AddToWorld(Entity entity)
        {
            base.AddToWorld(entity);
            if (entity is Enemy enemy)
                RealmManager.OnEnemyAdded(enemy);
        }

        public void EnemyKilled(Enemy enemy, Player killer)
        {
            if (!enemy.Spawned)
                RealmManager.OnEnemyKilled(enemy, killer);
        }

        /// <param name="byCompany">the Lantern Company's doing, with nobody there: news of its own, and not in
        /// the week's count of realms players closed</param>
        public bool CloseRealm(bool byCompany = false)
        {
            if (Closed)
                return false;
            Closed = true;
            // to everyone on this server (during a hand-over each server tells its own players)
            GameServer.ChatManager.Realm(byCompany
                ? $"The Lantern Company closed {GetDisplayName()} while nobody was there. A new one opens in the Nexus."
                : $"Realm {GetDisplayName()} closed.");
            if (!byCompany)
                WeeklyStats.Count(Shared.database.leaderboard.DbWeeklyStats.RealmsClosed);
            Company?.Disband();
            RealmManager.SnapshotClosed();
            RealmManager.DisableSpawning = true;
            RealmManager.CurrentState = RealmState.Emptying;
            if (HasNexusPortal)
                GameServer.WorldManager.Nexus.PortalMonitor.RemovePortal(Id);
            if (ListedInNexus)
                GameServer.WorldManager.Nexus.PortalMonitor.RealmGone(this);
            FlagForClose();
            return true;
        }
    }
}
