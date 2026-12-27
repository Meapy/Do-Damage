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
    /// The Mad Lab, laid out anew each visit as Exalted Sanctum lays it out
    /// (Shared.terrain.MadLabLayout; its realm/worlds/MadLab.cs, AGPL-3.0, as this repository).
    /// Dr Terrible's death opens a Realm Portal and lets out the Horrific Creation in the room behind
    /// his, past a secret wall that opens once every Tesla Coil in the lab is broken
    /// (BehaviorDb.Lab.cs, LabFights.cs). The Elder Mad Lab is laid out the same way, of the Elder
    /// lab's grounds, walls and monsters, lit by work lamps.
    /// </summary>
    public sealed class MadLabWorld : World
    {
        public const string Name = "Mad Lab", ElderName = "Elder Mad Lab";

        public bool Elder { get; }
        public string Coil => Own(MadLabLayout.Coil);
        public string Creation => Own("Horrific Creation");

        private MadLabLayout.Summary _layout;
        private int _dx, _dy;

        public MadLabWorld(GameServer gameServer, int id, WorldResource resource, World parent)
            : base(gameServer, id, resource, parent)
        {
            Elder = resource.IdName == ElderName;
        }

        // this lab's version of one of its monsters
        private string Own(string name) => Elder ? "Elder " + name : name;

        public bool DrTerribleDead { get; private set; }
        public bool DoorOpen { get; private set; }
        public bool CreationDead { get; private set; }

        public void Log(string text) => WorldServer.utils.StaticLogger.Instance.Info($"[Lab {Id}] {text}");

        // a square of the layout, in the world
        private (float X, float Y) At(int x, int y) => (x - _dx + 0.5f, y - _dy + 0.5f);

        // a new layout; the fixed map (a sample of one) only should it fail
        public override bool LoadMapFromData(WorldResource worldResource)
        {
            try
            {
                var seed = Random.Shared.Next();
                var grid = MadLabLayout.Generate(seed, out var s);
                if (Elder)
                    MadLabLayout.ToElder(GameServer.Resources.GameData, grid);
                var tiles = RoomLayouts.ToTiles(GameServer.Resources.GameData, grid, out _dx, out _dy);
                FromWorldMap(new MemoryStream(WorldMapExporter.Export(tiles)));
                _layout = s;
                var (bx, by) = At(s.BossX, s.BossY);
                Log($"seed {seed}, attempt {s.Attempt}, {s.Rooms} rooms ({s.RouteRooms} on the way), {s.Coils} Tesla Coils, " +
                    $"{s.Enemies} monsters, {s.ClosedRooms} rooms walled off; Dr Terrible at {bx},{by}");
                return true;
            }
            catch (Exception e)
            {
                WorldServer.utils.StaticLogger.Instance.Error($"{IdName} layout failed, using the fixed map: {e}");
                return base.LoadMapFromData(worldResource);
            }
        }

        private List<Enemy> Coils(Entity but = null) =>
            Enemies.Values.Where(e => e != but && !FightShots.Gone(e) && e.ObjectDesc.IdName == Coil).ToList();

        private Entity Find(string name) =>
            Enemies.Values.FirstOrDefault(e => !FightShots.Gone(e) && e.ObjectDesc.IdName == name);

        private Entity Add(string name, float x, float y)
        {
            var e = Entity.Resolve(GameServer, name);
            if (e == null)
                return null;
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public void DrTerribleDied(Entity host)
        {
            if (DrTerribleDead || _layout == null)
                return;
            DrTerribleDead = true;
            var (bx, by) = At(_layout.BossX, _layout.BossY);
            Add("Realm Portal", bx, by + 2);
            var (cx, cy) = At(_layout.CreationX, _layout.CreationY);
            var creation = Add(Creation, cx, cy);
            if (creation != null)
                FightShots.Say(creation, "WHO KILL MASTER? RAHHHH!");
            var left = Coils().Count;
            Log($"Dr Terrible dies; {left} Tesla Coils still stand");
            if (left == 0)
                OpenDoor();
            else
                Announce(left);
        }

        public void CoilDied(Entity coil)
        {
            if (!DrTerribleDead || DoorOpen)
                return;
            var left = Coils(coil).Count;
            Log($"a Tesla Coil breaks, {left} left");
            if (left == 0)
                OpenDoor();
            else if (left <= 3 || left % 5 == 0)
                Announce(left);
        }

        // the Creation calls out how many coils hold its door
        private void Announce(int left)
        {
            var creation = Find(Creation);
            if (creation != null)
                FightShots.Say(creation, left == 1 ? "One coil hold me door! Break it, little people!" : $"{left} coils hold me door! Break them, little people!");
        }

        private void OpenDoor()
        {
            if (DoorOpen)
                return;
            DoorOpen = true;
            var creation = Find(Creation);
            if (creation != null)
                FightShots.Say(creation, "Me door is open. Come let me crush you!");
            foreach (var w in _layout.SecretWalls)
            {
                var (x, y) = At(w[0], w[1]);
                if (!Map.Contains((int)x, (int)y))
                    continue;
                var tile = Map[(int)x, (int)y];
                if (tile.ObjType == 0)
                    continue;
                tile.ObjType = 0;
                tile.ObjDesc = null;
                tile.UpdateCount++;
            }
            foreach (var p in Players.Values)
                p.UpdateTiles();
            Log("the Horrific Creation's door opens");
        }

        public void CreationDied(Entity host)
        {
            if (CreationDead)
                return;
            CreationDead = true;
            // World.BossDied sees it and adds no other
            Add("Realm Portal", host.X, host.Y);
            Log("the Horrific Creation dies");
        }
    }
}
