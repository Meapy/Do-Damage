using Shared;
using Shared.resources;
using System;
using System.Collections.Generic;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.objects.connection;
using WorldServer.core.objects.containers;
using WorldServer.core.objects.vendors;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.census;
using WorldServer.logic;
using WorldServer.logic.transitions;
using WorldServer.utils;

namespace WorldServer.core.objects
{
    public class Entity : ICollidable<Entity>
    {
        private const float COL_SKIP_BOUNDARY = 0.4f;

        // used for behaviour system
        // Hashset to have non duplicates
        private readonly HashSet<string> Labels = new HashSet<string>();
        public bool HasLabel(string labelName) => Labels.Contains(labelName.ToLower());
        public bool SetLabel(string labelName) => Labels.Equals(labelName.ToLower());
        public bool RemoveLabel(string labelName) => Labels.Remove(labelName.ToLower());

        private StatTypeValue<int> _altTextureIndex;
        private StatTypeValue<string> _name;
        private StatTypeValue<int> _size;
        private State _enteredState;
        private bool _stateEntry;
        private Dictionary<object, object> _states;
        private StatTypeValue<float> _x;
        private StatTypeValue<float> _y;
        private readonly ConditionEffectManager _conditionEffectManager;
        private int? _lifetimeMs;

        private Position? _spawnPoint;
        public Position? SpawnPoint => _spawnPoint ??= new Position(X, Y);
        // where it returns to from now on (ReturnToSpawn, StayCloseToSpawn): a boss raised off its
        // arena's middle (VoidArena)
        public void SetSpawnPoint(Position at) => _spawnPoint = at;

        public bool GivesNoXp { get; set; }
        public float? SavedAngle { get; set; }
        // set by a world-specific BossStats so the general one steps aside
        public bool StatsTunedForWorld { get; set; }
        public bool Spawned { get; set; }
        public bool SpawnedByBehavior { get; set; }
        // Brought in by the behaviours (Spawn, TossObject, Transform...) of a damage event's enemy, or
        // of something it brought in: its attacks are softened with theirs (DamageEvent).
        public bool DamageEventSummon { get; private set; }

        /// <summary>The monster whose Spawn, SpawnRing or KeepMinions brought this in (MinionsLeaveWithMe).</summary>
        public Entity Summoner;

        public void SummonedBy(Entity host)
        {
            DamageEventSummon = host.DamageEventSummon || GameServer.DamageEvent.Names(host.ObjectType);
            // on the floor of what brought it in (worlds of stacked floors)
            Z = host.Z;
        }

        public bool Dead { get; protected set; }

        // Oryx 3, 4 and 5 shrug off crowd control: nothing stops, freezes or slows them (Curse and
        // Armor Broken still take hold)
        private static readonly HashSet<string> EndgameBosses = new HashSet<string>
        {
            "Oryx the Mad God 3", "Oryx the Mad God 4", "Oryx the Ascended God"
        };

        private static readonly ConditionEffectIndex[] EndgameBossImmunities =
        {
            ConditionEffectIndex.StunImmune, ConditionEffectIndex.ParalyzedImmune, ConditionEffectIndex.PetrifiedImmune,
            ConditionEffectIndex.StasisImmune, ConditionEffectIndex.DazedImmune, ConditionEffectIndex.SlowedImmune
        };

        protected Entity(GameServer coreServerManager, ushort objType)
        {
            GameServer = coreServerManager;

            ObjectType = objType;

            coreServerManager.BehaviorDb.ResolveBehavior(this);
            coreServerManager.Resources.GameData.ObjectDescs.TryGetValue(ObjectType, out var desc);
            ObjectDesc = desc;

            _conditionEffectManager = new ConditionEffectManager(this);

            if (ObjectDesc == null)
                throw new Exception($"ObjectDesc is NUll: {ObjectType.To4Hex()}");

            if (ObjectDesc.Invincible)
                ApplyPermanentConditionEffect(ConditionEffectIndex.Invincible);
            if (ObjectDesc.ArmorBreakImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.ArmorBrokenImmune);
            if (ObjectDesc.CurseImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.CurseImmune);
            if (ObjectDesc.DazedImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.DazedImmune);
            if (ObjectDesc.ParalyzeImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.ParalyzedImmune);
            if (ObjectDesc.PetrifyImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.PetrifiedImmune);
            if (ObjectDesc.SlowedImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.SlowedImmune);
            if (ObjectDesc.StasisImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.StasisImmune);
            if (ObjectDesc.StunImmune)
                ApplyPermanentConditionEffect(ConditionEffectIndex.StunImmune);
            if (EndgameBosses.Contains(ObjectDesc.IdName))
                foreach (var immunity in EndgameBossImmunities)
                    ApplyPermanentConditionEffect(immunity);

            _name = new StatTypeValue<string>(this, StatDataType.Name, ObjectDesc.DisplayName);
            _size = new StatTypeValue<int>(this, StatDataType.Size, ObjectDesc.Size);
            _altTextureIndex = new StatTypeValue<int>(this, StatDataType.AltTextureIndex, -1);
            _x = new StatTypeValue<float>(this, StatDataType.None, 0);
            _y = new StatTypeValue<float>(this, StatDataType.None, 0);
        }

        public event EventHandler<StatChangedEventArgs> StatChanged;

        public int AltTextureIndex { get => _altTextureIndex.GetValue(); set => _altTextureIndex?.SetValue(value); }
        public Player AttackTarget { get; set; }
        public CollisionNode<Entity> CollisionNode { get; set; }

        public GameServer GameServer { get; private set; }
        public State CurrentState { get; private set; }
        public int Id { get; internal set; } = -1;
        public string Name { get => _name.GetValue(); set => _name?.SetValue(value); }
        public ObjectDesc ObjectDesc { get; private set; }
        public ushort ObjectType { get; protected set; }
        public World World { get; private set; }
        public CollisionMap<Entity> Parent { get; set; }
        public int Size { get => _size.GetValue(); set => _size?.SetValue(value); }

        public int NextBulletId = 1;
        public int NextAbilityBulletId = 0x40000000;

        public int AllyOwnerId = -1;
        // an ally's hits, in percent: a tempered Realmforged ability's summons hit as much harder as
        // its own shots do (Player.Realmforged.cs, RealmAllyPercent)
        public int AllyDamagePercent = 100;

        public int AllyDamage(int damage) => AllyDamagePercent == 100 ? damage : damage * AllyDamagePercent / 100;

        public int GetNextBulletId(int numShots = 1, bool ability = false)
        {
            if (ability)
            {
                var currentAbilityId = NextAbilityBulletId;
                NextAbilityBulletId += numShots;
                return currentAbilityId;
            }

            var currentBulletId = NextBulletId;
            NextBulletId += numShots;
            return currentBulletId;
        }

        public IDictionary<object, object> StateStorage
        {
            get
            {
                if (_states == null)
                    _states = new Dictionary<object, object>();
                return _states;
            }
        }

        public Position Position => new Position(X, Y);

        public float X
        {
            get => _x.GetValue(); 
            set => _x.SetValue(value);
        }

        public float Y
        {
            get => _y.GetValue();
            set => _y.SetValue(value);
        }

        // How high it stands, in tiles: in a world of stacked floors (World.Levels) the floor it is
        // on and how far up a stair. The ground it walks on, what it reaches and who it can see go
        // by it (TileOccupied, DistTo). 0 everywhere else.
        private float _z;
        public float Z
        {
            get => _z;
            set
            {
                if (_z == value)
                    return;
                _z = value;
                if (World?.Levels != null)
                    InvokeStatChange(StatDataType.Height, HeightStat);
            }
        }

        protected int HeightStat => (int)MathF.Round(_z * 1000);

        public float PrevX { get; private set; }
        public float PrevY { get; private set; }

        public bool MoveToward(ref Position pos, float speed) => MoveToward(pos.X, pos.Y, speed);
        public bool MoveToward(float x, float y, float speed)
        {
            var facing = AngleTo(x, y);
            var spd = ClampSpeed(GetSpeedMultiplier(speed), 0.0f, (float)DistTo(x, y));
            var newPos = PointAt(facing, spd);
            if (X != newPos.X || Y != newPos.Y)
            {
                ValidateAndMove(newPos.X, newPos.Y);
                return true;
            }
            return false;
        }

        public static Entity Resolve(GameServer gameServer, string name)
        {
            if (!gameServer.Resources.GameData.IdToObjectType.TryGetValue(name, out ushort id))
                return null;
            return Resolve(gameServer, id);
        }

        public static Entity Resolve(GameServer gameServer, ushort objectType)
        {
            var desc = gameServer.Resources.GameData.ObjectDescs[objectType];
            int? hp = desc.MaxHP == 0 ? null : desc.MaxHP;
            var type = desc.Class;

            if (desc.Connects)
                return new ConnectedObject(gameServer, objectType);
            if (desc.Container)
                return new Container(gameServer, objectType);
            if (desc.Enemy)
                return new Enemy(gameServer, objectType);
            
            switch (type)
            {
                case "GameObject":
                case "CharacterChanger":
                case "MoneyChanger":
                case "NameChanger":
                    return new StaticObject(gameServer, objectType, hp, true, false, true);
                case "Character":   //Other characters means enemy
                    return new Enemy(gameServer, objectType);
                case "GuildHallPortal":
                case "ArenaPortal":
                case "Portal":
                    return new Portal(gameServer, objectType);
                case "ClosedVaultChest":
                    return new ClosedVaultChest(gameServer, objectType);
                case "Merchant":
                    return new NexusMerchant(gameServer, objectType);
                case "GuildMerchant":
                    return new GuildMerchant(gameServer, objectType);
                case "GuildRegister":
                    return new GuildRegister(gameServer, objectType);
                case "ClosedVaultChestGold":
                case "VaultChest":
                case "MarketNPC":
                case "SkillTree":
                case "Forge":
                case "StatNPC":
                    return new SellableMerchant(gameServer, objectType);
            }
            return new StaticObject(gameServer, objectType, null, true, false, false);
        }

        public void ApplyPermanentConditionEffect(ConditionEffectIndex effect)
        {
            if (!CanApplyCondition(effect))
                return;
            _conditionEffectManager.AddPermanentCondition((byte)effect);
        }

        public void ApplyConditionEffect(ConditionEffectIndex effect, int durationMs)
        {
            if (!CanApplyCondition(effect))
                return;
            _conditionEffectManager.AddCondition((byte)effect, durationMs);
        }

        // past the entity's immunities: what breaks through them on purpose (the Crucible's caches
        // landing on a champion, CrucibleCaches.cs)
        public void ForceConditionEffect(ConditionEffectIndex effect, int durationMs) =>
            _conditionEffectManager.AddCondition((byte)effect, durationMs);

        public void ExtendConditionEffect(ConditionEffectIndex effect, int durationMs)
        {
            if (!CanApplyCondition(effect))
                return;
            _conditionEffectManager.ExtendCondition((byte)effect, durationMs);
        }

        public void ApplyConditionEffect(params ConditionEffect[] effs)
        {
            foreach (var i in effs)
            {
                if (!CanApplyCondition(i.Effect))
                    continue;
                _conditionEffectManager.AddCondition((byte)i.Effect, i.DurationMS);
            }
        }

        public void SetLifetime(int durationMs)
        {
            _lifetimeMs = Math.Max(0, durationMs);
            InvokeStatChange(StatDataType.LifetimeMs, _lifetimeMs.Value);
        }

        public bool HasConditionEffect(ConditionEffectIndex effect) => _conditionEffectManager.HasCondition((byte)effect);
        public void RemoveCondition(ConditionEffectIndex effect) => _conditionEffectManager.RemoveCondition((byte)effect);
        public void ResendConditions() => _conditionEffectManager.Resend();

        protected virtual bool CanApplyCondition(ConditionEffectIndex effect)
        {
            if (effect == ConditionEffectIndex.Stunned && HasConditionEffect(ConditionEffectIndex.StunImmune))
                return false;
            if (effect == ConditionEffectIndex.Stasis && HasConditionEffect(ConditionEffectIndex.StasisImmune))
                return false;
            if (effect == ConditionEffectIndex.Paralyzed && HasConditionEffect(ConditionEffectIndex.ParalyzedImmune))
                return false;
            if (effect == ConditionEffectIndex.ArmorBroken && HasConditionEffect(ConditionEffectIndex.ArmorBrokenImmune))
                return false;
            //if (effect == ConditionEffectIndex.Unstable && HasConditionEffect(ConditionEffectIndex.UnstableImmune))
            //    return false;
            if (effect == ConditionEffectIndex.Curse && HasConditionEffect(ConditionEffectIndex.CurseImmune))
                return false;
            if (effect == ConditionEffectIndex.Petrify && HasConditionEffect(ConditionEffectIndex.PetrifiedImmune))
                return false;
            if (effect == ConditionEffectIndex.Dazed && HasConditionEffect(ConditionEffectIndex.DazedImmune))
                return false;
            if (effect == ConditionEffectIndex.Slowed && HasConditionEffect(ConditionEffectIndex.SlowedImmune))
                return false;
            return true;
        }

        public virtual bool CanBeSeenBy(Player player) => true;

        public ObjectStats ExportStats(bool isOtherPlayer)
        {
            var stats = new Dictionary<StatDataType, object>();
            ExportStats(stats, isOtherPlayer);
            return new ObjectStats()
            {
                Id = Id,
                X = X,
                Y = Y,
                Stats = stats.ToArray()
            };
        }

        public virtual void Init(World owner) => World = owner;

        public void InvokeStatChange(StatDataType t, object val, bool updateSelfOnly = false) => StatChanged?.Invoke(this, new StatChangedEventArgs(t, val, updateSelfOnly));

        /// <summary>Whether any player sees this entity (listens for its stat changes).</summary>
        public bool HasStatListeners => StatChanged != null;

        /// <summary>X or Y changed: the players who see this send its position with their next tick.</summary>
        public void InvokeMoved() => StatChanged?.Invoke(this, StatChangedEventArgs.Moved);

        /// <summary>A static object that walks about (the Nexus's walking NPCs, NexusVillagers): its
        /// moves keep its place in the collision map, as a hittestable one's do, so players it walks
        /// toward still find it.</summary>
        public bool Walks { get; set; }

        public void Move(float x, float y)
        {
            // pets are in PlayersCollision too (World.EnterWorld); moving them keeps them visible to players near their owner
            if (World != null && (!(this is StaticObject) || (this as StaticObject).Hittestable || Walks))
                (this is Enemy || this is StaticObject && !(this is Decoy) ? World.EnemiesCollision : World.PlayersCollision).Move(this, x, y);

            var prevX = X;
            var prevY = Y;
            // both at once, so those who see it are told once
            var movedX = _x.Change(x);
            if ((_y.Change(y) || movedX) && HasStatListeners)
                InvokeMoved();
            PrevX = prevX;
            PrevY = prevY;

            _spawnPoint ??= new Position(X, Y);
            (this as Enemy)?.Moved();
        }

        public virtual void OnChatTextReceived(Player player, string text)
        {
            // ChatEvent behaviours of monsters ported from Doomed Realms
            WorldServer.logic.doomed.DoomedRuntime.OnChat(this, player, text, default);

            var state = CurrentState;

            while (state != null)
            {
                foreach (var t in state.Transitions.OfType<PlayerTextTransition>())
                    t.OnChatReceived(this, player, text);

                state = state.Parent;
            }
        }

        public void SwitchTo(State state)
        {
            CurrentState = state;
            if (CurrentState != null)
                while (CurrentState.States.Count > 0)
                    CurrentState = CurrentState.States[0];

            _stateEntry = true;
        }

        public virtual void Tick(ref TickTime time)
        {
            if (_lifetimeMs.HasValue)
                _lifetimeMs = Math.Max(0, _lifetimeMs.Value - time.ElapsedMsDelta);
            _conditionEffectManager.Update(ref time);

            if (HasConditionEffect(ConditionEffectIndex.Stasis) || BehaviourPaused)
                return;
            TickState(BehaviourTime(time));
        }

        // the time its behaviour is ticked with (an Empowered boss's runs faster)
        protected virtual TickTime BehaviourTime(TickTime time) => time;
        // its behaviour waits (an Empowered boss while it rises)
        protected virtual bool BehaviourPaused => false;

        public void TickState(TickTime time)
        {
            if (CurrentState == null)
                return;

            if (_stateEntry)
            {
                // leave the states last entered up to the one they share with the new state, then
                // enter the new ones. Done here rather than when a transition fires, so a switch
                // ordered by another monster (Order, OrderOnce) also runs the exits: before, it
                // skipped them, and an effect such as Invincible stayed on for good
                var root = State.CommonParent(_enteredState, CurrentState);

                for (var s = _enteredState; s != null && s != root; s = s.Parent)
                    foreach (var i in s.Behaviors)
                        i.OnStateExit(this, time);

                for (var s = CurrentState; s != null && s != root; s = s.Parent)
                    foreach (var i in s.Behaviors)
                        i.OnStateEntry(this, time);

                _enteredState = CurrentState;
                _stateEntry = false;
            }

            var state = CurrentState;
            var transited = false;

            while (state != null)
            {
                if (!transited)
                    foreach (var i in state.Transitions)
                        if (i.Tick(this, time))
                        {
                            transited = true;
                            break;
                        }

                try
                {
                    foreach (var i in state.Behaviors)
                        i.Tick(this, time);
                }
                catch (Exception e)
                {
                    StaticLogger.Instance.Error(e);
                }
                state = state.Parent;
            }
        }

        public bool TileFullOccupied(float x, float y)
        {
            var xx = (int)x;
            var yy = (int)y;

            if (!World.Map.Contains(xx, yy))
                return true;

            var tile = World.TileFor(xx, yy, Z);
            if (!tile.Exists)
                return false;

            if (tile.ObjType != 0)
            {
                var objDesc = GameServer.Resources.GameData.ObjectDescs[tile.ObjType];

                if (objDesc?.FullOccupy == true)
                    return true;
            }

            return false;
        }

        public bool TileOccupied(float x, float y)
        {
            if (this == null || World == null)
                return false;

            var x_ = (int)x;
            var y_ = (int)y;

            var map = World.Map;

            if (map == null)
                return false;

            if (!map.Contains(x_, y_))
                return true;

            var tile = World.TileFor(x_, y_, Z);

            // no floor at this height: a drop (stacked floors), else the edge of the map
            if (!tile.Exists)
                return World.Levels != null;

            var tiles = GameServer.Resources.GameData.Tiles;

            if (!tiles.ContainsKey(tile.TileId))
            {
                StaticLogger.Instance.Error($"There is no tile for tile ID '{tile.TileId}'.");
                return false;
            }

            var tileDesc = tiles[tile.TileId];

            if (tileDesc != null && tileDesc.NoWalk)
                return true;

            if (tile.ObjType != 0)
            {
                var objDescs = GameServer.Resources.GameData.ObjectDescs;

                if (!objDescs.ContainsKey(tile.ObjType))
                {
                    StaticLogger.Instance.Error($"There is no object description for tile object type '{tile.ObjType}'.");
                    return false;
                }

                var objDesc = objDescs[tile.ObjType];
                return objDesc != null && objDesc.EnemyOccupySquare;
            }

            return false;
        }

        public ObjectDef ToDefinition(bool isOtherPlayer = false) => new ObjectDef()
        {
            ObjectType = ObjectType,
            Stats = ExportStats(isOtherPlayer)
        };

        public void ValidateAndMove(float x, float y)
        {
            var pos = new FPoint();
            ResolveNewLocation(x, y, pos);
            // a monster stays where its world allows (the Arena's ring), unless it's already out
            // (the world brings it back)
            if (this is Enemy && World != null && !World.MonsterMayStand(pos.X, pos.Y) && World.MonsterMayStand(X, Y))
                return;
            // nor does it step from firm ground onto ground it shuns (the Arena's lava): it slides
            // along the edge where one way alone keeps it off
            if (this is Enemy self && World != null && World.MonsterShuns(self, pos.X, pos.Y) && !World.MonsterShuns(self, X, Y))
            {
                if (pos.X != X && !World.MonsterShuns(self, pos.X, Y) && RegionUnblocked(pos.X, Y))
                    pos.Y = Y;
                else if (pos.Y != Y && !World.MonsterShuns(self, X, pos.Y) && RegionUnblocked(X, pos.Y))
                    pos.X = X;
                else
                {
                    World.MonsterHeldBack(self);
                    return;
                }
            }
            Move(pos.X, pos.Y);
            // up or down a stair, on stacked floors
            if (World?.Levels != null)
                Z = World.SurfaceZ(X, Y, Z);
        }

        protected virtual void ExportStats(IDictionary<StatDataType, object> stats, bool isOtherPlayer)
        {
            stats[StatDataType.Name] = Name;
            stats[StatDataType.Size] = Size;
            stats[StatDataType.AltTextureIndex] = AltTextureIndex;
            if (_lifetimeMs.HasValue)
                stats[StatDataType.LifetimeMs] = _lifetimeMs.Value;
            if (World?.Levels != null)
                stats[StatDataType.Height] = HeightStat;
            _conditionEffectManager.ExportStats(stats);
        }

        private void CalcNewLocation(float x, float y, FPoint pos)
        {
            var fx = 0f;
            var fy = 0f;
            var isFarX = X % .5f == 0 && x != X || (int)(X / .5f) != (int)(x / .5f);
            var isFarY = Y % .5f == 0 && y != Y || (int)(Y / .5f) != (int)(y / .5f);

            if (!isFarX && !isFarY || RegionUnblocked(x, y))
            {
                pos.X = x;
                pos.Y = y;
                return;
            }

            if (isFarX)
            {
                fx = x > X ? (int)(x * 2) / 2f : (int)(X * 2) / 2f;

                if ((int)fx > (int)X)
                    fx = fx - 0.01f;
            }

            if (isFarY)
            {
                fy = y > Y ? (int)(y * 2) / 2f : (int)(Y * 2) / 2f;

                if ((int)fy > (int)Y)
                    fy = fy - 0.01f;
            }

            if (!isFarX)
            {
                pos.X = x;
                pos.Y = fy;
                return;
            }

            if (!isFarY)
            {
                pos.X = fx;
                pos.Y = y;
                return;
            }

            var ax = x > X ? x - fx : fx - x;
            var ay = y > Y ? y - fy : fy - y;

            if (ax > ay)
            {
                if (RegionUnblocked(x, fy))
                {
                    pos.X = x;
                    pos.Y = fy;
                    return;
                }

                if (RegionUnblocked(fx, y))
                {
                    pos.X = fx;
                    pos.Y = y;
                    return;
                }
            }
            else
            {
                if (RegionUnblocked(fx, y))
                {
                    pos.X = fx;
                    pos.Y = y;
                    return;
                }

                if (RegionUnblocked(x, fy))
                {
                    pos.X = x;
                    pos.Y = fy;
                    return;
                }
            }

            pos.X = fx;
            pos.Y = fy;
        }

        private bool RegionUnblocked(float x, float y)
        {
            if (TileOccupied(x, y))
                return false;

            var xFrac = x - (int)x;
            var yFrac = y - (int)y;

            if (xFrac < 0.5)
            {
                if (TileFullOccupied(x - 1, y))
                    return false;

                if (yFrac < 0.5)
                {
                    if (TileFullOccupied(x, y - 1) || TileFullOccupied(x - 1, y - 1))
                        return false;
                }
                else
                {
                    if (yFrac > 0.5)
                        if (TileFullOccupied(x, y + 1) || TileFullOccupied(x - 1, y + 1))
                            return false;
                }

                return true;
            }

            if (xFrac > 0.5)
            {
                if (TileFullOccupied(x + 1, y))
                    return false;

                if (yFrac < 0.5)
                {
                    if (TileFullOccupied(x, y - 1) || TileFullOccupied(x + 1, y - 1))
                        return false;
                }
                else
                {
                    if (yFrac > 0.5)
                        if (TileFullOccupied(x, y + 1) || TileFullOccupied(x + 1, y + 1))
                            return false;
                }

                return true;
            }

            if (yFrac < 0.5)
            {
                if (TileFullOccupied(x, y - 1))
                    return false;

                return true;
            }

            if (yFrac > 0.5)
                if (TileFullOccupied(x, y + 1))
                    return false;

            return true;
        }

        private void ResolveNewLocation(float x, float y, FPoint pos)
        {
            if (HasConditionEffect(ConditionEffectIndex.Paralyzed) || HasConditionEffect(ConditionEffectIndex.Petrify) || HasConditionEffect(ConditionEffectIndex.Stasis))
            {
                pos.X = X;
                pos.Y = Y;
                return;
            }

            var dx = x - X;
            var dy = y - Y;

            if (dx < COL_SKIP_BOUNDARY && dx > -COL_SKIP_BOUNDARY && dy < COL_SKIP_BOUNDARY && dy > -COL_SKIP_BOUNDARY)
            {
                CalcNewLocation(x, y, pos);
                return;
            }

            var ds = COL_SKIP_BOUNDARY / Math.Max(Math.Abs(dx), Math.Abs(dy));
            var tds = 0f;

            pos.X = X;
            pos.Y = Y;

            var done = false;

            while (!done)
            {
                if (tds + ds >= 1)
                {
                    ds = 1 - tds;
                    done = true;
                }

                CalcNewLocation(pos.X + dx * ds, pos.Y + dy * ds, pos);
                tds += ds;
            }
        }

        public void Expunge() => Dead = true;

        private class FPoint
        {
            public float X;
            public float Y;
        }

        public float AngleTo(Entity host) => MathF.Atan2(host.Y - Y, host.X - X);
        public float AngleTo(ref Position position) => MathF.Atan2(position.Y - Y, position.X - X);
        public float AngleTo(float x, float y) => MathF.Atan2(y - Y, x - X);

        // On stacked floors (World.Levels), what stands on another floor is out of reach: far
        // further than any monster looks or any attack goes, so the nearest-entity searches, the
        // area attacks and every behaviour that measures a distance to an entity pass it by.
        public const float LevelReach = 1.5f;
        private const float OutOfReach = 1e6f;
        private bool OnOtherLevel(Entity host) => host._z - _z > LevelReach || _z - host._z > LevelReach;

        public float SqDistTo(Entity host) => OnOtherLevel(host) ? OutOfReach * OutOfReach : (host.X - X) * (host.X - X) + (host.Y - Y) * (host.Y - Y);
        public float SqDistTo(ref Position position) => (position.X - X) * (position.X - X) + (position.Y - Y) * (position.Y - Y);
        public float SqDistTo(float x, float y) => (x - X) * (x - X) + (y - Y) * (y - Y);

        public float DistTo(Entity host) => OnOtherLevel(host) ? OutOfReach : MathF.Sqrt((host.X - X) * (host.X - X) + (host.Y - Y) * (host.Y - Y));
        public float DistTo(ref Position position) => MathF.Sqrt((position.X - X) * (position.X - X) + (position.Y - Y) * (position.Y - Y));
        public float DistTo(float x, float y) => MathF.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y));

        public Position PointAt(float angle, float radius) => new Position(X + MathF.Cos(angle) * radius, Y + MathF.Sin(angle) * radius);

        protected static float ClampSpeed(float value, float min, float max) => value < min ? min : value > max ? max : value;
        protected float GetSpeedMultiplier(float spd) => HasConditionEffect(ConditionEffectIndex.Slowed) ? spd * 0.5f : HasConditionEffect(ConditionEffectIndex.Speedy) ? spd * 1.5f : HasConditionEffect(ConditionEffectIndex.Swift) ? spd * 1.25f : spd;
    }
}
