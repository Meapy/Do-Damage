using Shared;
using Shared.database;
using Shared.database.guild;
using Shared.database.leaderboard;
using Shared.database.party;
using Shared.pets;
using Shared.resources;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WorldServer.core.net.stats;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.inventory;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.logic;
using WorldServer.networking;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    internal interface IPlayer
    {
        void Damage(int dmg, Entity src);
        // ignoreInvisible: seen through the Invisible effect (the checks of an Empowered boss's
        // fight, resurrection.BossResurrection.InEmpoweredFight), though not when hidden or paused
        bool IsVisibleToEnemy(bool ignoreInvisible = false);
    }

    public partial class Player : Character, IContainer, IPlayer
    {
        public Client Client { get; private set; }

        public bool ShowDeltaTimeLog { get; set; }
        public FameCounter FameCounter { get; private set; }
        // quests, daily login rewards and achievements
        public quests.QuestTracker Quests { get; private set; }
        /// <summary>A new player's guides through their First Steps.</summary>
        public adventurers.Guides Guides { get; private set; }
        public pass.PassTracker Pass { get; private set; }
        public ConcurrentQueue<InboundBuffer> IncomingMessages { get; private set; } = new ConcurrentQueue<InboundBuffer>();
        public Pet Pet { get; set; }

        // the Realm Pass pet effect worn (PassTracker sets it), shown on the pet out
        private int _petEffect;
        public int PetEffect
        {
            get => _petEffect;
            set
            {
                _petEffect = value;
                if (Pet != null)
                    Pet.Effect = value;
            }
        }
        public int PetId { get; set; }
        public int[] SlotTypes { get; private set; }
        public int? GuildInvite { get; set; }
        public bool IsInvulnerable => Ghost || HasConditionEffect(ConditionEffectIndex.Paused) || HasConditionEffect(ConditionEffectIndex.Stasis) || HasConditionEffect(ConditionEffectIndex.Invincible) || HasConditionEffect(ConditionEffectIndex.Invulnerable);
        public int LDBoostTime { get; set; }
        public int XPBoostTime { get; set; }
        public bool IsHidden { get; set; }
        public int TickCount { get; set; }

        public double Breath
        {
            get => _breath;
            set
            {
                OxygenBar = (int)value;
                _breath = value;
            }
        }
        private double _breath;

        public StatsManager Stats { get; private set; }

        /// <summary>Until when they can't talk, by their address (Mutes, MuteNews); null: they can.</summary>
        internal DateTime? MutedUntil { get; set; }
        public bool Muted => MutedUntil > DateTime.UtcNow && Client.Account is { IsAdmin: false };


        // an admin's /god: invincible whatever else gives or takes it (ConditionEffectManager.Held);
        // for as long as they are in this world
        public bool God;

        private StatTypeValue<int> _accountId;
        public int AccountId
        {
            get => _accountId.GetValue(); 
			set => _accountId.SetValue(value);
        }

        private StatTypeValue<int> _baseStat;
        public int BaseStat
        {
            get => _baseStat.GetValue(); 
			set => _baseStat.SetValue(value);
        }

        private StatTypeValue<int> _rank;
        public int Rank
        {
            get => _rank.GetValue();
            set => _rank.SetValue(value);
        }

        private StatTypeValue<int> _colorchat;
        public int ColorChat
        {
            get => _colorchat.GetValue(); 
			set => _colorchat.SetValue(value);
        }

        private StatTypeValue<int> _colornamechat;
        public int ColorNameChat
        {
            get => _colornamechat.GetValue();
			set => _colornamechat.SetValue(value);
        }

        private StatTypeValue<int> _credits;
        public int Credits
        {
            get => _credits.GetValue(); 
			set => _credits.SetValue(value);
        }

        private StatTypeValue<int> _currentFame;
        public int CurrentFame
        {
            get => _currentFame.GetValue();
			set => _currentFame.SetValue(value);
        }

        private StatTypeValue<int> _experience;
        public int Experience
        {
            get => _experience.GetValue();
			set => _experience.SetValue(value);
        }

        private StatTypeValue<int> _experienceGoal;
        public int ExperienceGoal
        {
            get => _experienceGoal.GetValue();
			set => _experienceGoal.SetValue(value);
        }

        private StatTypeValue<int> _fame;
        public int Fame
        {
            get => _fame.GetValue();
			set => _fame.SetValue(value);
        }

        private StatTypeValue<int> _fameGoal;
        public int FameGoal
        {
            get => _fameGoal.GetValue();
			set => _fameGoal.SetValue(value);
        }

        // the account has a character on a Legends board, as of entering this world: the legend
        // glow and its loot boost (LootBoosts.Legend)
        public bool IsLegend { get; private set; }
        // the ended Arena seasons whose #1 solo or group run they were in (ArenaFirsts): each
        // season's glow
        public int[] ArenaFirstSeasons { get; private set; } = System.Array.Empty<int>();

        // the Realm Pass aura worn (StatDataType.Aura; PassTracker sets it)
        private StatTypeValue<int> _aura;
        public int Aura
        {
            get => _aura.GetValue();
            set => _aura.SetValue(value);
        }

        private StatTypeValue<int> _glow;
        public int Glow
        {
            get => _glow.GetValue();
			set => _glow.SetValue(value);
        }

        private StatTypeValue<string> _guild;
        public string Guild
        {
            get => _guild.GetValue();
			set => _guild?.SetValue(value);
        }

        public bool InGuild => !string.IsNullOrEmpty(Guild);
        // the guild's hall (1-4, 0 outside a guild) and so its buffs (GuildHalls.BuffsOf)
        public int GuildHall { get; private set; }
        public HallBuffs GuildBuffs => InGuild ? GuildHalls.BuffsOf(GuildHall) : default;

        // on making, joining, leaving or upgrading a guild: its hall's buffs change, stats included
        public void SetGuildHall(int hall)
        {
            GuildHall = hall;
            Stats?.ReCalculateValues();
        }

        private StatTypeValue<int> _guildRank;
        public int GuildRank
        {
            get => _guildRank.GetValue();
			set => _guildRank.SetValue(value);
        }

        private StatTypeValue<bool> _hasBackpack;
        public bool HasBackpack
        {
            get => _hasBackpack.GetValue();
			set => _hasBackpack.SetValue(value);
        }

        private StatTypeValue<int> _level;
        public int Level
        {
            get => _level.GetValue();
			set => _level.SetValue(value);
        }

        private StatTypeValue<int> _mp;
        public int Mana
        {
            get => _mp.GetValue();
            // never below none: what drains it a tick at a time may ask for more than is left.
            // The Scroll of the Ka's clones drink it, and nothing raises it while they're out
			set => _mp.SetValue(KaHoldsMana(Math.Max(0, value)));
        }

        private StatTypeValue<bool> _nameChosen;
        public bool NameChosen
        {
            get => _nameChosen.GetValue();
			set => _nameChosen.SetValue(value);
        }

        private StatTypeValue<int> _oxygenBar;
        public int OxygenBar
        {
            get => _oxygenBar.GetValue();
			set => _oxygenBar.SetValue(value);
        }

        private StatTypeValue<int> _skin;
        public int Skin
        {
            get => _skin.GetValue();
			set => _skin.SetValue(value);
        }

        // the rank staff are given: above anyone's real rank (classes x 5), so the client draws their star green
        public const int STAFF_STARS = 1000;

        private StatTypeValue<int> _stars;
        public int Stars
        {
            get => _stars.GetValue();
			set => _stars.SetValue(value);
        }

        // Hard Mode (HardModeRules, Shared.resources.HardMode): this character's, chosen at creation
        public bool IsHardMode => Client?.Character?.HardMode ?? false;

        // StatDataType.HardMode, sent to everyone: this character Hard Mode, and the account's star
        // stage and marks (HardMode.StatValue; Player.Leveling.cs keeps it)
        private StatTypeValue<int> _hardMode;
        public int HardModeStat
        {
            get => _hardMode.GetValue();
            set => _hardMode.SetValue(value);
        }

        private StatTypeValue<int> _texture1;
        public int Texture1
        {
            get => _texture1.GetValue();
			set => _texture1.SetValue(value);
        }

        private StatTypeValue<int> _texture2;
        public int Texture2
        {
            get => _texture2.GetValue();
			set => _texture2.SetValue(value);
        }

        private StatTypeValue<bool> _xpBoosted;
        public bool XPBoosted
        {
            get => _xpBoosted.GetValue();
			set => _xpBoosted.SetValue(value);
        }

        private StatTypeValue<int> _partyId;
        public int PartyId
        {
            get => _partyId.GetValue();
			set => _partyId.SetValue(value);
        }

        private StatTypeValue<int> _speedMult;
        public int SpeedMult
        {
            get => _speedMult.GetValue();
            set => _speedMult.SetValue(value);
        }

        public Player(GameServer gameServer, Client client, ushort objectType)
            : base(gameServer, objectType)
        {
            Client = client;
         
            var settings = GameServer.Resources.Settings;
            var gameData = GameServer.Resources.GameData;
            var account = Client.Account;
            var character = client.Character;

            _accountId = new StatTypeValue<int>(this, StatDataType.AccountId, account.AccountId, true);
            _experience = new StatTypeValue<int>(this, StatDataType.Experience, character.Experience, true);
            _experienceGoal = new StatTypeValue<int>(this, StatDataType.ExperienceGoal, 0, true);
            _level = new StatTypeValue<int>(this, StatDataType.Level, character.Level);
            _currentFame = new StatTypeValue<int>(this, StatDataType.CurrentFame, account.Fame, true);
            _fame = new StatTypeValue<int>(this, StatDataType.Fame, character.Fame, true);
            _fameGoal = new StatTypeValue<int>(this, StatDataType.FameGoal, 0, true);
            _stars = new StatTypeValue<int>(this, StatDataType.Stars, 0);
            _hardMode = new StatTypeValue<int>(this, StatDataType.HardMode, 0);
            _guild = new StatTypeValue<string>(this, StatDataType.GuildName, "");
            _guildRank = new StatTypeValue<int>(this, StatDataType.GuildRank, -1);
            _credits = new StatTypeValue<int>(this, StatDataType.Credits, account.Credits, true);
            _nameChosen = new StatTypeValue<bool>(this, StatDataType.NameChosen, account.NameChosen, false, v => account?.NameChosen ?? v);
            _texture1 = new StatTypeValue<int>(this, StatDataType.Texture1, character.Tex1);
            _texture2 = new StatTypeValue<int>(this, StatDataType.Texture2, character.Tex2);
            _skin = new StatTypeValue<int>(this, StatDataType.Skin, 0);
            _glow = new StatTypeValue<int>(this, StatDataType.Glow, 0);
            _aura = new StatTypeValue<int>(this, StatDataType.Aura, 0);
            _xpBoosted = new StatTypeValue<bool>(this, StatDataType.XPBoost, character.XPBoostTime != 0, true);
            _mp = new StatTypeValue<int>(this, StatDataType.Mana, Math.Max(0, character.MP));
            _hasBackpack = new StatTypeValue<bool>(this, StatDataType.HasBackpack, character.HasBackpack, true);
            _oxygenBar = new StatTypeValue<int>(this, StatDataType.OxygenBar, -1, true);
            _baseStat = new StatTypeValue<int>(this, StatDataType.BaseStat, account.SetBaseStat, true);
            _rank = new StatTypeValue<int>(this, StatDataType.Rank, account.Rank);
            _colornamechat = new StatTypeValue<int>(this, StatDataType.ColorNameChat, account.ColorNameChat);
            _colorchat = new StatTypeValue<int>(this, StatDataType.ColorChat, account.ColorChat);
            _partyId = new StatTypeValue<int>(this, StatDataType.PartyId, account.PartyId, true);
            _speedMult = new StatTypeValue<int>(this, StatDataType.SpeedMult, 100, true);
            _ward = new StatTypeValue<int>(this, StatDataType.Ward, 0);
            _wardMax = new StatTypeValue<int>(this, StatDataType.WardMax, 0);
            _chi = new StatTypeValue<int>(this, StatDataType.Chi, 0);
            _tribute = new StatTypeValue<int>(this, StatDataType.Tribute, 0);
            _frenzy = new StatTypeValue<int>(this, StatDataType.Frenzy, 0);
            _wings = new StatTypeValue<int>(this, StatDataType.Wings, 0);
            _glyph = new StatTypeValue<int>(this, StatDataType.Glyph, 0);
            _blades = new StatTypeValue<int>(this, StatDataType.Blades, 0);
            _songStat = new StatTypeValue<int>(this, StatDataType.Song, 0);

            Name = account.Name;
            Health = character.Health;

            XPBoostTime = character.XPBoostTime;
            LDBoostTime = character.LDBoostTime;

            // a skin the account owns (bought, or the Realm Pass's; any, for an admin); else the
            // class's own look
            var skinType = (ushort)character.Skin;
            if (gameData.Skins.ContainsKey(skinType) && account.OwnsSkin(skinType))
            {
                Skin = character.Skin;
                Size = gameData.Skins[skinType].Size;
            }

            var guild = GameServer.Database.GetGuild(account.GuildId);
            if (guild?.Name != null)
            {
                Guild = guild.Name;
                GuildRank = account.GuildRank;
                GuildHall = GuildHalls.HallOf(guild.Level);
            }

            PetId = character.PetId;
            // a pet from before levels: its raise turned into food, once
            PetXp = character.PetXp >= 0 ? character.PetXp : PetLevels.MigratedXp(character.PetUpgrade, PetMaxLevel(PetId));
            PetGrown = character.PetGrown;
            PetTune = PetLevels.Untuned(character.PetTune) ? null : PetLevels.Tune(character.PetTune);

            InitializePotionStacks(character, settings);
            InitializeInventory(gameData, character);

            Stats = new StatsManager(this);

            var address = client.IpAddress;
            _ = Task.Run(() => MutedUntil = Mutes.Until(GameServer.Database.Conn, address, DateTime.UtcNow));

            _ = GameServer.Database.IsLegend(AccountId).ContinueWith(t =>
            {
                IsLegend = t.IsCompletedSuccessfully && t.Result;
                UpdateGlow();
            });

            _ = Task.Run(() => ArenaFirsts.Held(GameServer.Database, AccountId)).ContinueWith(t =>
            {
                ArenaFirstSeasons = t.IsCompletedSuccessfully ? t.Result : System.Array.Empty<int>();
                UpdateGlow();
            });

            if (account.Hidden)
            {
                IsHidden = true;
                ApplyPermanentConditionEffect(ConditionEffectIndex.Invincible);
            }
        }

        public override bool CanBeSeenBy(Player player)
        {
            // only a hidden player depends on who looks (staff don't see them); asked for every
            // pair of players every tick, and the account's fields are parsed on each read
            if (!IsHidden)
                return true;
            var admin = player.Client?.Account.Admin ?? false;
            var moderator = (player.Client.Account.Rank == (int)RankingType.Moderator);
            if (admin || moderator)
                return !IsHidden;
            return true;
        }

        public void Damage(int dmg, Entity src) => Damage(dmg, src, false);

        /// <summary>A hit from `src` the server works out itself; `pierce`: through armour (its
        /// defence doesn't count).</summary>
        public void Damage(int dmg, Entity src, bool pierce)
        {
            if (IsInvulnerable)
            {
                // the Vaelith's wings catch a blow even while nothing hurts them
                if (src is Enemy && HasConditionEffect(ConditionEffectIndex.Invulnerable))
                    WingsCatch(dmg, src, src.X, src.Y);
                return;
            }

            if (src is Enemy)
            {
                EnterCombat();
                WingsCatch(dmg, src, src.X, src.Y);
            }
            dmg = GameServer.DamageEvent.Apply(src, dmg);
            var raw = dmg;
            dmg = (int)Stats.GetDefenseDamage(dmg, pierce);
            dmg = ArenaTaken(dmg);
            dmg = ShieldedDamage(dmg);
            dmg = FrontlineDamage(dmg);
            dmg = WingsGuard(dmg);
            if (!HasConditionEffect(ConditionEffectIndex.Invulnerable))
            {
                dmg = WardAbsorb(dmg);
                dmg = Taken(VowedDamage(dmg));
                Health -= dmg;
                if (dmg > 0)
                    ClimbSlip();
            }

            World.BroadcastIfVisibleExclude(new DamageMessage()
            {
                TargetId = Id,
                Effects = 0,
                DamageAmount = dmg,
                Kill = Health <= 0,
                BulletId = 0,
                ObjectId = src.Id
            }, this, this);
            Replay.Hurt(replay.ReplayRecorder.FromHit, src.ObjectType, src.Id, raw, dmg,
                HasConditionEffect(ConditionEffectIndex.Invulnerable) ? replay.ReplayRecorder.FlagNoHarm : (byte)0);

            if (Health <= 0)
                Death(src.ObjectDesc.DisplayId ?? src.ObjectDesc.IdName, src.Spawned);
        }

        public int GetCurrency(CurrencyType currency) => currency switch
        {
            CurrencyType.Gold => Credits,
            CurrencyType.Fame => CurrentFame,
            _ => 0,
        };

        // the admin flag or rank 6 (DbAccount.IsAdmin): left out of the Herald's week and the staff dashboard
        public bool IsAdmin => Client?.Account?.IsAdmin == true;

        public int GetMaxedStats()
        {
            var playerDesc = GameServer.Resources.GameData.Classes[ObjectType];
            return playerDesc.Stats.Where((t, i) => Stats.Base[i] >= t.MaxValue).Count();
        }

        // whether the stat of this index is at its class's highest, or past it
        public bool IsStatMaxed(int idx) =>
            Stats.Base[idx] >= GameServer.Resources.GameData.Classes[ObjectType].Stats[idx].MaxValue;

        public override void Init(World owner)
        {
            base.Init(owner);
            if (owner.MinSightRadius > 0)
                SetSightRadius(_askedSightRadius);
            if (Client.GameServer.Configuration.serverSettings.testStack)
                TestStackStart();
            SpawnPetIfAttached(owner);

            FameCounter = new FameCounter(this);
            Quests = new quests.QuestTracker(this);
            Guides = new adventurers.Guides(this);
            Guides.Arrived();
            Pass = new pass.PassTracker(this);
            InitChampion();
            FameGoal = GetFameGoal(FameCounter.ClassStats[ObjectType].BestFame);
            ExperienceGoal = GetExpGoal(Client.Character.Level);

            // Standardowe pobranie gwiazdek z postępów konta
            Stars = GetStars();
            HardModeStat = GetHardModeStat(out _);

            // staff show a green star: a rank above anyone's (the client's stars::STAFF)
            if (Client.Account.IsAdmin)
            {
                Stars = STAFF_STARS;
            }

            TickCount = 0;

            // underwater: a full breath to start with (Player.Breath.cs)
            if (AirSeconds(owner) > 0)
                Breath = 100;
            if (owner is NexusWorld)
            {
                var settings = Client.GameServer.Configuration.serverSettings;
                if (settings.lootEvent > 0)
                    if (settings.expEvent > 0)
                        SendInfo($"A server wide event is giving you a {Math.Round(settings.expEvent * 100, 0)}% XP Boost and {Math.Round(settings.lootEvent * 100, 0)}% loot boost.");
                    else
                        SendInfo($"A server wide event is giving you a {Math.Round(settings.lootEvent * 100, 0)}% loot boost.");
                if (owner.isWeekend)
                    SendInfo($"It's the weekend! You've been given an additional {Math.Round(settings.wkndBoost * 100, 0)}% loot boost.");
                if (GameServer.DamageEvent.Active)
                    SendInfo(GameServer.DamageEvent.Message);
                foreach (var e in ServerEvents.Active(settings.events, DateTime.UtcNow))
                    SendInfo(e.Message());
                if (owner.MapEvent == MapEvents.Christmas)
                    SendInfo("Merry Christmas! The Nexus is snowed in until the end of December: find the Great Christmas Tree by the realm portal.");
                var freeGuildsUntil = GuildPrice.FreeUntil(settings);
                if (GuildPrice.Free(freeGuildsUntil, DateTime.UtcNow))
                    SendInfo(GuildPrice.Message(freeGuildsUntil.Value));
                // a gold discount (Shared/database/GoldStore.cs): a banner, and a chat line for
                // clients without it, at most once every 10 minutes an account
                var sale = Shared.database.GoldStore.BlackFriday;
                var saleLeft = Shared.database.GoldStore.DiscountToTell(Client.GameServer.Database.Conn, sale, AccountId, DateTime.UtcNow);
                if (saleLeft != null)
                {
                    Client.SendPacket(GlobalNotificationMessage.GoldSaleBanner(sale.PercentOff, saleLeft.Value, sale.Name));
                    var hours = (int)Math.Ceiling(saleLeft.Value.TotalHours);
                    SendInfo($"{sale.Name}: all gold is {sale.PercentOff}% off in the Gold Store (dodmg.com/gold.html) for the next " +
                             (hours > 1 ? $"{hours} hours." : $"{Math.Max(1, (int)Math.Ceiling(saleLeft.Value.TotalMinutes))} minutes."));
                }
                // how they found the game: a small card, until they answer or close it
                if (Shared.database.FoundUsPoll.ToAsk(Client.GameServer.Database.Conn, AccountId))
                    Client.SendPacket(GlobalNotificationMessage.AskFoundUs());
            }

            commands.Command.AutoAim.Resend(this);

            ResetNewbiePeriod();
            if (Guides.Covered)
            {
                _newbiePeriod = adventurers.GuideRules.ArrivalCoverMs;
                _standMs = adventurers.GuideRules.ArrivalStandMs;
                _standX = float.NaN;
            }
            TakeArrivalShield();
            InitializeUpdate();
        }

        public void Reconnect(World world)
        {
            if (world == null)
            {
                SendError("Portal Not Implemented!");
                return;
            }

            // a dungeon still being tested: only admins go in, whatever brings them (a portal,
            // /visit, /summon, /back, a party)
            if (SealedDungeons.WhyAdminsOnly(world.IdName) is { } adminsOnly && !Client.Account.IsAdmin)
            {
                SendError(adminsOnly);
                return;
            }

            Client.Reconnect(new Reconnect()
            {
                Host = "",
                Port = GameServer.Configuration.serverInfo.port,
                GameId = world.Id,
                Name = world.IdName
            });

            var party = DbPartySystem.Get(Client.Account.Database, Client.Account.PartyId);
            if (party != null && party.PartyLeader.Item1 == Client.Account.Name && party.PartyLeader.Item2 == Client.Account.AccountId)
                party.WorldId = -1;
        }

        public void SaveToCharacter()
        {
            if (Client == null || Client.Character == null) 
                return;

            var chr = Client.Character;
            chr.Level = Level;
            chr.Experience = Experience;
            chr.Fame = Fame;
            chr.Health = Health <= 0 ? 1 : Health;
            chr.MP = Mana;
            chr.Stats = Stats.Base.GetStats();
            chr.Tex1 = Texture1;
            chr.Tex2 = Texture2;
            chr.Skin = Skin;
            chr.FameStats = FameCounter?.Stats?.Write() ?? chr.FameStats;
            chr.LastSeen = DateTime.Now;
            chr.HealthStackCount = HealthPotionStack.Count;
            chr.MagicStackCount = MagicPotionStack.Count;
            chr.HasBackpack = HasBackpack;
            chr.PetId = PetId;
            chr.PetXp = PetXp;
            chr.PetGrown = PetGrown;
            chr.PetTune = PetTune ?? new int[0];
            chr.PetUpgrade = 0;
            chr.Items = Inventory.GetItemTypes();
            chr.XPBoostTime = XPBoostTime;
            chr.LDBoostTime = LDBoostTime;
            chr.Datas = Inventory.Data.GetDatas();

            Stats.ReCalculateValues();
        }
        public override void Tick(ref TickTime time)
        {
            if (Ghost)
            {
                if (KeepAlive(time))
                    GhostTick(time);
                base.Tick(ref time);
                return;
            }
            if (KeepAlive(time))
            {
                if (ShowDeltaTimeLog)
                    SendInfo($"[DeltaTime]: {World.DisplayName} -> {time.ElapsedMsDelta}");
                HandleOxygen(time);
                CheckTradeTimeout(time);
                HandleQuest(time);
                HandleGuide(time);
                HandleEffects(ref time);
                HandleRegen(ref time);
                LowHealthBoosts();
                TickCombat();
                RelicTick();
                WardTick(ref time);
                DuatTick(ref time);
                ArenaPowersTick(ref time);
                ChiTick();
                TributeTick();
                FrenzyTick();
                FoldTick(ref time);
                GlyphTick(ref time);
                BladesTick();
                SongTick(ref time);
                LastBreath();
                UpdateStatTones();
                GroundEffect(time);
                TickCooldownTimers(time);
                TickSlotCooldowns(time);
                FameCounter.Tick(time);
                Quests?.Tick(ref time);
                Guides?.Tick(ref time);
                Pass?.Tick(ref time);
                TickChampion(time.DeltaTime);
                TickNexusAfk(time);
                TickVisits();
                AutoPickupPotions();
                if (TickCount % 5 == 0)
                    PassiveEffects();
                TickCount++;
            }
            base.Tick(ref time);
        }

        // todo rename these damn things
        public bool CantApplySlotEffect(int slot)
        {
            return _slotEffectCooldowns[slot] > 0;
        }

        internal void SetSlotEffectCooldown(float time, int slot)
        {
            var cooldown = Math.Max((int)(time * 1000), 0);
            _slotEffectCooldowns[slot] = cooldown;
            if (cooldown > 0)
                InvokeStatChange((StatDataType)((byte)StatDataType.EquipmentCooldown0 + slot), cooldown, true);
        }

        protected override void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            base.ExportStats(stats, isOtherPlayer);
            if (!isOtherPlayer)
            {
                ExportSelf(stats);
                ExportOther(stats);
                return;
            }
            ExportOther(stats);
        }

        private void ExportSelf(IDictionary<StatDataType, object> stats)
        {
            stats[StatDataType.Inventory4] = Inventory[4]?.ObjectType ?? -1;
            stats[StatDataType.Inventory5] = Inventory[5]?.ObjectType ?? -1;
            stats[StatDataType.Inventory6] = Inventory[6]?.ObjectType ?? -1;
            stats[StatDataType.Inventory7] = Inventory[7]?.ObjectType ?? -1;
            stats[StatDataType.Inventory8] = Inventory[8]?.ObjectType ?? -1;
            stats[StatDataType.Inventory9] = Inventory[9]?.ObjectType ?? -1;
            stats[StatDataType.Inventory10] = Inventory[10]?.ObjectType ?? -1;
            stats[StatDataType.Inventory11] = Inventory[11]?.ObjectType ?? -1;
            stats[StatDataType.BackPack0] = Inventory[12]?.ObjectType ?? -1;
            stats[StatDataType.BackPack1] = Inventory[13]?.ObjectType ?? -1;
            stats[StatDataType.BackPack2] = Inventory[14]?.ObjectType ?? -1;
            stats[StatDataType.BackPack3] = Inventory[15]?.ObjectType ?? -1;
            stats[StatDataType.BackPack4] = Inventory[16]?.ObjectType ?? -1;
            stats[StatDataType.BackPack5] = Inventory[17]?.ObjectType ?? -1;
            stats[StatDataType.BackPack6] = Inventory[18]?.ObjectType ?? -1;
            stats[StatDataType.BackPack7] = Inventory[19]?.ObjectType ?? -1;
            for (var i = 0; i < InventoryConstants.NUM_SWAP_SLOTS; i++)
                stats[(StatDataType)((int)StatDataType.SwapSlot0 + i)] = Inventory[InventoryConstants.SWAP_FIRST + i]?.ObjectType ?? -1;
            stats[StatDataType.Attack] = Stats[2];
            stats[StatDataType.Defense] = Stats[3];
            stats[StatDataType.Speed] = Stats[4];
            stats[StatDataType.Dexterity] = Stats[5];
            stats[StatDataType.Vitality] = Stats[6];
            stats[StatDataType.Wisdom] = Stats[7];
            stats[StatDataType.AttackBonus] = Stats.Boost[2];
            stats[StatDataType.DefenseBonus] = Stats.Boost[3];
            stats[StatDataType.SpeedBonus] = Stats.Boost[4];
            stats[StatDataType.DexterityBonus] = Stats.Boost[5];
            stats[StatDataType.VitalityBonus] = Stats.Boost[6];
            stats[StatDataType.WisdomBonus] = Stats.Boost[7];
            stats[StatDataType.HealthStackCount] = HealthPotionStack.Count;
            stats[StatDataType.MagicStackCount] = MagicPotionStack.Count;
            stats[StatDataType.HasBackpack] = HasBackpack ? 1 : 0;
            for (var slot = 0; slot < InventoryConstants.NUM_EQUIPMENT_SLOTS; slot++)
                stats[(StatDataType)((byte)StatDataType.EquipmentCooldown0 + slot)] = _slotEffectCooldowns[slot];
            stats[StatDataType.LDBoostTime] = LDBoostTime / 1000;
            stats[StatDataType.XPBoost] = (XPBoostTime != 0) ? 1 : 0;
            stats[StatDataType.XPBoostTime] = XPBoostTime / 1000;
            stats[StatDataType.BaseStat] = Client?.Account?.SetBaseStat ?? 0;
            stats[StatDataType.Rank] = Client?.Account?.Rank ?? 0;
            stats[StatDataType.InventoryData4] = Inventory.Data[4]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData5] = Inventory.Data[5]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData6] = Inventory.Data[6]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData7] = Inventory.Data[7]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData8] = Inventory.Data[8]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData9] = Inventory.Data[9]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData10] = Inventory.Data[10]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData11] = Inventory.Data[11]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData0] = Inventory.Data[12]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData1] = Inventory.Data[13]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData2] = Inventory.Data[14]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData3] = Inventory.Data[15]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData4] = Inventory.Data[16]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData5] = Inventory.Data[17]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData6] = Inventory.Data[18]?.GetData() ?? "{}";
            stats[StatDataType.BackPackData7] = Inventory.Data[19]?.GetData() ?? "{}";
            stats[StatDataType.Credits] = Credits;
        }

        // minimal export for other players
        // things we wont see or need to know dont get exported
        private void ExportOther(IDictionary<StatDataType, object> stats)
        {
            stats[StatDataType.AccountId] = AccountId;
            // the six stats' whole values (gear and all), for the Rust client's player card: a
            // stat's value shows when its chip is hovered. An older client ignores them.
            stats[StatDataType.Attack] = Stats[2];
            stats[StatDataType.Defense] = Stats[3];
            stats[StatDataType.Speed] = Stats[4];
            stats[StatDataType.Dexterity] = Stats[5];
            stats[StatDataType.Vitality] = Stats[6];
            stats[StatDataType.Wisdom] = Stats[7];
            stats[StatDataType.Experience] = Experience - GetLevelExp(Level);
            stats[StatDataType.ExperienceGoal] = ExperienceGoal;
            stats[StatDataType.Level] = Level;
            stats[StatDataType.CurrentFame] = CurrentFame;
            stats[StatDataType.Fame] = Fame;
            stats[StatDataType.FameGoal] = FameGoal;
            stats[StatDataType.Stars] = Stars;
            stats[StatDataType.HardMode] = HardModeStat;
            stats[StatDataType.GuildName] = Guild;
            stats[StatDataType.GuildRank] = GuildRank;
            stats[StatDataType.NameChosen] = (Client.Account?.NameChosen ?? NameChosen) ? 1 : 0;
            stats[StatDataType.Texture1] = Texture1;
            stats[StatDataType.Texture2] = Texture2;
            stats[StatDataType.Skin] = Skin;
            stats[StatDataType.Glow] = Glow;
            stats[StatDataType.Mana] = Mana;
            stats[StatDataType.Inventory0] = Inventory[0]?.ObjectType ?? -1;
            stats[StatDataType.Inventory1] = Inventory[1]?.ObjectType ?? -1;
            stats[StatDataType.Inventory2] = Inventory[2]?.ObjectType ?? -1;
            stats[StatDataType.Inventory3] = Inventory[3]?.ObjectType ?? -1;
            stats[StatDataType.Inventory4] = Inventory[4]?.ObjectType ?? -1;
            stats[StatDataType.MaximumHealth] = Stats[0];
            stats[StatDataType.MaximumMana] = Stats[1];
            stats[StatDataType.HealthBoost] = Stats.Boost[0];
            stats[StatDataType.ManaBoost] = Stats.Boost[1];
            stats[StatDataType.OxygenBar] = OxygenBar;
            stats[StatDataType.ColorNameChat] = ColorNameChat;
            stats[StatDataType.ColorChat] = ColorChat;
            stats[StatDataType.PartyId] = Client.Account?.PartyId ?? -1;
            stats[StatDataType.StatTones] = StatTones();
            stats[StatDataType.Ward] = Ward;
            stats[StatDataType.WardMax] = WardMax;
            if (Ghost)
                stats[StatDataType.Ghost] = 1;
            if (Aura != 0)
                stats[StatDataType.Aura] = Aura;
            if (Chi != 0)
                stats[StatDataType.Chi] = Chi;
            if (Tribute != 0)
                stats[StatDataType.Tribute] = Tribute;
            if (Frenzy != 0)
                stats[StatDataType.Frenzy] = Frenzy;
            if (Wings != 0)
                stats[StatDataType.Wings] = Wings;
            if (Glyph != 0)
                stats[StatDataType.Glyph] = Glyph;
            if (Blades != 0)
                stats[StatDataType.Blades] = Blades;
            if (SongStat != 0)
                stats[StatDataType.Song] = SongStat;
            stats[StatDataType.InventoryData0] = Inventory.Data[0]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData1] = Inventory.Data[1]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData2] = Inventory.Data[2]?.GetData() ?? "{}";
            stats[StatDataType.InventoryData3] = Inventory.Data[3]?.GetData() ?? "{}";
        }

        private double HealthRegenCarry;
        private double ManaRegenCarry;

        private void HandleRegen(ref TickTime time)
        {
            var maxHP = Stats[0];
            if(CanRegenerateHealth() && Health < maxHP)
            {
                var vitalityStat = Stats[6];

                HealthRegenCarry += (1.0 + (0.36 * vitalityStat)) * time.DeltaTime;
                if (HasConditionEffect(ConditionEffectIndex.Healing))
                    HealthRegenCarry += 20.0 * time.DeltaTime;

                var regen = (int)Math.Ceiling(HealthRegenCarry);
                if (regen > 0)
                {
                    Health = Math.Min(Health + regen, maxHP);
                    HealthRegenCarry -= regen;
                }
            }

            var maxMP = Stats[1];
            if (CanRegenerateMana() && Mana < maxMP)
            {
                var wisdomStat = Stats[7];

                ManaRegenCarry += (1.0 + (0.24 * wisdomStat)) * time.DeltaTime;

                var regen = (int)Math.Ceiling(ManaRegenCarry);
                if (regen > 0)
                {
                    Mana = Math.Min(Mana + regen, maxMP);
                    ManaRegenCarry -= regen;
                }
            }
        }

        private void SpawnPetIfAttached(World owner)
        {
            // despawn old pet if found
            if (Pet != null)
                owner.LeaveWorld(Pet);

            if (Client.Account.Hidden)
                return;

            // create new pet
            var petId = PetId;
            if (petId != 0 && GameServer.Resources.GameData.ObjectDescs.TryGetValue((ushort)petId, out var petDesc))
            {
                var pet = new Pet(GameServer, this, (ushort)petId);
                pet.Move(X, Y);
                pet.Z = Z;
                float draw;
                (pet.DamageScale, pet.HealHp, pet.HealMp, draw) = PetPower();
                pet.OwnHealing = PetMaxLevel(petId, PetGrown) > 1;
                pet.Effect = PetEffect;
                owner.EnterWorld(pet);
                // it grows with its level (PetLevels.DrawScale)
                if (petDesc.Size > 0)
                    pet.Size = (int)Math.Round(petDesc.Size * draw);
                Pet = pet;
            }
            else if (petId != 0)
                WorldServer.utils.StaticLogger.Instance.Warn($"Pet type {petId:x4} of {Name} not found");
        }

        private void TickCooldownTimers(TickTime time)
        {
            var dt = time.ElapsedMsDelta;
            if (World is VaultWorld || World is NexusWorld || World.InstanceType == WorldResourceInstanceType.Guild || World.Id == 10)
                return;
            
            if (XPBoostTime > 0)
            {    
                if (Level >= 20)
                    XPBoostTime = 0;

                XPBoostTime = Math.Max(XPBoostTime - dt, 0);
                if (XPBoostTime == 0)
                    XPBoosted = false;
            }

            if (LDBoostTime > 0)
                LDBoostTime = Math.Max(LDBoostTime - dt, 0);
        }

        private void TickSlotCooldowns(TickTime time)
        {
            var dt = time.ElapsedMsDelta;
            for (var slot = 0; slot < 4; slot++)
            {
                var previous = _slotEffectCooldowns[slot];
                _slotEffectCooldowns[slot] = Math.Max(previous - dt, 0);
                if (previous > 0 && _slotEffectCooldowns[slot] == 0)
                    InvokeStatChange((StatDataType)((byte)StatDataType.EquipmentCooldown0 + slot), 0, true);
            }
        }
    }
}
