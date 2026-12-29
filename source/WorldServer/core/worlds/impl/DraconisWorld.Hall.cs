using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.logic;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.core.worlds.impl
{
    // The Altar's hall: the welcome, the choice by hitting a statue, the Teleporters and Death Statues, the souls that hold
    // each dragon's loot, the order the dragons die in, and the Wyvern's stage.
    public partial class DraconisWorld
    {
        internal static DragonInfo DragonOf(LodDragon d) { return Of(d); }

        // ---- the order

        /// <summary>The dragons dead so far, in the order they died.</summary>
        internal readonly List<LodDragon> Killed = new List<LodDragon>();

        internal LodDragon? KilledAt(int position)
        {
            return position >= 1 && position <= Killed.Count ? Killed[position - 1] : (LodDragon?)null;
        }

        internal LodDragon? First { get { return KilledAt(1); } }
        internal LodDragon? Second { get { return KilledAt(2); } }
        internal LodDragon? Third { get { return KilledAt(3); } }
        internal LodDragon? Fourth { get { return KilledAt(4); } }

        /// <summary>The dragon chosen and not yet dead.</summary>
        internal LodDragon? Fighting { get; private set; }

        internal bool Dead(LodDragon d) { return Killed.Contains(d); }

        /// <summary>1 to 4: where this dragon's fight stands in the order (its soul's number).</summary>
        internal int PositionOf(LodDragon d)
        {
            int i = Killed.IndexOf(d);
            return i >= 0 ? i + 1 : Killed.Count + 1;
        }

        // ---- the world's clock and the jobs on it

        internal double Clock;
        private readonly List<KeyValuePair<double, Action>> jobs = new List<KeyValuePair<double, Action>>();

        internal void Later(int ms, Action action)
        {
            jobs.Add(new KeyValuePair<double, Action>(Clock + ms, action));
        }

        internal static void Flash(Entity e, float period, int times, uint colour) => LodShot.Flash(e, period, times, colour);

        internal int Count(string name)
        {
            if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(IdHere(name), out var type)) return 0;
            return Everything.Count(e => e.ObjectType == type && Here(e));
        }

        // what stands here, what has been added this tick and portals too
        private IEnumerable<Entity> Everything => Enemies.Values.Cast<Entity>().Concat(StaticObjects.Values).Concat(Portals.Values).Concat(PendingEntities);

        internal void RemoveAll(params string[] names)
        {
            foreach (var name in names)
            {
                if (!GameServer.Resources.GameData.IdToObjectType.TryGetValue(IdHere(name), out var type)) continue;
                foreach (var e in Everything.Where(e => e.ObjectType == type).ToList()) Remove(e);
            }
        }

        internal static string NameOf(Entity e) => !string.IsNullOrEmpty(e.Name) ? e.Name : e.ObjectDesc?.DisplayId ?? IdOf(e);

        // ---- the hall's things

        private Entity altar, controller, teleporter, deathStatue, wyvern;
        private TickTime now;
        private readonly Entity[] statues = new Entity[4];
        private readonly Entity[] souls = new Entity[4];
        private readonly DamageCounter[] counters = new DamageCounter[4];
        private readonly List<Entity> cowardice = new List<Entity>();
        private double soulAngle;          // radians; the souls circle the Altar at radius 4, 45 degrees a second (one turn in 8 s)
        private int flying = -1;           // the soul flying to its statue or its return tile
        private float flyX, flyY;
        private int orbiting = -1;         // the chosen soul circling its statue, from its arrival to the return
        private double orbitAngle;
        // the chosen soul's pace, out to its statue, round it and back to the return tile: 3.8-4.1 tiles a second in 19
        // flights, and round the statue at radius 1.0.
        internal const float SoulSpeed = 4f, OrbitRadius = 1f;
        // a Death Statue walks from where its dragon fell toward the room's middle at 7.5 tiles a second, 1.2 s at most, and
        // turns to stone (SetAlt1-4) from 2.4 s
        internal const float StatueWalkSpeed = 7.5f;
        internal const int StatueWalkMs = 1200;
        private float walkX, walkY;
        private double walkUntil = -1;
        private bool choosing;             // the statues can be hit
        private bool welcomed;
        private bool wyvernStage, wyvernDead;
        private string stage = "welcome";

        // the Altar's lines
        internal const string Welcome = "Welcome Adventurers! I was awaiting your arrival!";
        internal const string ChooseLine = "Choose the Dragon Soul you wish to commune with by focusing your destructive tendencies on the respective statue.";
        internal const string Freed = "You have freed the souls of the four elemental dragons! I am finally free from my prison!";
        internal const string Consume = "At long last, I may consume their powers!";

        private static string Possessive(string name) { return name.EndsWith("s") ? name + "'" : name + "'s"; }

        private static string ReturnLine(int kills, DragonInfo d)
        {
            switch (kills)
            {
                case 1: return "Your victory over " + d.Short + " has disrupted the elemental balance of this lair.";
                case 2: return "With " + Possessive(d.Short) + " spirit free, the others will surely use his powers.";
                case 3: return Possessive(d.Short) + " essence will empower the children of the remaining dragon.";
                default: return null;   // the fourth return has no line: "You have freed..." comes 6.5 s later
            }
        }

        public override void Init()
        {
            base.Init();
            altar = Add("LOD Altar of Draconis", AltarX, AltarY);
            foreach (var d in Dragons)
            {
                int i = (int)d.Kind;
                statues[i] = Add(d.Statue, d.StatueX, d.StatueY);
                statues[i].SetCondition(ConditionEffectIndex.Invulnerable, true); // until the first Choose
                souls[i] = Add(d.Soul(1), d.SoulX, d.SoulY);
                float rx, ry;
                ReturnTile(d, out rx, out ry);
                cowardice.Add(Add("Portal of Cowardice", rx, ry));
            }
            Add("LOD Feargus Wind N", 128.5f, 158.5f);
            Add("LOD Feargus Wind E", 144.5f, 174.5f);
            Add("LOD Feargus Wind S", 128.5f, 190.5f);
            Add("LOD Feargus Wind W", 112.5f, 174.5f);
        }

        /// <summary>The tile 5 from the Altar toward the dragon's statue: where its Death Statue lands the players and its soul turns
        /// to loot.</summary>
        internal static void ReturnTile(DragonInfo d, out float x, out float y)
        {
            x = AltarX + Math.Sign(d.StatueX - AltarX) * 5;
            y = AltarY + Math.Sign(d.StatueY - AltarY) * 5;
        }

        /// <summary>The landing in a dragon's room: 12 tiles from its middle toward the hall.</summary>
        internal static void Landing(DragonInfo d, out float x, out float y)
        {
            x = d.RoomX + Math.Sign(AltarX - d.RoomX) * 12;
            y = d.RoomY + Math.Sign(AltarY - d.RoomY) * 12;
        }

        protected override void UpdateLogic(ref TickTime time)
        {
            base.UpdateLogic(ref time);
            Clock += time.ElapsedMsDelta;
            now = time;
            for (int i = 0; i < jobs.Count; i++)
            {
                if (jobs[i].Key > Clock) continue;
                var job = jobs[i].Value;
                jobs.RemoveAt(i--);
                job();
            }
            if (!welcomed && Players.Count > 0)
            {
                welcomed = true;
                if (startAt.Length > 0) Later(400, StartAt);
                else
                {
                    Later(400, () => Say(altar, "Altar of Draconis", Welcome));
                    Later(5400, OpenChoice);
                }
            }
            MoveSouls(time);
            WalkDeathStatue(time);
            if (wyvernStage && !wyvernDead && wyvern != null && !Here(wyvern)) WyvernGone();
            if (!changed) return;
            changed = false;
            foreach (var p in Players.Values) p.UpdateTiles();
        }

        private void MoveSouls(TickTime time)
        {
            soulAngle += Math.PI / 4 * time.ElapsedMsDelta / 1000.0;
            for (int i = 0; i < 4; i++)
            {
                var s = souls[i];
                if (!Here(s)) continue;
                var d = Dragons[i];
                if (i == flying)
                {
                    // to its statue it flies only as far as the circle round it, then circles; to the return tile all the way
                    bool toStatue = Math.Abs(flyX - d.StatueX) < 0.01f && Math.Abs(flyY - d.StatueY) < 0.01f;
                    double dx = flyX - s.X, dy = flyY - s.Y, len = Math.Sqrt(dx * dx + dy * dy);
                    double step = SoulSpeed * time.ElapsedMsDelta / 1000.0, stop = toStatue ? OrbitRadius : 0;
                    if (len - stop > 0.01)
                    {
                        double k = Math.Min(1, step / len), left = len - stop;
                        if (step > left) k = left / len;
                        s.Move(s.X + (float)(dx * k), s.Y + (float)(dy * k));
                    }
                    else if (toStatue)
                    {
                        flying = -1;
                        orbiting = i;
                        orbitAngle = Math.Atan2(s.Y - d.StatueY, s.X - d.StatueX);
                    }
                    continue;
                }
                if (i == orbiting)
                {
                    // clockwise on screen (y down): the angle grows
                    orbitAngle += SoulSpeed / OrbitRadius * time.ElapsedMsDelta / 1000.0;
                    s.Move(d.StatueX + (float)(Math.Cos(orbitAngle) * OrbitRadius), d.StatueY + (float)(Math.Sin(orbitAngle) * OrbitRadius));
                    continue;
                }
                if (Fighting.HasValue && (int)Fighting.Value == i) continue;
                // the four slots 90 degrees apart, each soul in its dragon's
                double a = soulAngle + SlotAngle(i);
                s.Move(AltarX + (float)(Math.Cos(a) * 4), AltarY + (float)(Math.Sin(a) * 4));
            }
        }

        // the souls' first places: Pyyr west, Nikao north, Limoz east, Feargus south
        private static double SlotAngle(int i)
        {
            switch ((LodDragon)i)
            {
                case LodDragon.Pyyr: return Math.PI;
                case LodDragon.Nikao: return -Math.PI / 2;
                case LodDragon.Limoz: return 0;
                default: return Math.PI / 2;
            }
        }

        private void OpenChoice()
        {
            if (Killed.Count >= 3 || Fighting.HasValue) return;
            stage = "choose";
            Say(altar, "Altar of Draconis", ChooseLine);
            // the first time 1.2-1.6 s after the line, later 0.2-0.4 s
            Later(Killed.Count == 0 ? 1400 : 300, () =>
            {
                choosing = true;
                foreach (var d in Dragons)
                {
                    var st = statues[(int)d.Kind];
                    if (st == null || Dead(d.Kind)) continue;
                    st.SetCondition(ConditionEffectIndex.Invulnerable, false);
                    st.SetCondition(ConditionEffectIndex.Invincible, false);
                }
            });
        }

        /// <summary>A statue hit to its last point (LodStatue): its dragon is chosen while the Altar lets the players choose.</summary>
        internal void StatueBroken(Enemy statue)
        {
            var d = OfStatue(IdOf(statue));
            statue.Health = statue.MaxHealth;
            if (d == null || !choosing || Dead(d.Kind) || Fighting.HasValue) return;
            Choose(d);
        }

        /// <summary>The choice: every statue Invincible, the Altar's line, the Teleporter on the statue, the dragon in its room, the other
        /// souls renumbered 0.2 s later and the chosen soul out to its statue.</summary>
        internal void Choose(DragonInfo d)
        {
            choosing = false;
            Fighting = d.Kind;
            stage = "fight " + d.Short;
            foreach (var st in statues)
            {
                if (st == null) continue;
                st.SetCondition(ConditionEffectIndex.Invulnerable, false);
                st.SetCondition(ConditionEffectIndex.Invincible, true);
            }
            if (Killed.Count < 3) Say(altar, "Altar of Draconis", d.Chosen);
            // the chosen statue's eyes glow (SetAlt2: its alt picture with red sparks) in the tick of the choice.
            var chosenStatue = statues[(int)d.Kind];
            if (chosenStatue != null) chosenStatue.Look("SetAlt2");
            teleporter = Add(d.Teleporter, d.StatueX, d.StatueY);
            teleporter.Size = -1;
            teleporter.Name = "Teleporter";
            ushort white = Ground("LOD White Tile");
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++) SetGround((int)d.StatueX + x, (int)d.StatueY + y, white);
            Later(400, () => AddDragon(d));
            Later(200, () =>
            {
                int next = Killed.Count + 2;
                for (int i = 0; i < 4; i++)
                {
                    if (i == (int)d.Kind || Dead((LodDragon)i) || !Here(souls[i]) || next > 4) continue;
                    var old = souls[i];
                    souls[i] = Add(Dragons[i].Soul(next), old.X, old.Y);
                    Remove(old);
                }
                flying = (int)d.Kind;
                flyX = d.StatueX;
                flyY = d.StatueY;
            });
            if (Killed.Count == 3)
            {
                // the fourth.
                foreach (var c in cowardice) Remove(c);
                cowardice.Clear();
            }
        }

        private Entity dragon;

        private void AddDragon(DragonInfo d)
        {
            dragon = Add(d.Dragon, d.RoomX, d.RoomY);
            if (Killed.Count == 3) dragon.Name = d.Fourth;
            ArenaAtBirth(d.Kind);
        }

        /// <summary>Through a Teleporter or a Death Statue, if that's what the portal is.</summary>
        public bool Teleport(Player player, Entity portal)
        {
            if (!Destination(portal, out var x, out var y)) return false;
            player.TeleportPosition(now, x, y, true);
            Arrived(portal);
            return true;
        }

        /// <summary>A Teleporter or Death Statue's destination.</summary>
        private static bool Destination(Entity portal, out float x, out float y)
        {
            x = y = 0;
            string id = IdOf(portal);
            foreach (var d in Dragons)
            {
                if (id == d.Teleporter) { Landing(d, out x, out y); return true; }
                if (id == d.DeathStatue) { ReturnTile(d, out x, out y); return true; }
            }
            return false;
        }

        /// <summary>A player has come through a Teleporter or Death Statue; the first back through a Death Statue starts the return.</summary>
        private void Arrived(Entity portal)
        {
            var d = Dragons.FirstOrDefault(x => x.DeathStatue == IdOf(portal));
            if (d == null || returned.Contains(d.Kind)) return;
            returned.Add(d.Kind);
            Returned(d);
        }

        private readonly HashSet<LodDragon> returned = new HashSet<LodDragon>();

        private void Returned(DragonInfo d)
        {
            int pos = Killed.IndexOf(d.Kind) + 1;
            stage = "returned " + d.Short;
            if (pos < 4) Say(altar, "Altar of Draconis", ReturnLine(pos, d));
            // the statue's patch and triangle go dark, the ring's side white (seen from the return on)
            ushort dark = Ground("LOD White Tile Dark"), colour = Ground("LOD " + d.Element + " Tile");
            for (int x = 112; x <= 144; x++)
                for (int y = 111; y <= 143; y++)
                    if (Map[x, y].TileId == colour) SetGround(x, y, dark);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++) SetGround((int)d.StatueX + x, (int)d.StatueY + y, dark);
            WhiteSide(d);
            // the soul, still circling the statue, flies to the return tile (there 1.2-1.5 s after the return) and turns to its loot
            // 2.0-2.1 s after it
            int i = (int)d.Kind;
            float rx, ry;
            ReturnTile(d, out rx, out ry);
            if (orbiting == i) orbiting = -1;
            // the soul flashes white ten times in the return's tick
            if (Here(souls[i])) Flash(souls[i], 0.2f, 10, 0x00FFFFFF);
            flying = i;
            flyX = rx;
            flyY = ry;
            Later(2000, () => SoulToLoot(i));
            if (pos <= 2) Later(6200, OpenChoice);
            else if (pos == 3)
            {
                var last = Dragons.First(x => !Dead(x.Kind));
                Later(6200, () =>
                {
                    Say(altar, "Altar of Draconis", "Your final adversary shall be " + last.Fourth + "!");
                    Later(200, () => Choose(last));
                });
            }
            else
            {
                Later(6500, () => Say(altar, "Altar of Draconis", Freed));
                Later(8100, () => Say(altar, "Altar of Draconis", Consume));
                Later(9750, StartWyvernStage);
            }
        }

        private void WalkDeathStatue(TickTime time)
        {
            if (walkUntil < 0) return;
            var s = deathStatue;
            if (!Here(s)) { walkUntil = -1; return; }
            double dx = walkX - s.X, dy = walkY - s.Y, len = Math.Sqrt(dx * dx + dy * dy);
            double step = StatueWalkSpeed * time.ElapsedMsDelta / 1000.0;
            if (len > 0.01)
            {
                double k = Math.Min(1, step / len);
                s.Move(s.X + (float)(dx * k), s.Y + (float)(dy * k));
            }
            if (len <= step || Clock >= walkUntil) walkUntil = -1;
        }

        private void WhiteSide(DragonInfo d)
        {
            ushort white = Type("LOD White Wall");
            switch (d.Kind)
            {
                case LodDragon.Pyyr: for (int y = HallTop + 1; y < HallBottom; y++) PutObject(HallLeft, y, white); break;
                case LodDragon.Nikao: for (int x = HallLeft + 1; x < HallRight; x++) PutObject(x, HallTop, white); break;
                case LodDragon.Limoz: for (int y = HallTop + 1; y < HallBottom; y++) PutObject(HallRight, y, white); break;
                default: for (int x = HallLeft + 1; x < HallRight; x++) PutObject(x, HallBottom, white); break;
            }
        }

        private void SoulToLoot(int i)
        {
            bool arriving = flying == i;
            if (arriving) flying = -1;
            if (orbiting == i) orbiting = -1;
            var s = souls[i] as Enemy;
            souls[i] = null;
            if (!Here(s)) return;
            // : a late tick or a long flight (3.6 tiles a second for 2 s) left the soul short of the tile and its bag with it
            if (arriving && (Math.Abs(s.X - flyX) > 0.01f || Math.Abs(s.Y - flyY) > 0.01f)) { s.Move(flyX, flyY); }
            // the dragon's loot, for whoever fought it, where its soul has come
            if (counters[i] != null && GameServer.BehaviorDb.Definitions.TryGetValue(Type(Dragons[i].Dragon), out var def))
            {
                s.TakeCounter(counters[i]);
                def.Item2?.Handle(s, now);
            }
            Remove(s);
        }

        // ---- the dragons' fights call these (LodFight)

        internal void DragonWoke(Enemy e)
        {
        }

        internal void Opening(Enemy e, LodDragon kind)
        {
            var d = Of(kind);
            string line = d.Opening;
            if (Killed.Count > 0)
            {
                string after;
                if (d.After.TryGetValue(Killed[Killed.Count - 1], out after)) line = after;
            }
            Say(e, NameOf(e), line);
        }

        internal static readonly Dictionary<LodDragon, string> DeathLines = new Dictionary<LodDragon, string>
        {
            { LodDragon.Pyyr, "I will fight you until my last breath..." },
            { LodDragon.Nikao, "You know not what you are doing..." },
            { LodDragon.Limoz, "Flee, my servants. I can no longer protect you as you have protected me..." },
            { LodDragon.Feargus, "You will regret this victory, mortals..." }
        };

        internal void DeathLine(Enemy e, LodDragon kind)
        {
            Say(e, NameOf(e), DeathLines[kind]);
            ArenaAtDeathLine(kind);
        }

        /// <summary>The dragon's end: its hitters go to its soul (the loot holder), it dies, its Death Statue stands where it was.</summary>
        internal void DragonDown(Enemy e, TickTime time)
        {
            var d = Dragons.FirstOrDefault(x => x.Dragon == IdOf(e));
            if (d == null || Dead(d.Kind)) return;
            counters[(int)d.Kind] = e.DamageCounter;
            Killed.Add(d.Kind);
            Fighting = null;
            stage = "dead " + d.Short;
            float x = e.X, y = e.Y;
            Remove(teleporter);
            teleporter = null;
            e.HpFloor = 0;
            e.SpawnedByBehavior = true; // no loot here: its soul brings it (SoulToLoot)
            e.Death(ref time);
            dragon = null;
            deathStatue = Add(d.DeathStatue, x, y);
            // an Elder dragon's remains, for a Necromantic Relic, clear of the way back
            resurrection.BossResurrection.LeaveRemains(this, e, d.RoomX, d.RoomY + 4);
            // what all 17 kills sent: the dragon's own picture (its AnimatedTexture) at its <Size>180</Size>, named
            // s.teleporter, walking to the room's middle, then turned to stone by SetAlt1-4 0.2 s apart from 2.4 s, SetAlt4
            // stamped again at 5.0 s. A Portal has no ObjectDesc.
            deathStatue.Size = 180;
            deathStatue.Name = "Teleporter";
            walkX = d.RoomX;
            walkY = d.RoomY;
            walkUntil = Clock + StatueWalkMs;
            var stone = deathStatue;
            // one tan Flashing of 0.4 s at its birth; a job, so it reaches the client after the
            // statue's Update (a newborn is sent by the next tick's player update)
            Later(1, () => { if (Here(stone)) Flash(stone, 0.4f, 1, 0x00E0BB96); });
            for (int step = 1; step <= 4; step++)
            {
                string style = "SetAlt" + step;
                Later(2400 + 200 * (step - 1), () => { if (Here(stone)) stone.Look(style); });
            }
            Later(5000, () =>
            {
                if (!Here(stone)) return;
                stone.Look("");   // the same style with a new time
                stone.Look("SetAlt4");
            });
            // the statue's glow is off by the return.
            if (statues[(int)d.Kind] != null) statues[(int)d.Kind].Look("");
            // the soul keeps circling its statue until the return
            ArenaAtDeath(d.Kind);
        }

        // ---- the Wyvern's stage

        private void StartWyvernStage()
        {
            // -8.21: the Ivory Controller in the Altar's place, the inner ring gone
            stage = "wyvern";
            wyvernStage = true;
            Remove(altar);
            controller = Add("LOD Ivory Controller", AltarX, AltarY);
            for (int x = HallLeft; x <= HallRight; x++)
                for (int y = HallTop; y <= HallBottom; y++)
                    if (x == HallLeft || x == HallRight || y == HallTop || y == HallBottom) PutObject(x, y, 0);
            WyvernRing();
            // the floor lights up: the border band and the cross
            ushort light = Ground("LOD White Tile"), dark = Ground("LOD White Tile Dark");
            for (int x = 112; x <= 144; x++)
                for (int y = 111; y <= 143; y++)
                {
                    bool band = x == 112 || x == 144 || y == 111 || y == 143 || x == 128 || y == 127
                                || (x <= 114 || x >= 142) && (y <= 113 || y >= 141);
                    if (band && Map[x, y].TileId == dark) SetGround(x, y, light);
                }
            // -2.2: the tables and candelabras go
            Later(6000, () =>
            {
                ushort[] gone = new[] { "LOD Candelabra", "LOD Table UL", "LOD Table UM", "LOD Table UR", "LOD Table ML", "LOD Table MM",
                    "LOD Table MR", "LOD Table LL", "LOD Table LM", "LOD Table LR" }.Select(Type).ToArray();
                for (int x = 120; x <= 136; x++)
                    for (int y = 119; y <= 135; y++)
                        if (gone.Contains(Map[x, y].ObjType)) PutObject(x, y, 0);
            });
            Later(8210, () =>
            {
                ArenaForWyvern();
                wyvern = Add("LOD Ivory Wyvern", AltarX, AltarY);
                wyvern.SetCondition(ConditionEffectIndex.Invincible, true);
                controller.Look("SetAlt1");     // its light becomes the Wyvern: left there, it shows over its chest on the altar
                Later(800, () =>
                {
                    wyvern.SetCondition(ConditionEffectIndex.Invincible, false);
                    Say(wyvern, NameOf(wyvern), "I owe you much, but I cannot let you leave. These walls will make a fine graveyard for your bones.");
                });
                Later(3800, () =>
                {
                    var four = Fourth.HasValue ? Of(Fourth.Value).Short : "?";
                    Say(wyvern, NameOf(wyvern), "Thanks to you, I have determined " + four + " to be the mightiest ally!");
                });
                Later(1000, IvoryStatues);
            });
        }

        private readonly Entity[] ivory = new Entity[4];

        private void IvoryStatues()
        {
            foreach (var d in Dragons)
            {
                int i = (int)d.Kind;
                Remove(statues[i]);
                statues[i] = null;
                bool support = Fourth.HasValue && Fourth.Value == d.Kind;
                ivory[i] = Add(support ? d.IvorySupport : d.IvoryStatue, d.StatueX, d.StatueY);
                if (!support) ivory[i].SetCondition(ConditionEffectIndex.Invincible, true);
            }
        }

        /// <summary>The Ivory Statues that hold the barrier (LodIvoryStatue): the three that are not the support.</summary>
        internal IEnumerable<Entity> IvoryGuards
        {
            get { return Dragons.Where(d => !(Fourth.HasValue && Fourth.Value == d.Kind)).Select(d => ivory[(int)d.Kind]).Where(e => e != null); }
        }

        /// <summary>A barrier (80 and 40 %): an Ivory Soul thrown to each guard statue, landing 1.6 s later, the statues hittable 1.6 s
        /// after that. The barrier holds while any guard keeps its soul.</summary>
        internal void RaiseBarrier()
        {
            foreach (var d in Dragons)
            {
                if (Fourth.HasValue && Fourth.Value == d.Kind) continue;
                var st = ivory[(int)d.Kind] as Enemy;
                if (st == null) continue;
                var dd = d;
                Later(1600, () => Add(dd.IvorySoul, dd.StatueX, dd.StatueY));
                Later(3200, () =>
                {
                    st.Health = st.MaxHealth;
                    st.SetCondition(ConditionEffectIndex.Invincible, false);
                });
            }
        }

        /// <summary>A guard statue under 40 % (LodIvoryStatue): Invincible again and its soul gone.</summary>
        internal void GuardDown(Enemy statue)
        {
            statue.SetCondition(ConditionEffectIndex.Invincible, true);
            var d = Dragons.FirstOrDefault(x => x.IvoryStatue == IdOf(statue));
            if (d == null) return;
            RemoveAll(d.IvorySoul);
        }

        internal void ToAltar(Enemy e)
        {
            e.Move(AltarX, AltarY);
        }

        /// <summary>The Wyvern's death line: 1.0-1.3 s later the floor turns to gold and the boundary's walls with it.</summary>
        internal void WyvernDying(Enemy e)
        {
            stage = "wyvern dying";
            RemoveAll(Dragons.Select(d => "LOD " + d.Element + " Dragon Orb").ToArray());
            Later(1100, () =>
            {
                ushort gold = Ground("LOD Gold Tile"), wall = Type("LOD Gold Wall"), white = Type("LOD White Wall");
                for (int x = RingLeft; x <= RingRight; x++)
                    for (int y = RingTop; y <= RingBottom; y++)
                    {
                        if (Map[x, y].ObjType == white) PutObject(x, y, wall);
                        else if (x > RingLeft && x < RingRight && y > RingTop && y < RingBottom) SetGround(x, y, gold);
                    }
            });
        }

        private void WyvernGone()
        {
            wyvernDead = true;
            stage = "done";
            Later(200, () =>
            {
                Remove(controller);
                controller = null;
                if (IdName != Name) return;
                // the Altar comes back and breaks: half the time the way to the Elder lair (its behaviour's)
                altar = Add("LOD Altar of Draconis", AltarX, AltarY);
                Later(1500, () => { if (Here(altar)) (altar as Enemy)?.Death(ref now); });
            });
            // the six thrown treasures land 1.6 s after the throw
            Later(1800, () =>
            {
                Add("LOD Ivory Treasure 1", 128.5f, 133.5f);
                Add("LOD Ivory Treasure 2", 128.5f, 121.5f);
                Add("lod Abnormal Treasure Pile", 123.3f, 130.5f);
                Add("lod Golden Loot", 123.3f, 124.5f);
                Add("lod Golden Statue", 133.7f, 130.5f);
                Add("lod Large Golden Loot", 133.7f, 124.5f);
            });
        }

        // ---- tests (/lod, /lodinfo)

        /// <summary>/lod fight: the next dragon, as if its statue had been hit.</summary>
        internal bool ChooseByName(string name)
        {
            var d = Dragons.FirstOrDefault(x => x.Short.ToLowerInvariant() == name);
            if (d == null || !choosing || Dead(d.Kind) || Fighting.HasValue) return false;
            Choose(d);
            return true;
        }

        /// <summary>/lod: these dragons dead, before any has been fought; false once the choosing is over.</summary>
        internal bool Skip(string names)
        {
            if (Killed.Count > 0 || Fighting.HasValue || !welcomed) return false;
            startAt = names;
            StartAt();
            return true;
        }

        private void StartAt()
        {
            var names = startAt.ToLowerInvariant() == "all"
                ? Dragons.OrderBy(_ => Random.Shared.Next()).Select(d => d.Short.ToLowerInvariant()).ToArray()
                : startAt.ToLowerInvariant().Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var n in names)
            {
                var d = Dragons.FirstOrDefault(x => x.Short.ToLowerInvariant() == n);
                if (d == null || Dead(d.Kind)) continue;
                Killed.Add(d.Kind);
                returned.Add(d.Kind);
                if (statues[(int)d.Kind] != null) statues[(int)d.Kind].SetCondition(ConditionEffectIndex.Invincible, true);
                Remove(souls[(int)d.Kind]);
                souls[(int)d.Kind] = null;
                WhiteSide(d);
            }
            // the souls' numbers as the order leaves them
            for (int i = 0; i < 4; i++)
            {
                if (souls[i] == null || Killed.Count == 0 || Killed.Count >= 4) continue;
                var old = souls[i];
                souls[i] = Add(Dragons[i].Soul(Killed.Count + 1), old.X, old.Y);
                Remove(old);
            }
            welcomed = true;
            if (Killed.Count == 4) StartWyvernStage();
            else if (Killed.Count == 3)
            {
                var last = Dragons.First(x => !Dead(x.Kind));
                Choose(last);
            }
            else OpenChoice();
        }

        /// <summary>One line for /lodinfo and the runner.</summary>
        internal string Info()
        {
            var hp = new List<string>();
            if (Here(dragon))
            {
                var e = (Enemy)dragon;
                e.StateStorage.TryGetValue(LodFight.PhaseKey, out var phase);
                hp.Add("dragon=" + Of(Fighting.Value).Short + ":" + e.Health + "/" + e.MaxHealth + Conds(e) + " phase=" + phase);
            }
            if (Here(wyvern))
            {
                var e = (Enemy)wyvern;
                hp.Add("wyvern=" + e.Health + "/" + e.MaxHealth + Conds(e) + (e.HpFloor > 0 ? ":floor" + e.HpFloor : ""));
            }
            string souls = string.Join(",", this.souls.Where(s => Here(s)).Select(s => IdOf(s).Replace("LOD ", "").Replace(" Soul ", "")));
            string ivoryNow = string.Join(",", ivory.Where(s => Here(s)).Select(s => IdOf(s).Replace("LOD ", "").Replace(" Statue", "").Replace(' ', '_')));
            return "LOD stage=" + stage.Replace(' ', '_') + " order=" + string.Join(",", Killed) + " fighting=" + (Fighting.HasValue ? Fighting.Value.ToString() : "-")
                   + " choosing=" + choosing + " souls=" + souls + " statues=" + Statues() + " ivory=" + ivoryNow
                   + " teleporter=" + (Here(teleporter) ? IdOf(teleporter).Replace(" ", "_") : "-")
                   + " death=" + (Here(deathStatue) ? IdOf(deathStatue).Replace(" ", "_") : "-")
                   + " cowardice=" + cowardice.Count(c => Here(c)) + " portal=" + Count("Realm Portal")
                   + " mirrors=" + Count("LOD Mirror Wyvern") + " " + string.Join(" ", hp);
        }

        private string Statues()
        {
            return string.Join(",", Dragons.Select(d =>
            {
                var s = statues[(int)d.Kind];
                if (!Here(s)) return d.Short + ":-";
                return d.Short + ":" + (s.HasConditionEffect(ConditionEffectIndex.Invincible) ? "inv" : s.HasConditionEffect(ConditionEffectIndex.Invulnerable) ? "ivl" : "hit");
            }));
        }

        private static string Conds(Entity e)
        {
            var c = new List<string>();
            if (e.HasConditionEffect(ConditionEffectIndex.Invincible)) c.Add("Invincible");
            if (e.HasConditionEffect(ConditionEffectIndex.Invulnerable)) c.Add("Invulnerable");
            if (e.HasConditionEffect(ConditionEffectIndex.Armored)) c.Add("Armored");
            return c.Count > 0 ? ":" + string.Join("+", c) : "";
        }

        internal Entity Statue(LodDragon d) { return statues[(int)d]; }
        internal Entity CurrentDragon { get { return dragon; } }
        internal Entity TheWyvern { get { return wyvern; } }
        internal Entity DeathStatueNow { get { return deathStatue; } }
        internal Entity TeleporterNow { get { return teleporter; } }

        // ---- each dragon's room (DraconisWorld.<Dragon>.cs) and the Wyvern's (DraconisWorld.Wyvern.cs) fill these in

        partial void PyyrBirth();
        partial void PyyrDeathLine();
        partial void PyyrDeath();
        partial void NikaoBirth();
        partial void NikaoDeathLine();
        partial void NikaoDeath();
        partial void LimozBirth();
        partial void LimozDeathLine();
        partial void LimozDeath();
        partial void FeargusBirth();
        partial void FeargusDeathLine();
        partial void FeargusDeath();
        partial void WyvernArena();
        partial void WyvernRing();

        private void ArenaAtBirth(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrBirth(); break;
                case LodDragon.Nikao: NikaoBirth(); break;
                case LodDragon.Limoz: LimozBirth(); break;
                default: FeargusBirth(); break;
            }
        }

        private void ArenaAtDeathLine(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrDeathLine(); break;
                case LodDragon.Nikao: NikaoDeathLine(); break;
                case LodDragon.Limoz: LimozDeathLine(); break;
                default: FeargusDeathLine(); break;
            }
        }

        private void ArenaAtDeath(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrDeath(); break;
                case LodDragon.Nikao: NikaoDeath(); break;
                case LodDragon.Limoz: LimozDeath(); break;
                default: FeargusDeath(); break;
            }
        }

        private void ArenaForWyvern() { WyvernArena(); }
    }
}
