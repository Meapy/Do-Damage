using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shared.resources;
using Shared.terrain;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds.impl
{
    /// <summary>
    /// The Cursed Library, as Exalted Sanctum runs it (its realm/worlds/CursedLibrary.cs, AGPL-3.0,
    /// as this repository). Laid out anew each visit (Shared.terrain.LibraryLayout); the fights are
    /// BehaviorDb.CursedLibrary.cs and logic/behaviors/LibraryFights.cs.
    /// - The rooms at the ends of the four branches hold corrupted switches, which a player
    ///   presses by standing on one.
    /// - Avalon the Archivist's death opens a Realm Portal where she sat and marks the switches not
    ///   yet pressed. With her dead and every switch pressed, the Realm Eye, held behind the spawn
    ///   room's secret wall, calls everyone back: the wall burns away and the Corruption Phantom rises.
    /// - The Phantom's death frees the Eye, which thanks you and leaves a Realm Portal; the Portal of
    ///   Cowardice turns into one too.
    /// </summary>
    public sealed class CursedLibraryWorld : World
    {
        public const string Name = "Cursed Library";
        public const string Avalon = "Library Avalon the Archivist", Phantom = "Library Corruption Phantom";
        public const int PressRangeTiles = 1, PhantomAfterMs = 9700;

        private sealed class Plate
        {
            public Entity Switch, Trigger, Revealer;
            public bool Pressed;
            public long PressedAt;
        }

        private readonly List<Plate> _plates = new List<Plate>();
        private LibraryLayout.Summary _layout;
        private Entity _corruptEye, _eye, _tome;
        private bool _avalonDead, _opened, _phantomDead;
        private float _tomeX, _tomeY;
        private int _tomeMs = -1;
        private long _clock;

        public CursedLibraryWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
        }

        public LibraryLayout.Summary Layout => _layout;
        public int Pressed => _plates.Count(p => p.Pressed);
        public int Plates => _plates.Count;

        private void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Cursed Library {Id}] {text}");

        // a new layout; the fixed map only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = LibraryLayout.Generate(seed, out var summary);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, crop: false);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = summary;
                Log($"seed {seed}, attempt {summary.Attempt}, {summary.Rooms.Count} rooms, {summary.Switches.Count} switches");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"Cursed Library layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        public override void Init()
        {
            base.Init();
            if (_layout == null)
                return;
            // (the map's objects join at the first tick: until then they wait in PendingEntities)
            foreach (var e in PendingEntities.Concat(Enemies.Values).Where(e => e.ObjectDesc.IdName == LibraryLayout.Switch).Distinct().ToList())
            {
                var trigger = CreateNewEntity("Library Corruption Trigger", e.X, e.Y);
                if (trigger != null)
                    trigger.AltTextureIndex = 1;
                _plates.Add(new Plate { Switch = e, Trigger = trigger });
            }
            _corruptEye = CreateNewEntity("Library RealmEye Corrupt", _layout.EyeX + 0.5f, _layout.EyeY + 0.5f);
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            _clock += time.ElapsedMsDelta;
            StepPlates();
            base.UpdateLogic(ref time);
            if (_tomeMs >= 0)
                StepTome(time.ElapsedMsDelta);
        }

        // ---- the switches ----------------------------------------------------------------------------

        private void StepPlates()
        {
            if (_plates.Count == 0)
                return;
            var t = _clock % 1200;
            var loop = t < 200 ? 2 : t < 600 ? 4 : t < 800 ? 2 : 3;
            foreach (var p in _plates)
            {
                if (p.Pressed)
                    StepPress(p);
                if (p.Pressed || FightShots.Gone(p.Switch))
                    continue;
                p.Switch.AltTextureIndex = loop;
                if (Players.Values.Any(pl => !pl.Dead && !pl.HasConditionEffect(ConditionEffectIndex.Invisible) && pl.DistTo(p.Switch) <= PressRangeTiles))
                    Press(p);
            }
        }

        private void Press(Plate p)
        {
            p.Pressed = true;
            p.PressedAt = _clock;
            if (!FightShots.Gone(p.Revealer))
                LeaveWorld(p.Revealer);
            Log($"a switch pressed ({Pressed} of {Plates})");
            Announce($"A corrupted switch gives way. ({Pressed} of {Plates})");
            TryOpen();
        }

        private void StepPress(Plate p)
        {
            var since = _clock - p.PressedAt;
            if (FightShots.Gone(p.Switch))
                return;
            if (since >= 1600) p.Switch.AltTextureIndex = 1;
            else if (since >= 200) p.Switch.AltTextureIndex = 5;
            if (since >= 400 && !FightShots.Gone(p.Trigger))
                LeaveWorld(p.Trigger);
        }

        private void Announce(string text)
        {
            foreach (var p in Players.Values)
                p.SendInfo(text);
        }

        // ---- the bosses ------------------------------------------------------------------------------

        public void Died(Entity host)
        {
            switch (host.ObjectDesc.IdName)
            {
                case Avalon:
                    AvalonDied(host);
                    break;
                case Phantom:
                    PhantomDied(host.X, host.Y);
                    break;
            }
        }

        private void AvalonDied(Entity host)
        {
            if (_avalonDead || _layout == null)
                return;
            _avalonDead = true;
            CreateNewEntity("Realm Portal", host.X, host.Y);
            foreach (var p in _plates.Where(p => !p.Pressed && !FightShots.Gone(p.Switch)))
                p.Revealer = CreateNewEntity("Library Switch Revealer", p.Switch.X, p.Switch.Y);
            var left = _plates.Count(p => !p.Pressed);
            if (left > 0)
                Announce(left == 1 ? "One corrupted switch is left unpressed somewhere in the library." :
                    $"{left} corrupted switches are left unpressed somewhere in the library.");
            Log("Avalon died");
            TryOpen();
        }

        private void TryOpen()
        {
            if (_opened || !_avalonDead || _plates.Any(p => !p.Pressed))
                return;
            _opened = true;
            Log("every switch pressed: the secret wall opens");
            StartNewTimer(1000, (w, t) =>
                Say(_corruptEye, "Heroes... I implore you, make your way back to the entrance. The root of this curse has me captive...", true));
            StartNewTimer(PhantomAfterMs, (w, t) =>
            {
                CreateNewEntity(Phantom, _layout.EyeX + 0.5f, _layout.EyeY + 0.5f);
                Map.ClearObject(_layout.SecretX, _layout.SecretY);
                foreach (var p in Players.Values)
                    p.UpdateTiles();
            });
        }

        public void Plead()
        {
            if (!FightShots.Gone(_corruptEye))
                Say(_corruptEye, "Please, put an end to this blight...", false);
        }

        private void PhantomDied(float x, float y)
        {
            if (_phantomDead || _layout == null)
                return;
            _phantomDead = true;
            Log("the Phantom died: the eye is freed");
            float ex = _layout.EyeX + 0.5f, ey = _layout.EyeY + 0.5f;
            if (!FightShots.Gone(_corruptEye))
                FightShots.Flash(_corruptEye, 0xFF000000, 0.2f, 10);
            StartNewTimer(1400, (w, t) =>
            {
                _tome = CreateNewEntity("Library Tome of Knowledge", x, y);
                for (var i = 1; i <= 8; i++)
                {
                    var look = i;
                    StartNewTimer(6900 + 200 * (i - 1), (w2, t2) => { if (!FightShots.Gone(_tome)) _tome.AltTextureIndex = look; });
                }
                StartNewTimer(8700, (w2, t2) => { if (!FightShots.Gone(_tome)) _tome.AltTextureIndex = 7; });
                StartNewTimer(8900, (w2, t2) => { _tomeX = ex; _tomeY = ey; _tomeMs = 0; });
            });
            StartNewTimer(1800, (w, t) =>
            {
                var circle = CreateNewEntity("Library Purification Circle", ex, ey);
                var at = new Position(ex, ey);
                BroadcastIfVisible(new AoeMessage(at, 3, 0, 0, 0, _corruptEye?.ObjectType ?? 0, new ARGB(0xFFFFFFFF)), ref at);
                StartNewTimer(3200, (w2, t2) => { if (!FightShots.Gone(circle)) LeaveWorld(circle); });
            });
            StartNewTimer(2000, (w, t) => _eye = CreateNewEntity("Library RealmEye", ex, ey));
            StartNewTimer(2200, (w, t) => { if (!FightShots.Gone(_corruptEye)) LeaveWorld(_corruptEye); });
            StartNewTimer(2800, (w, t) => Say(_eye, "Thank you for freeing me, mortals. I am the Eye of the Realm, a watcher since ancient times. " +
                                                    "These cursed texts must never leave the library.", false));
            StartNewTimer(9800, (w, t) => Say(_eye, "Ahem... I must thank you once more, adventurers. We shall surely meet again!", false));
            StartNewTimer(12000, (w, t) => EyeLeaves());
            // the Portal of Cowardice becomes a way to the realm
            StartNewTimer(30000, (w, t) =>
            {
                foreach (var c in StaticObjects.Values.Concat<Entity>(Portals.Values).Where(e => e.ObjectDesc.IdName == LibraryLayout.Cowardice).ToList())
                {
                    float px = c.X, py = c.Y;
                    LeaveWorld(c);
                    CreateNewEntity("Realm Portal", px, py);
                }
            });
        }

        private void EyeLeaves()
        {
            if (FightShots.Gone(_eye))
                return;
            float ex = _eye.X, ey = _eye.Y;
            var beam = CreateNewEntity("Library Sky Beam", ex, ey);
            for (var k = 0; k < 13; k++)
            {
                var size = 100 - 7 * (k + 1);
                StartNewTimer(2430 + 200 * k, (w, t) => { if (!FightShots.Gone(_eye)) _eye.Size = size; });
            }
            StartNewTimer(4850, (w, t) => CreateNewEntity("Realm Portal", ex, ey));
            StartNewTimer(5250, (w, t) => { if (!FightShots.Gone(_eye)) LeaveWorld(_eye); });
            StartNewTimer(5450, (w, t) => { if (!FightShots.Gone(beam)) LeaveWorld(beam); });
        }

        // the Tome of Knowledge, once open, drifts round the Eye's place
        private const double TomeRadius = 2.5, TomeStep = 0.81, TomeInward = 0.72;

        private void StepTome(int dtMs)
        {
            if (FightShots.Gone(_tome))
            {
                _tomeMs = -1;
                return;
            }
            var k = dtMs / 200.0;
            double dx = _tome.X - _tomeX, dy = _tome.Y - _tomeY, r = Math.Sqrt(dx * dx + dy * dy), a = Math.Atan2(dy, dx);
            var dr = Math.Max(-TomeInward * k, Math.Min(TomeInward * k, r - TomeRadius));
            var along = Math.Sqrt(Math.Max(0, TomeStep * k * TomeStep * k - dr * dr));
            r -= dr;
            a += along / Math.Max(r, 0.5);
            _tome.Move(_tomeX + (float)(Math.Cos(a) * r), _tomeY + (float)(Math.Sin(a) * r));
            var phase = _tomeMs % 1200;
            _tome.AltTextureIndex = phase < 400 ? 6 : phase < 600 ? 7 : phase < 1000 ? 8 : 7;
            _tomeMs += dtMs;
        }

        private void Say(Entity speaker, string text, bool everyone)
        {
            if (FightShots.Gone(speaker))
                return;
            var message = new Text
            {
                Name = "#" + (speaker.ObjectDesc.DisplayId ?? speaker.ObjectDesc.IdName),
                ObjectId = speaker.Id,
                NumStars = -1,
                BubbleTime = 5,
                Recipient = "",
                Txt = text
            };
            foreach (var p in Players.Values)
                if (everyone || p.DistTo(speaker) < 20)
                    p.Client.SendPacket(message);
        }
    }
}
