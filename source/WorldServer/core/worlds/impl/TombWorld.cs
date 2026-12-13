using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.objects;
using WorldServer.logic.behaviors;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Tomb of the Ancients, laid out anew each visit as Exalted Sanctum lays it out
    /// (Shared.terrain.TombLayout; its realm/worlds/TombAncients.cs, AGPL-3.0, as this repository).
    /// - Players arrive in the gods' hall beside the three statues. Five sarcophagi wait out along
    ///   the branches, each guarded by its priests (it opens once they're dead: BehaviorDb.Tomb.cs).
    /// - Breaking three wakes the gods: Bes, then Geb two seconds later, then Nut. The others can
    ///   still be broken for their loot.
    /// - With the three gods dead the boss anchor gives up its portals (the Realm Portal, and maybe
    ///   the Elder Tomb's) and the Portal of Cowardice goes.
    /// - One visit in two the treasure room is there: its sarcophagus, once hurt, throws out canopic
    ///   jars, each hiding a scarab, and drops treasure.
    /// The Elder Tomb keeps its fixed map and wakes its gods once every sarcophagus is broken.
    /// </summary>
    public sealed class TombWorld : World
    {
        public const string Name = "Tomb of the Ancients";
        public const int WakeAt = 3;
        private static readonly string[] Order = { "Tomb Support", "Tomb Attacker", "Tomb Defender" };
        private static readonly int[] WakeDelay = { 0, 2000, 4000 };

        private TombLayout.Summary _layout;
        private List<TombLayout.Thing> _things;
        private readonly HashSet<int> _treasure = new HashSet<int>();
        private readonly Entity[] _gods = new Entity[3];
        private readonly bool[] _woke = new bool[3];
        private Entity _anchor, _cowardice;
        private int _broken;
        private long _clock, _awokeAt = -1;
        private bool _done;

        public TombWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public TombLayout.Summary Layout => _layout;
        public int Broken => _broken;

        private void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Tomb {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = TombLayout.Generate(seed, out var summary, out var things);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = summary;
                _things = things;
                Log($"seed {seed}, attempt {summary.Attempts}, {summary.Rooms} rooms, {summary.Sarcophagi} sarcophagi, " +
                    $"{(summary.Treasures > 0 ? "a treasure room" : "no treasure room")}, shape {summary.Shape}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Tomb layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void Init()
        {
            base.Init();
            if (_things == null)
                return;
            foreach (var t in _things)
            {
                // our sarcophagi start shut, opened by their priests' deaths; the treasure one too
                var name = t.Name == TombLayout.Sarcophagus ? TombLayout.TreasureSarcophagus : t.Name;
                var e = CreateNewEntity(name, (float)t.X, (float)t.Y);
                if (e == null)
                    continue;
                if (t.Name == TombLayout.TreasureSarcophagus)
                    _treasure.Add(e.Id);
                else if (t.Name == TombLayout.Anchor)
                    _anchor = e;
                else if (t.Name == TombLayout.Cowardice)
                    _cowardice = e;
            }
            _things = null;
        }

        // whether this sarcophagus is the treasure room's (InTombTreasureTransition)
        public bool IsTreasure(Entity host) => _treasure.Contains(host.Id);

        public void SarcophagusBroken(Entity host)
        {
            if (_treasure.Contains(host.Id))
                return;
            _broken++;
            Log($"sarcophagus {_broken} broken at {host.X:0},{host.Y:0}");
            if (_broken >= WakeAt && _awokeAt < 0)
            {
                _awokeAt = _clock;
                foreach (var p in Players.Values)
                    p.SendInfo("The ground shakes: the Ancients wake.");
            }
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            _clock += time.ElapsedMsDelta;
            base.UpdateLogic(ref time);
            if (_awokeAt < 0)
                return;
            for (var i = 0; i < 3; i++)
                if (!_woke[i] && _clock - _awokeAt >= WakeDelay[i])
                    Rise(i);
            if (!_done && _woke.All(w => w) && !Enemies.Values.Any(e => !e.Dead && Array.IndexOf(Order, e.ObjectDesc.IdName) >= 0))
                Finish(ref time);
        }

        private void Rise(int i)
        {
            _woke[i] = true;
            var statue = Enemies.Values.FirstOrDefault(e => e.ObjectDesc.IdName == Order[i] + " Statue" && !e.Dead);
            // already risen by its own behaviour (every sarcophagus broken before three counted)
            var risen = Enemies.Values.FirstOrDefault(e => e.ObjectDesc.IdName == Order[i] && !e.Dead);
            if (risen != null)
            {
                _gods[i] = risen;
                return;
            }
            float x = statue?.X ?? _anchor?.X ?? 0, y = statue?.Y ?? _anchor?.Y ?? 0;
            if (statue != null)
                LeaveWorld(statue);
            _gods[i] = CreateNewEntity(Order[i], x, y);
            Log($"{Order[i]} wakes at {x:0},{y:0}");
        }

        private void Finish(ref TickTime time)
        {
            _done = true;
            if (!FightShots.Gone(_cowardice))
                LeaveWorld(_cowardice);
            if (_anchor is Enemy anchor && !anchor.Dead)
                anchor.Death(ref time);
            Log("the Ancients are down");
        }
    }
}
