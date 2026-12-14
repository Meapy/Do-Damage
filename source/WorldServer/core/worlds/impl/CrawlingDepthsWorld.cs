using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Crawling Depths as Exalted Sanctum remade it (its realm/worlds/CrawlingDepths.cs and
    /// map, AGPL-3.0, as this repository): web-strewn tunnels down to the Son of Arachna's web.
    /// - The map is theirs (Dungeons/The Crawling Depths.jm); its eggs (five colours, each hatching
    ///   its own spiders), spiders, stones, webs and the web gate before the boss stand where
    ///   CrawlingDepthsSpots has them.
    /// - Round the Son of Arachna are her four giant egg sacs, shielded until her fight opens them;
    ///   her web's nine spokes come when she wakes and fire as her phase says (SpokeMode).
    /// - Her death opens a Realm Portal where she stood and takes the spokes away
    ///   (BehaviorDb.CrawlingDepths.cs, CrawlingFights.cs).
    /// </summary>
    public sealed class CrawlingDepthsWorld : World
    {
        public const string Name = "The Crawling Depths";
        public const string Boss = "Son of Arachna";
        public const float BossX = 27.5f, BossY = 51.5f;
        public const float CowardiceX = 62.5f, CowardiceY = 28.5f;

        // the boss's sacs: Speedy while the first lives, Damaging the second, Armored the third;
        // the fourth (blue) opens a second after the rest (their Green is our Yellow)
        public static readonly string[] Sacs =
        {
            "Yellow Son of Arachna Giant Egg Sac", "Red Son of Arachna Giant Egg Sac", "Silver Son of Arachna Giant Egg Sac",
            "Blue Son of Arachna Giant Egg Sac"
        };
        public static readonly float[][] SacSpots =
        {
            new[] { 36.5f, 59.5f }, new[] { 36.5f, 43.5f }, new[] { 18.5f, 43.5f }, new[] { 18.5f, 59.5f }
        };

        public static readonly float[][] SpokeSpots =
        {
            new[] { 19.5f, 37.6f }, new[] { 43.5f, 51.5f }, new[] { 19.5f, 65.4f }, new[] { 35.5f, 37.6f }, new[] { 35.5f, 65.4f },
            new[] { 11.5f, 51.5f }, new[] { 23.5f, 44.6f }, new[] { 35.5f, 51.5f }, new[] { 23.5f, 58.4f }
        };

        public CrawlingDepthsWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        // what the spokes do: 0 nothing yet, then the boss's phase (ArachnaMode)
        public int SpokeMode { get; set; }
        public bool BossDead { get; private set; }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Crawling {Id}] {text}");

        public override void Init()
        {
            base.Init();
            foreach (var e in CrawlingDepthsSpots.Eggs)
            {
                var egg = CreateNewEntity("Crawling Depths Egg Sac", e[0], e[1]);
                if (egg == null)
                    continue;
                egg.Size = (int)e[3];
                if (e[2] > 0)
                    egg.AltTextureIndex = (int)e[2];
            }
            for (var i = 0; i < CrawlingDepthsSpots.SpiderKinds.Length; i++)
                CreateNewEntity(CrawlingDepthsSpots.SpiderKinds[i], CrawlingDepthsSpots.SpiderSpots[i][0], CrawlingDepthsSpots.SpiderSpots[i][1]);
            foreach (var s in CrawlingDepthsSpots.Stones)
                CreateNewEntity("Crawling Spider Stone", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Webs)
                CreateNewEntity("Spider Web", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Skitters)
                CreateNewEntity("Crawling Skitter Spider", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Gate)
                CreateNewEntity("Spider Web Wall", s[0], s[1]);
            for (var i = 0; i < Sacs.Length; i++)
                CreateNewEntity(Sacs[i], SacSpots[i][0], SacSpots[i][1])?.ApplyConditionEffect(ConditionEffectIndex.Invulnerable, -1);
            CreateNewEntity(Boss, BossX, BossY);
            CreateNewEntity("Portal of Cowardice", CowardiceX, CowardiceY);
            Log($"{CrawlingDepthsSpots.Eggs.Length} eggs, {CrawlingDepthsSpots.SpiderKinds.Length} spiders, {CrawlingDepthsSpots.Skitters.Length} skitters");
        }

        public static bool IsSpoke(Entity e) => e.ObjectDesc?.IdName?.StartsWith("Epic Arachna Web Spoke ", StringComparison.Ordinal) == true;

        // her web's spokes, once
        public void SpawnSpokes()
        {
            if (Enemies.Values.Any(IsSpoke))
                return;
            for (var i = 0; i < SpokeSpots.Length; i++)
                CreateNewEntity("Epic Arachna Web Spoke " + (i + 1), SpokeSpots[i][0], SpokeSpots[i][1]);
        }

        public void ArachnaDied(string state = null)
        {
            if (BossDead)
                return;
            BossDead = true;
            // World.BossDied sees it and adds no other
            CreateNewEntity("Realm Portal", BossX, BossY);
            foreach (var s in Enemies.Values.Where(IsSpoke).ToList())
                LeaveWorld(s);
            Log($"the Son of Arachna dies ({state})");
        }
    }
}
