using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Hidden Interregnum: one round room (Exalted Sanctum's map, AGPL-3.0, as this repository) and its
    /// fight, Black Blade Ozuchi, Izel, Pirate Queen Ramm and Nefret, then the Wanderer. The world keeps how far
    /// it has gone; the fight is BehaviorDb.Interregnum.cs and InterregnumFights.cs.
    /// </summary>
    public sealed class InterregnumWorld : World
    {
        public const string Name = "Hidden Interregnum", Boss = "The Wanderer";
        public const float CentreX = 17.5f, CentreY = 17.5f;

        public enum Stage { Waiting, Ozuchi, Izel, RammNefret, Finale, MercsDown, Wanderer, Done }

        public InterregnumWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public Stage Fight { get; private set; }

        /// <summary>Izel under 30% (Ozuchi opens), Nefret under 30% (Ramm opens), and who of the three is under
        /// 5% in their finale (all: Ozuchi opens).</summary>
        public bool IzelDown { get; set; }
        public bool NefretDown { get; set; }
        public HashSet<string> FinaleDown { get; } = new HashSet<string>();

        public override void Init()
        {
            base.Init();
            Interregnum.Switch(CreateNewEntity("Interregnum Gate", CentreX, CentreY), "middle");
        }

        public void Reach(Stage stage)
        {
            if (Fight >= stage)
                return;
            Fight = stage;
            StaticLogger.Instance.Info($"[{IdName} {Id}] {stage}");
        }
    }
}
