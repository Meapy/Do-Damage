using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.character;
using Shared.database.vault;
using Shared.resources;
using WorldServer.core.miscfile;
using WorldServer.core.objects;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.objects.vendors;
using WorldServer.core.structures;
using WorldServer.networking;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    public sealed class VaultWorld : World
    {
        public int AccountId { get; private set; }
        public Client Client { get; private set; }
        // The account's vault chests in the world, by chest number (DbVaultSingle's index), for the
        // vault window (VaultContentsHandler).
        public readonly List<Container> VaultChests = new List<Container>();
        // Its gift chests, in the order they were filled. An emptied one takes the next gifts
        // waiting for room (Refill), else leaves the world.
        public readonly List<Container> GiftChests = new List<Container>();

        // The account's gifts in no gift chest here, in the order given: those past the gift
        // chests' room, and any given since the vault opened. Reads them from Redis.
        public List<ushort> WaitingGifts()
        {
            Client.Account.Reload("gifts");
            var waiting = Client.Account.Gifts.ToList();
            foreach (var g in GiftChests)
                if (g.World == this)
                    foreach (var i in g.Inventory)
                        if (i != null)
                            waiting.Remove(i.ObjectType);
            return waiting;
        }

        // Fills an emptied gift chest with the next eight gifts waiting, if any.
        public bool Refill(Container chest)
        {
            if (Client?.Account == null || chest.Dead)
                return false;
            var next = WaitingGifts().Take(8).ToList();
            if (next.Count == 0)
                return false;
            next.AddRange(Enumerable.Repeat(ushort.MaxValue, 8 - next.Count));
            chest.Inventory.SetItems(chest.Inventory.ConvertTypeToItemArray(next));
            for (var s = 0; s < 8; s++)
                chest.ForceUpdate(s);
            return true;
        }

        // The Hard Mode character visiting has a reward chest of its own at the end of the court's
        // path (the map's `Hard Reward` tile): open with what it earned itself (DbChar.HardGifts),
        // eight at a time as a gift chest, else a closed one. Null while it's closed.
        public Container RewardChest { get; private set; }
        private Entity _rewardClosed;
        private IntPoint? _rewardAt;

        // Its rewards not in the chest here, in the order given. Reads them from Redis.
        public List<ushort> WaitingRewards(Player player)
        {
            if (!player.IsHardMode || player.Client?.Character == null)
                return new List<ushort>();
            player.Client.Character.Reload(HardGifts.Field);
            var waiting = player.Client.Character.HardGifts.ToList();
            if (RewardChest != null)
                foreach (var i in RewardChest.Inventory)
                    if (i != null)
                        waiting.Remove(i.ObjectType);
            return waiting;
        }

        // Puts them in its free slots, opening it if it's closed: as the character comes in, when a
        // reward is given here, and once it's emptied (with none left, it goes and leaves a closed
        // one: LeaveWorld).
        public void ShowRewards(Player player)
        {
            if (_rewardAt is not { } at || !player.IsHardMode || player.AccountId != AccountId)
                return;
            var waiting = WaitingRewards(player);
            var chest = RewardChest?.Dead == false ? RewardChest : null;
            if (waiting.Count == 0)
            {
                if (chest == null)
                    CloseRewards();
                return;
            }
            if (chest == null)
                chest = new HardGiftChest(GameServer)
                {
                    BagOwners = new int[] { AccountId },
                    BagChar = HardModeRules.BagCharFor(player)
                };
            var types = chest.Inventory.GetItemTypes();
            for (var s = 0; s < 8 && waiting.Count > 0; s++)
                if (chest.Inventory[s] == null)
                {
                    types[s] = waiting[0];
                    waiting.RemoveAt(0);
                }
            chest.Inventory.SetItems(chest.Inventory.ConvertTypeToItemArray(types));
            if (chest == RewardChest)
            {
                for (var s = 0; s < 8; s++)
                    chest.ForceUpdate(s);
                return;
            }
            if (_rewardClosed != null)
                LeaveWorld(_rewardClosed);
            _rewardClosed = null;
            chest.Move(at.X + 0.5f, at.Y + 0.5f);
            EnterWorld(chest);
            RewardChest = chest;
        }

        private void CloseRewards()
        {
            RewardChest = null;
            if (_rewardClosed != null || _rewardAt is not { } at)
                return;
            _rewardClosed = new StaticObject(GameServer, HardGiftChest.ClosedType, null, true, false, false);
            _rewardClosed.Move(at.X + 0.5f, at.Y + 0.5f);
            EnterWorld(_rewardClosed);
        }

        public VaultWorld(GameServer gameServer, int id, WorldResource resource, World parent) : base(gameServer, id, resource, parent)
        {
        }

        public void AddChest(Entity original)
        {
            VaultChests.Add(PlaceChest(new DbVaultSingle(Client.Account, Client.Account.VaultCount - 1), false, original.X, original.Y));
            ClosedChests.Remove(original as ClosedVaultChest);
            LeaveWorld(original);
        }

        // Stands a vault chest at (x, y): an ordinary one, or one of the Hard Mode section's.
        private Container PlaceChest(DbVaultSingle vaultChest, bool hard, float x, float y)
        {
            var con = new Container(Client.GameServer, hard ? HardVault.ChestType : (ushort)0x0504, null, false, vaultChest)
            {
                BagOwners = new int[] { AccountId }
            };
            con.Inventory.SetItems(con.Inventory.ConvertTypeToItemArray(vaultChest.Items));
            con.Inventory.SetDataItems(vaultChest.ItemDatas);
            con.Inventory.InventoryChanged += (sender, e) => SaveChest(((Inventory)sender).Parent);
            con.Move(x, y);
            EnterWorld(con);
            return con;
        }

        // the Hard Mode court's places with no chest on them, and where the spawn is
        private List<IntPoint> _hardFree = new List<IntPoint>();
        private IntPoint _spawn;

        private float FromSpawn(Entity e) => (e.X - _spawn.X) * (e.X - _spawn.X) + (e.Y - _spawn.Y) * (e.Y - _spawn.Y);

        // Moves an empty chest (by number) to the Hard Mode section or back among the others: it
        // leaves its place for one there. Returns why not, or null.
        public string MoveChest(Player player, int chest, bool toHard)
        {
            if (player.AccountId != AccountId || chest < 0 || chest >= VaultChests.Count)
                return "That isn't one of your vault chests.";
            var con = VaultChests[chest];
            var acc = Client.Account;
            if (HardModeRules.IsHardChest(con) == toHard)
                return null;
            if (con.Inventory.Any(i => i != null))
                return "Empty the chest first: only an empty one can move.";
            if (!toHard && acc.HardVaults.Length <= 1)
                return "Your Hard Mode section keeps its last chest.";

            float x, y;
            if (toHard)
            {
                if (_hardFree.Count == 0)
                    return "There's no more room in the Hard Mode court.";
                (x, y) = (_hardFree[0].X + 0.5f, _hardFree[0].Y + 0.5f);
                _hardFree.RemoveAt(0);
                // its old place has a chest to buy
                if (CreateNewEntity(0x0505, con.X, con.Y) is ClosedVaultChest closed)
                    ClosedChests.Add(closed);
                PriceClosedChests();
            }
            else
            {
                var spot = ClosedChests.OrderBy(FromSpawn).FirstOrDefault();
                if (spot == null)
                    return "There's no more room in the chest garden.";
                (x, y) = (spot.X, spot.Y);
                ClosedChests.Remove(spot);
                LeaveWorld(spot);
                _hardFree.Insert(0, new IntPoint((int)con.X, (int)con.Y));
            }

            acc.HardVaults = (toHard ? acc.HardVaults.Append(chest) : acc.HardVaults.Where(c => c != chest)).OrderBy(c => c).ToArray();
            acc.FlushAsync();
            LeaveWorld(con);
            VaultChests[chest] = PlaceChest((DbVaultSingle)con.DbLink, toHard, x, y);
            return null;
        }

        // A Hard Mode character's first visit: the Hard Mode section's first chest, free.
        public void OnPlayerEntered(Player player)
        {
            ShowRewards(player);
            var acc = Client.Account;
            if (!player.IsHardMode || player.AccountId != AccountId || acc.HardVaults.Length > 0
                || _hardFree.Count == 0 || VaultChests.Count != acc.VaultCount)
                return;
            var chest = acc.VaultCount;
            acc.VaultCount = chest + 1;
            acc.HardVaults = new[] { chest };
            acc.FlushAsync();
            VaultChests.Add(PlaceChest(new DbVaultSingle(acc, chest), true, _hardFree[0].X + 0.5f, _hardFree[0].Y + 0.5f));
            _hardFree.RemoveAt(0);
            player.SendInfo("Your vault has a Hard Mode court now, through the gate to the east, with a chest in it for your Hard Mode characters.");
        }

        private readonly List<ClosedVaultChest> ClosedChests = new List<ClosedVaultChest>();

        // the closed chests' fame price for the vault's owner, which doubles as they buy
        public void PriceClosedChests()
        {
            Client.Account.Reload(Shared.database.UnlockPrices.VaultFameField);
            foreach (var chest in ClosedChests)
                chest.PriceFor(Client.Account);
        }

        public override bool AllowedAccess(Client client) => (AccountId == client.Account.AccountId) || client.Account.Admin;

        // the Collection (Player.Collection.cs): a few steps west of the spawn, on the first free
        // square there
        private void PlaceCollection(IntPoint spawn)
        {
            foreach (var (dx, dy) in new[] { (-4, -2), (-5, -2), (-4, -3), (-3, -2), (-5, -1), (4, -2), (5, -2) })
            {
                int x = spawn.X + dx, y = spawn.Y + dy;
                if (Map.Contains(x, y) && Map[x, y].ObjType == 0 && IsPassable(x + 0.5, y + 0.5, true))
                {
                    CreateNewEntity("The Collection", x + 0.5f, y + 0.5f);
                    return;
                }
            }
        }

        public override void LeaveWorld(Entity entity)
        {
            base.LeaveWorld(entity);

            if (entity is Player)
                FlagForClose();
            if (entity == RewardChest)
                CloseRewards();

            if (entity.ObjectType != 0x0744 && entity.ObjectType != 0xa011)
                return;

            var objType = entity.ObjectType == 0x0744 ? 0x0743 : 0xa012;
            var x = new StaticObject(Client.GameServer, (ushort)objType, null, true, false, false) { Size = 65 };
            x.Move(entity.X, entity.Y);

            EnterWorld(x);
        }


        public void SetOwner(int accountId) => AccountId = accountId;

        public void SetClient(Client client)
        {
            Client = client;
            AccountId = Client.Account.AccountId;

            var vaultChestPosition = new List<IntPoint>();
            var giftChestPosition = new List<IntPoint>();
            var specialChestPosition = new List<IntPoint>();
            var hardChestPosition = new List<IntPoint>();

            var spawn = new IntPoint(0, 0);
            var w = Map.Width;
            var h = Map.Height;

            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var tile = Map[x, y];

                    var pos = new IntPoint(x, y);
                    switch (tile.Region)
                    {
                        case TileRegion.Spawn:
                            spawn = pos;
                            break;

                        case TileRegion.Vault:
                            vaultChestPosition.Add(pos);
                            break;

                        case TileRegion.Hard_Vault:
                            hardChestPosition.Add(pos);
                            break;

                        case TileRegion.Hard_Reward:
                            _rewardAt = pos;
                            break;

                        case TileRegion.Gifting_Chest:
                            giftChestPosition.Add(pos);
                            break;

                        case TileRegion.Special_Chest:
                            specialChestPosition.Add(pos);
                            break;
                    }
                }

            vaultChestPosition.Sort((x, y) => Comparer<int>.Default.Compare((x.X - spawn.X) * (x.X - spawn.X) + (x.Y - spawn.Y) * (x.Y - spawn.Y), (y.X - spawn.X) * (y.X - spawn.X) + (y.Y - spawn.Y) * (y.Y - spawn.Y)));
            hardChestPosition = hardChestPosition.OrderBy(p => (p.X - spawn.X) * (p.X - spawn.X) + (p.Y - spawn.Y) * (p.Y - spawn.Y)).ToList();
            giftChestPosition.Sort((x, y) => Comparer<int>.Default.Compare((x.X - spawn.X) * (x.X - spawn.X) + (x.Y - spawn.Y) * (x.Y - spawn.Y), (y.X - spawn.X) * (y.X - spawn.X) + (y.Y - spawn.Y) * (y.Y - spawn.Y)));
            specialChestPosition.Sort((x, y) => Comparer<int>.Default.Compare((x.X - spawn.X) * (x.X - spawn.X) + (x.Y - spawn.Y) * (x.Y - spawn.Y), (y.X - spawn.X) * (y.X - spawn.X) + (y.Y - spawn.Y) * (y.Y - spawn.Y)));

            // the Hard Mode chests stand in their court (past its places, in the garden), the others
            // in the garden
            var vaultChests = HardVault.Arrange(Client.Account);
            var hardChests = Client.Account.HardVaults;
            for (var i = 0; i < vaultChests.Count; i++)
            {
                var hard = hardChests.Contains(i);
                var places = hard && hardChestPosition.Count > 0 ? hardChestPosition : vaultChestPosition;
                if (places.Count == 0)
                    break;
                VaultChests.Add(PlaceChest(vaultChests[i], hard, places[0].X + 0.5f, places[0].Y + 0.5f));
                places.RemoveAt(0);
            }
            _hardFree = hardChestPosition;
            _spawn = spawn;

            foreach (var i in vaultChestPosition)
                if (CreateNewEntity(0x0505, i.X + 0.5f, i.Y + 0.5f) is ClosedVaultChest closed)
                    ClosedChests.Add(closed);
            PriceClosedChests();

            PlaceCollection(spawn);

            var gifts = Client.Account.Gifts.ToList();
            while (gifts.Count > 0 && giftChestPosition.Count > 0)
            {
                var c = Math.Min(8, gifts.Count);
                var items = gifts.GetRange(0, c);

                gifts.RemoveRange(0, c);

                if (c < 8)
                    items.AddRange(Enumerable.Repeat(ushort.MaxValue, 8 - c));

                var con = new GiftChest(Client.GameServer, 0x0744)
                {
                    BagOwners = new int[] { Client.Account.AccountId },
                    Size = 100
                };
                con.Inventory.SetItems(con.Inventory.ConvertTypeToItemArray(items));
                con.Move(giftChestPosition[0].X + 0.5f, giftChestPosition[0].Y + 0.5f);

                EnterWorld(con);
                GiftChests.Add(con);

                giftChestPosition.RemoveAt(0);
            }

            foreach (var i in giftChestPosition)
            {
                var x = new StaticObject(Client.GameServer, 0x0743, null, true, false, false) { Size = 100 };
                x.Move(i.X + 0.5f, i.Y + 0.5f);

                EnterWorld(x);
            }

            GenerateSpecialChests(specialChestPosition);
        }

        private void GenerateSpecialChests(List<IntPoint> specialChestPosition)
        {
            for (var i = 0; i < specialChestPosition.Count; i++)
            {
                var specialVault = new DbSpecialVault(Client.Account, i);
                if (!specialVault.GetItems())
                    continue;

                var con = new SpecialChest(Client.GameServer, 0xa011, null, false, specialVault)
                {
                    BagOwners = new int[] { AccountId },
                    Size = 65
                };
                con.Inventory.SetItems(con.Inventory.ConvertTypeToItemArray(specialVault.Items));
                con.Inventory.SetDataItems(specialVault.ItemDatas);
                con.Inventory.InventoryChanged += (sender, e) => SaveChest(((Inventory)sender).Parent);
                con.Move(specialChestPosition[0].X + 0.5f, specialChestPosition[0].Y + 0.5f);

                EnterWorld(con);
                //Console.WriteLine($"Chest With Items, Pos: X: {specialChestPosition[0].X}, Y: {specialChestPosition[0].Y}");
                specialChestPosition.RemoveAt(0);
            }

            foreach (var i in specialChestPosition)
            {
                var x = new StaticObject(Client.GameServer, 0xa012, null, true, false, false) { Size = 65 };
                x.Move(i.X + 0.5f, i.Y + 0.5f);

                EnterWorld(x);
                //Console.WriteLine($"Empty Chest, Pos: X: {i.X}, Y: {i.Y}");
            }
        }

        private void SaveChest(IContainer chest)
        {
            var dbLink = chest?.DbLink;

            if (dbLink == null)
                return;

            dbLink.Items = chest.Inventory.GetItemTypes();
            dbLink.ItemDatas = chest.Inventory.Data.GetDatas();
            dbLink.FlushAsync();
        }
    }
}
