using Shared;
using Shared.database.character;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.logic
{
    public class FameCounter
    {
        public Player Host;
        private int elapsed = 0;

        public FameCounter(Player player)
        {
            Host = player;
            Stats = FameStats.Read(player.Client.Character.FameStats);
            ClassStats = new DbClassStats(player.Client.Account);
        }

        public DbClassStats ClassStats { get; private set; }
        public FameStats Stats { get; private set; }

        // A dungeon cleared (QuestTracker.DungeonCleared): every one counts for the records'
        // Dungeons, an Elder one for Elder Delver, and the classic ten (counted) and the ones the
        // Tunnel Rat-like bonuses ask for (kept once: FameStats.MarkCleared) for those.
        public void CompleteDungeon(string name)
        {
            if (!Host.Earns)
                return;
            Stats.DungeonsCompleted++;
            if (name.Contains("Elder"))
                Stats.ElderDungeonsCompleted++;
            Stats.MarkCleared(name);
            switch (name)
            {
                case "Pirate Cave":
                case "PirateCave":
                    Stats.PirateCavesCompleted++;
                    break;

                case "Undead Lair":
                    Stats.UndeadLairsCompleted++;
                    break;

                case "Abyss":
                case "Abyss of Demons":
                    Stats.AbyssOfDemonsCompleted++;
                    break;

                case "Snake Pit":
                    Stats.SnakePitsCompleted++;
                    break;

                case "Spider Den":
                    Stats.SpiderDensCompleted++;
                    break;

                case "Sprite World":
                    Stats.SpriteWorldsCompleted++;
                    break;

                case "Tomb":
                case "Tomb of the Ancients":
                    Stats.TombsCompleted++;
                    break;

                case "OceanTrench":
                case "Ocean Trench":
                    Stats.TrenchesCompleted++;
                    break;

                case "Forbidden Jungle":
                    Stats.JunglesCompleted++;
                    break;

                case "Manor of the Immortals":
                    Stats.ManorsCompleted++;
                    break;
            }
        }

        // An Oryx chain completed: Oryx the Ascended God fell with the player in his Elysium (World.BossDied).
        public void CompleteChain()
        {
            if (Host.Earns)
                Stats.ChainsCompleted++;
        }

        // A realm event's boss defeated near the player, as the quests count it (DamageCounter.Death).
        public void EventBossHelped()
        {
            if (Host.Earns)
                Stats.EventBossesHelped++;
        }

        public void DrinkPot(int count = 1)
        {
            Stats.PotionsDrunk += count;
            WorldServer.core.WeeklyStats.Count(Host, Shared.database.leaderboard.DbWeeklyStats.Potions, count);
        }

        public void Hit()
        {
            if (Host.Earns)
                Stats.ShotsThatDamage++;
        }

        public void Killed(Enemy enemy, bool killer)
        {
            // (a cube's death only ever costs a bonus, so it always counts)
            if (killer && enemy.ObjectDesc.Cube)
                Stats.CubeKills++;
            if (!Host.Earns)
                return;
            if (enemy.ObjectDesc.God)
                Stats.GodAssists++;
            else
                Stats.MonsterAssists++;
            if (Host.Quest == enemy)
                Stats.QuestsCompleted++;
            if (killer)
            {
                if (enemy.ObjectDesc.God)
                    Stats.GodKills++;
                else
                    Stats.MonsterKills++;

                if (enemy.ObjectDesc.Oryx)
                    Stats.OryxKills++;
            }
        }

        public void LevelUpAssist(int count)
        {
            if (Host.Earns)
                Stats.LevelUpAssists += count;
        }

        public void Shoot()
        {
            if (Host.Earns)
                Stats.Shots++;
        }

        public void Teleport() => Stats.Teleports++;

        public void Tick(TickTime time)
        {
            if (Host.World.Id == -2)
                return;

            elapsed += time.ElapsedMsDelta;

            if (elapsed > 60000)
            {
                elapsed -= 60000;
                Stats.MinutesActive++;
            }
        }

        public void TileSent(int num)
        {
            if (Host.Earns)
                Stats.TilesUncovered += num;
        }

        public void UseAbility() => Stats.SpecialAbilityUses++;
    }
}
