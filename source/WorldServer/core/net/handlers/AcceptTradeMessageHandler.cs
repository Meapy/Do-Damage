using System.Collections.Generic;
using System.Linq;
using System.Text;
using Shared;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.net.handlers
{
    public sealed class AcceptTradeMessageHandler : IMessageHandler
    {
        public override MessageId MessageId => MessageId.ACCEPTTRADE;

        public override void Handle(Client client, NetworkReader rdr, ref TickTime time)
        {
            var myOffer = new bool[rdr.ReadInt16()];
            for (int i = 0; i < myOffer.Length; i++)
                myOffer[i] = rdr.ReadBoolean();

            var yourOffer = new bool[rdr.ReadInt16()];
            for (int i = 0; i < yourOffer.Length; i++)
                yourOffer[i] = rdr.ReadBoolean();

            var player = client.Player;
            if (player == null || client?.Player?.World is TestWorld)
                return;

            if (player.TradeAccepted)
                return;

            var tradeTarget = player.TradeTarget;
            if (tradeTarget == null)
                return;

            // Hard Mode trades nothing (RequestTrade refuses it first)
            if (player.IsHardMode || tradeTarget.IsHardMode)
            {
                player.SendError(player.IsHardMode ? HardModeRules.NoTrade : HardModeRules.TheyNoTrade);
                player.CancelTrade();
                return;
            }

            player.TradeOffers = player.CleanTradeOffer(myOffer, out _);
            if (tradeTarget.TradeOffers.SequenceEqual(yourOffer))
            {
                player.TradeAccepted = true;
                tradeTarget.Client.SendPacket(new TradeAccepted()
                {
                    MyOffer = tradeTarget.TradeOffers,
                    YourOffer = player.TradeOffers
                });

                if (player.TradeAccepted && tradeTarget.TradeAccepted)
                {
                    DoTrade(player);
                }
            }
        }

        private void DoTrade(Player player)
        {
            var failedMsg = "Error while trading. Trade unsuccessful.";
            var msg = "Trade Successful!";
            var thisItems = new List<(Item, ItemData)>();
            var targetItems = new List<(Item, ItemData)>();

            var tradeTarget = player.TradeTarget;

            // make sure trade targets are valid
            if (tradeTarget == null || player.World == null || tradeTarget.World == null || player.World != tradeTarget.World)
            {
                TradeDone(player, tradeTarget, failedMsg);
                return;
            }

            if (!player.TradeAccepted || !tradeTarget.TradeAccepted)
                return;

            var pInvTrans = player.Inventory.CreateTransaction();
            var tInvTrans = tradeTarget.Inventory.CreateTransaction();

            var pInvDataTrans = player.Inventory.CreateDataTransaction();
            var tInvDataTrans = tradeTarget.Inventory.CreateDataTransaction();

            for (int i = 4; i < player.TradeOffers.Length; i++)
                if (player.TradeOffers[i])
                {
                    thisItems.Add((player.Inventory[i], player.Inventory.Data[i]));
                    pInvTrans[i] = null;
                    pInvDataTrans[i] = null;
                }

            for (int i = 4; i < tradeTarget.TradeOffers.Length; i++)
                if (tradeTarget.TradeOffers[i])
                {
                    targetItems.Add((tradeTarget.Inventory[i], tradeTarget.Inventory.Data[i]));
                    tInvTrans[i] = null;
                    tInvDataTrans[i] = null;
                }

            // only a trade that moves something counts for the achievements
            var moved = thisItems.Count(x => x.Item1 != null) + targetItems.Count(x => x.Item1 != null);

            // what each side gives, for the log: the moves below empty these lists
            var thisGives = ItemNames(thisItems);
            var targetGives = ItemNames(targetItems);

            // move thisItems -> tradeTarget (into its backpack too, if it has one)
            for (var i = 0; i < tradeTarget.TradeSlots; i++)
                for (var j = 0; j < thisItems.Count; j++)
                {
                    if (tradeTarget.SlotTypes[i] == 0 && tInvTrans[i] == null || thisItems[j].Item1 != null && tradeTarget.SlotTypes[i] == thisItems[j].Item1.SlotType && tInvTrans[i] == null)
                    {
                        tInvTrans[i] = thisItems[j].Item1;
                        tInvDataTrans[i] = thisItems[j].Item2;
                        thisItems.Remove(thisItems[j]);
                        break;
                    }
                }

            // move tradeItems -> this
            for (var i = 0; i < player.TradeSlots; i++)
                for (var j = 0; j < targetItems.Count; j++)
                {
                    if (player.SlotTypes[i] == 0 && pInvTrans[i] == null || targetItems[j].Item1 != null && player.SlotTypes[i] == targetItems[j].Item1.SlotType && pInvTrans[i] == null)
                    {
                        pInvTrans[i] = targetItems[j].Item1;
                        pInvDataTrans[i] = targetItems[j].Item2;
                        targetItems.Remove(targetItems[j]);
                        break;
                    }
                }

            // save
            if (!Inventory.DatExecute(pInvDataTrans, tInvDataTrans))
            {
                TradeDone(player, tradeTarget, failedMsg);
                return;
            }
            if (!Inventory.Execute(pInvTrans, tInvTrans))
            {
                TradeDone(player, tradeTarget, failedMsg);
                return;
            }

            LogTrade(player, tradeTarget, thisGives);
            LogTrade(tradeTarget, player, targetGives);

            // check for lingering items
            if (thisItems.Count > 0 || targetItems.Count > 0)
            {
                msg = "An error occured while trading! Some items were lost!";
            }
            
            // trade successful, notify and save
            TradeDone(player, tradeTarget, msg);
            if (moved > 0)
            {
                player.Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.Trade));
                tradeTarget.Quests?.Event(new Shared.quests.QuestEvent(Shared.quests.QuestEvents.Trade));
            }
        }

        private static string ItemNames(List<(Item, ItemData)> items)
        {
            var given = items.Where(x => x.Item1 != null).Select(x => x.Item1.ObjectId).ToList();
            return given.Count > 0 ? string.Join(", ", given) : "nothing";
        }

        private void LogTrade(Player player, Player tradeTarget, string items)
        {
            try
            {
                var sb = new StringBuilder($"[{player.World.IdName}({player.World.Id})] ");
                sb.Append($"<{player.Stars} {player.Name} {player.AccountId}-{player.Client.Character.CharId}> traded ");
                sb.Append(items);
                sb.Append($" to <{tradeTarget.Stars} {tradeTarget.Name} {tradeTarget.AccountId}-{tradeTarget.Client.Character.CharId}>");
                StaticLogger.Instance.Info(sb.ToString());
            }
            catch
            {
                System.Console.WriteLine($"<{player.Name} {player.AccountId}-{player.Client.Character.CharId}> Trade Log Error");
            }
        }

        private void TradeDone(Player player, Player tradeTarget, string msg)
        {
            player.Client.SendPacket(new TradeDone
            {
                Code = 1,
                Description = msg
            });

            if (tradeTarget != null)
            {
                tradeTarget.Client.SendPacket(new TradeDone
                {
                    Code = 1,
                    Description = msg
                });
            }

            player.ResetTrade();
        }
    }
}
