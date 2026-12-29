using System;
using System.Collections.Generic;
using System.Linq;
using Shared.quests;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.objects.inventory;
using WorldServer.core.quests;
using WorldServer.core.resurrection;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.utils;
using Place = WorldServer.core.adventurers.GuideRules.Place;

namespace WorldServer.core.adventurers
{
    // Steps 7 to 9: a Sprite World and an Elder Sprite World of the player's own (World.OwnedBy:
    // nobody else gets in, so none of this help reaches another's fight or loot), Morrow's relic and
    // Dorrin's potion, and there Oda's mending, no dying, and the Company beside them against the
    // raised Limon. And what they ask of a guide (/guide), and the rescues.
    public sealed partial class Guides
    {
        public const string Relic = "Morrow's Relic", Potion = "Dorrin's Potion of Max Defense";
        public const string SpriteWorld = "Sprite World", ElderWorld = "Elder Sprite World";
        private const string Limon = "Limon the Sprite God", ElderLimon = "Elder Limon the Sprite God";

        private float _healIn;
        private readonly float[] _shoutIn = new float[2];       // Bram's shield, Dorrin's shout
        private bool _laidOut;
        private bool _undied;       // told they can't die here

        // the raised Limon, in the player's own dungeon
        private Enemy Raised => Where == Place.Elder ? World.EmpoweredBosses.FirstOrDefault(b => !b.Dead && b.World == World) : null;

        // he's up, or the relic is raising him: the whole Company is there for it, even for someone who
        // sent their guide away
        private bool Raising => Where == Place.Elder && _player.GameServer.Company.On && Step?.Id == "raise"
            && (Raised != null || World.StaticObjects.Values.Any(o => o is BossRemains { Rising: true }));

        private static bool Alive(World w, string boss) => w.Enemies.Values.Any(e => !e.Dead && e.ObjectDesc.IdName == boss);

        // whether a world still has in it what a step asks for
        private static bool Undone(World w, string step) => step switch
        {
            "sprite" => Alive(w, Limon),
            "elder" => Alive(w, ElderLimon),
            _ => w.StaticObjects.Values.Any(o => o is BossRemains) || w.EmpoweredBosses.Any(b => !b.Dead && b.World == w) || Alive(w, ElderLimon),
        };

        // Oda mends them, and someone who comes back to raise Limon finds him already down.
        private void TickElderWorld(float dt, QuestDef step)
        {
            _healIn -= dt;
            var raised = Raised != null;
            if (raised)
                Shout(dt);
            if (_healIn <= 0 && !_player.IsHardMode && !_player.Dead && _player.Health < _player.Stats[0]
                && !_player.HasConditionEffect(ConditionEffectIndex.Sick)
                && _with.FirstOrDefault(c => c.Who == Company.Oda && c.World == World) is { } oda && oda.DistTo(_player) < GuideRules.HealReach(raised))
            {
                _healIn = GuideRules.HealEveryS(raised);
                Player.ActivateHealHp(_player, GuideRules.Heals(_player.Stats[0], raised));
                if (raised)
                    oda.Ring(0xFFFFFFFF, 4);
            }
            if (step?.Id != "raise" || _here < 1 || _laidOut)
                return;
            _laidOut = true;
            if (Raised == null && World.Enemies.Values.FirstOrDefault(e => e.ObjectDesc.IdName == ElderLimon && !e.Dead) is { } elder)
            {
                BossResurrection.LeaveRemains(World, elder, elder.X, elder.Y);
                World.LeaveWorld(elder);
            }
        }

        // against the raised Limon Bram's shield and Dorrin's shout never run out
        private void Shout(float dt)
        {
            for (var i = 0; i < _shoutIn.Length; i++)
            {
                _shoutIn[i] -= dt;
                var who = i == 0 ? Company.Bram : Company.Dorrin;
                if (_shoutIn[i] > 0 || _player.IsHardMode || _player.Dead || _with.FirstOrDefault(c => c.Who == who && c.World == World) is not { } c)
                    continue;
                _shoutIn[i] = GuideRules.ShoutEveryS;
                c.Ring(i == 0 ? 0xFF6FA8FF : 0xFFFF5030, 4);
                _player.ApplyConditionEffect(i == 0 ? ConditionEffectIndex.Armored : ConditionEffectIndex.Berserk, GuideRules.ShoutMs);
            }
        }

        // the soul or sprite nearest the player
        private Enemy Threat(Enemy boss)
        {
            Enemy best = null;
            var reach = GuideRules.GuardReach;
            foreach (var e in World.EnemiesCollision.HitTest(_player.X, _player.Y, reach))
                if (e is Enemy foe && foe != boss && !foe.Dead && foe.ObjectDesc.Enemy && !foe.ObjectDesc.Invincible && !foe.ObjectDesc.Quest
                    && !foe.HasConditionEffect(ConditionEffectIndex.Invincible) && !foe.HasConditionEffect(ConditionEffectIndex.Invulnerable)
                    && GuideRules.Guarded(foe.MaxHealth, boss.MaxHealth) && (float)foe.DistTo(_player) is var d && d < reach)
                    (best, reach) = (foe, d);
            return best;
        }

        private void Fight(Companion c, Enemy boss, float dt)
        {
            c.Path.Clear();
            if (GuideRules.Guards(c.Who) && Threat(boss) is { } threat)
            {
                Engage(c, threat, dt);
                if (c.HitIn > 0 || c.DistTo(threat) > 11)
                    return;
                c.HitIn = GuideRules.RaisedEveryS;
                if (!_player.IsHardMode)
                    threat.Strike(ref _time, GuideRules.GuardHit(threat.MaxHealth));
                return;
            }
            Engage(c, boss, dt);
            if (c.HitIn > 0 || c.DistTo(boss) > 11)
                return;
            c.HitIn = GuideRules.RaisedEveryS;
            // (a kill no player had a hand in counts for nobody, but this one is the player's step)
            if (!_player.IsHardMode && boss.Strike(ref _time, GuideRules.RaisedHit(boss.MaxHealth)) && boss.GivesNoXp)
                Quests.Event(QuestTracker.KillEvent(boss));
        }

        // round it at its weapon's reach, shooting
        private void Engage(Companion c, Enemy boss, float dt)
        {
            if (!c.Circle(_paths, boss, Company.Range(c.Who) + 1.5f, Company.Speed(c.Who) * 2 * dt, ref c.Turn) && c.DistTo(boss) > 14)
                Rejoin(c, GuideRules.Beside);
            c.ShotIn -= dt;
            c.HitIn -= dt;
            if (c.DistTo(boss) > 11)
                return;
            if (c.ShotIn <= 0)
            {
                c.ShotIn = Company.Cadence(c.Who);
                c.Shoot(MathF.Atan2(boss.Y - c.Y, boss.X - c.X));
            }
        }

        // ---- what the player asks of them (/guide)

        /// <summary>/guide talk: what the guide is there for, or its line again.</summary>
        public void Ask(TickTime time)
        {
            if (Step is not { } step)
            {
                _player.SendInfo("You've done your First Steps.");
                return;
            }
            var c = Lead;
            switch (step.Id)
            {
                case "gear":
                case "sprite" or "elder" or "raise" when !Going:
                    Go(time);
                    return;
                case "lantern":
                    if (Where != Place.Nexus)
                        _player.SendInfo("The Lantern Company is in the Nexus: go back there to talk to them.");
                    else if (c != null && c.DistTo(_player) > 12)
                        _player.SendInfo("Go nearer to Tilly.");
                    else
                        Quests.Talked(Company.Names[Company.Tilly]);
                    return;
            }
            if (c == null)
            {
                if (!Knows)
                    _player.SendInfo($"First Steps: {step.Describe()}");
                return;
            }
            _said = true;
            _quiet = 0;
            Open(c, step);
        }

        // in the player's own world for the step, with something of it still to do
        private bool Going => Step is { } step && Where == (step.Id == "sprite" ? Place.Sprites : Place.Elder) && Undone(World, step.Id);

        /// <summary>/guide go, and the box's button: where the step is done.</summary>
        public void Go(TickTime time)
        {
            if (Step is not { } step)
            {
                _player.SendInfo("You've done your First Steps.");
                return;
            }
            var says = step.Id switch
            {
                "gear" => Where == Place.Nexus ? "/gear" : "/nexus",
                "level10" or "level20" => "/realm",
                "nexus" => "/nexus",
                "vault" => "/vault",
                "gods" => "/godlands",
                "lantern" => Where == Place.Nexus ? "/guide talk" : "/nexus",
                _ => null,
            };
            if (says != null)
            {
                _player.GameServer.CommandManager.Execute(_player, time, says);
                return;
            }
            if (Going)
                return;
            if (_player.Level < step.Level)
            {
                _player.SendInfo($"Reach level {step.Level} first: Limon only fights grown-ups.");
                return;
            }
            if (Where == Place.Elsewhere)
            {
                _player.SendInfo("Go back to the Nexus first.");
                return;
            }
            var name = step.Id == "sprite" ? SpriteWorld : ElderWorld;
            if (step.Id != "sprite" && !Equip())
                return;
            // the one they left, with everything as it was, if it's still there
            var (from, player, id) = (World, _player, _player.AccountId);
            var manager = player.GameServer.WorldManager;
            if (manager.GetWorlds().FirstOrDefault(w => w.OwnedBy == id && w.IdName == name && w != from && !w.Deleted && Undone(w, step.Id)) is { } old)
            {
                player.Reconnect(old);
                return;
            }
            manager.CreateNewWorldAsync(name, from, world =>
            {
                if (world == null)
                {
                    player.SendError("The way there is shut for now: try again in a moment.");
                    return;
                }
                world.OwnedBy = id;
                if (player.World == from && player.Client != null)
                    player.Reconnect(world);
            });
        }

        // Morrow's relic, and another potion for a character that never had one (after a death).
        private bool Equip()
        {
            var data = _player.GameServer.Resources.GameData;
            var state = State;
            var give = new List<string>();
            if (!Holds(Relic))
                give.Add(Relic);
            var full = _player.Stats.Base[3] >= data.Classes[_player.ObjectType].Stats[3].MaxValue;
            var potion = state.Kits < GuideRules.MostKits && state.KitChar != _player.Client.Character.CharId && !Holds(Potion) && !full;
            if (potion)
                give.Add(Potion);
            if (FreeSlots().Count() < give.Count)
            {
                _player.SendError($"Make room in your inventory first: Morrow has {(give.Count == 1 ? "something" : "two things")} for you.");
                return false;
            }
            foreach (var id in give)
                Hand(data.IdToObjectType[id]);
            if (potion)
                state.Kits++;
            if (give.Count > 0)
                Quests.Changed();
            return true;
        }

        private bool Holds(string item)
        {
            for (var i = 0; i < _player.Inventory.Length; i++)
                if (_player.Inventory[i]?.ObjectId == item)
                    return true;
            return false;
        }

        private IEnumerable<int> FreeSlots()
        {
            var first = InventoryConstants.NUM_EQUIPMENT_SLOTS;
            var last = _player.HasBackpack ? InventoryConstants.SWAP_FIRST : first + InventoryConstants.NUM_INVENTORY_SLOTS;
            return Enumerable.Range(first, last - first).Where(s => _player.Inventory[s] == null);
        }

        /// <summary>A gift that can't be passed on, straight into the inventory; false with no room for it.</summary>
        public bool Hand(ushort type)
        {
            var free = FreeSlots().ToList();
            if (free.Count == 0 || !_player.GameServer.Resources.GameData.Items.TryGetValue(type, out var item))
                return false;
            _player.Inventory[free[0]] = item;
            if (item.ObjectId == Potion && State is { } state)
                state.KitChar = _player.Client.Character.CharId;
            _player.SendInfo($"Now in your inventory: {item.DisplayName}.");
            return true;
        }

        public void SendAway(bool away)
        {
            if (Step == null)
            {
                _player.SendInfo("You've done your First Steps.");
                return;
            }
            State.Off = away;
            Quests.Changed();
            _said = false;
            _reminders = 0;
            _attendIn = 0;
            _player.SendInfo(away
                ? "Your guide leaves you to it. Your First Steps and their rewards go on: the quest log has them, and /guide on brings a guide back."
                : _player.GameServer.Company.On ? "Your guide is on the way." : "The guides are away for now; your First Steps go on without them.");
        }

        // ---- death

        /// <summary>
        /// Whether a blow that would kill them leaves them at full health instead (Player.Death): in
        /// the Elder Sprite World of their own, as often as it takes, guide or no guide.
        /// </summary>
        public bool Undying(string killer)
        {
            if (!GuideRules.Undying(Where, _player.IsHardMode))
                return false;
            if (!_undied)
                _player.SendInfo($"{killer} would have killed you there, but nobody dies in their own Elder Sprite World: you're back at full health. Fight on!");
            _undied = true;
            StaticLogger.Instance.Info($"First Steps: {_player.Name} was healed instead of killed by {killer} in {World.IdName}");
            return true;
        }

        /// <summary>
        /// Whether the Company saves them from a blow that would kill them (Player.Death, ahead of
        /// anything they carry that would): once in the realm, once from the Sprite World on. Written
        /// down first, so it's never had twice.
        /// </summary>
        public bool Rescue(string killer)
        {
            if (State == null || Step is not { } step || World == null)
                return false;
            var kind = GuideRules.Rescue(step.Id, Where, _player.IsHardMode, State.Rescues);
            if (kind == null)
                return false;
            State.Rescues.Add(kind);
            State.Say = "rescue";
            Quests.Changed();
            Quests.Save();
            _player.SendInfo($"{killer} would have killed you there: the Lantern Company carried you out, just this once. Next time go back to the Nexus sooner, as death is for good.");
            StaticLogger.Instance.Info($"First Steps: {_player.Name} was saved from {killer} in {World.IdName} ({kind})");
            return true;
        }

        /// <summary>A character's first moments in a world: Morrow has a word for one after a death.</summary>
        public void Arrived()
        {
            if (State is not { } state || Step == null)
                return;
            var id = _player.Client.Character.CharId;
            if (state.LastChar == id)
                return;
            var died = state.LastChar >= 0 && _player.GameServer.Database.GetDeadCharacters(_player.Client.Account).Contains(state.LastChar);
            if (state.FirstChar < 0)
                state.FirstChar = id;
            state.LastChar = id;
            if (died)
                state.Say = "death";
            Quests.Changed();
        }

        /// <summary>The first character's experience counts double on the way to level 20 (steps 2 and 3).</summary>
        public bool DoubleXp => _player.Level < 20 && Step?.Id is ("gear" or "level10" or "level20") && State.FirstChar == _player.Client?.Character?.CharId;

        /// <summary>Monsters take longer to notice them as they arrive in the realm.</summary>
        public bool Covered => World is RealmWorld && !_player.IsHardMode && Step?.Id is ("gear" or "level10" or "level20");
    }
}
