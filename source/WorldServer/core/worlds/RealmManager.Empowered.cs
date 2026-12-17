using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.resurrection;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.worlds
{
    // Empowered events. Now and then (RealmLines.EmpoweredChance: 5%, more with a crowd) a realm
    // event arrives Empowered, the realm's restless dead pouring into it. Its heart, the monster the
    // event is counted by, fights as an Empowered boss (core/resurrection/Empowered.cs,
    // EmpoweredRole.Heart): faster, harder shots, a violet glow and souls about it, the souls' rings
    // and Wailing Souls, their phases as the whole event's health falls and a signature phase of its
    // own (EmpoweredRealmPhases). The event's other monsters (towers, bees, the other statue,
    // satellites) are Empowered too (EmpoweredRole.Part): only stronger. Their health is the
    // realm's, as for any event, raised as an Empowered boss's is (EmpoweredHealth.ScaleFor). Its
    // kills give double cores (Realmforge.Materials) and three times the chance of its line's
    // Realmforged item (Loots), on top of the loot boost every Empowered boss gives. A snapshot
    // keeps it (RealmSnapshotEvent.Empowered), so a deploy's hand-over brings it back Empowered;
    // /realmevent <event> empowered makes one.
    public sealed partial class RealmManager
    {
        /// <summary>Each realm event that can come Empowered (its EventParts name), and its line's event (RealmLines).</summary>
        public static readonly Dictionary<string, string> EmpoweredLines = new Dictionary<string, string>
        {
            ["Cube God"] = "Cube God",
            ["Pentaract"] = "Pentaract",
            ["Lord of the Lost Lands"] = "Lord of the Lost Lands",
            ["Ghost Ship"] = "Ghost Ship",
            ["Grand Sphinx"] = "Grand Sphinx",
            ["Hermit God"] = "Hermit God",
            ["Skull Shrine"] = "Skull Shrine",
            ["Garnet Statue"] = "Garnet and Jade Statues",
            ["Dragon Head"] = "Dragon Head",
            ["shtrs Defense System"] = "Avatar of the Forgotten King",
            ["EH Event Hive"] = "Killer Bee Nest",
            ["Gilded Thief"] = "Gilded Thief",
            ["Starborn Colossus"] = "Starborn Colossus",
            ["Blight Mother"] = "Blight Mother",
            ["Rime Herald"] = "Rime Herald",
            ["Plague Doctor"] = "Plague Doctor",
            ["Possessed Pumpkin"] = "Possessed Pumpkin",
            ["Ancient Kaiju"] = "Ancient Kaiju",
        };

        // an event's monsters within this of its heart are its (its set piece), and its kills
        // there count as Empowered
        private const float EmpoweredReach = 30;
        // how long after an Empowered event is over its kills still count (a tower's corpse)
        private const int EmpoweredAfterMs = 60000;
        // how long an event asked to come Empowered (a snapshot's, an admin's) waits to arrive
        private const int ComeEmpoweredMs = 15000;

        private sealed class EmpoweredEvent
        {
            public string Event;
            public RealmLine Line;
            public Enemy Heart;
            public float X, Y;
            public readonly List<EventPart> Parts = new List<EventPart>();
            // the lowest share of its health it has fallen to (monsters that join later don't raise it)
            public double Share = 1;
            public long Over = -1;
        }

        private readonly List<EmpoweredEvent> _empowered = new List<EmpoweredEvent>();
        // events asked to come Empowered when they next arrive, until when (Environment.TickCount64)
        private readonly Dictionary<string, long> _comeEmpowered = new Dictionary<string, long>();

        /// <summary>The next time this event (its EventParts name) arrives, it comes Empowered.</summary>
        private void ComeEmpowered(string evt) => _comeEmpowered[evt] = Environment.TickCount64 + ComeEmpoweredMs;

        // OnEnemyAdded: a monster of an event just came. An event's heart may bring it Empowered;
        // the rest of an Empowered event's monsters join it as they come.
        private void EmpowerPart(EventPart part)
        {
            if (part.Event == null || part.Static || part.Enemy.Empowered != null || !EmpoweredLines.TryGetValue(part.Event, out var lineEvent))
                return;
            var running = _empowered.FirstOrDefault(e => e.Over < 0 && e.Event == part.Event && Near(e, part.Enemy));
            if (running != null)
            {
                Join(running, part);
                return;
            }
            if (!part.Counted)
                return;
            var asked = _comeEmpowered.TryGetValue(part.Event, out var until) && until >= Environment.TickCount64;
            _comeEmpowered.Remove(part.Event);
            if (!asked && Random.Shared.NextDouble() >= RealmLines.EmpoweredChance(World.Players.Count))
                return;
            var line = RealmLines.All.FirstOrDefault(l => l.Event == lineEvent);
            if (line != null)
                Begin(part, line);
        }

        private void Begin(EventPart heart, RealmLine line)
        {
            var e = heart.Enemy;
            var ev = new EmpoweredEvent { Event = heart.Event, Line = line, Heart = e, X = e.X, Y = e.Y };
            _empowered.Add(ev);
            Join(ev, heart);
            // its monsters already here (a set piece's come in any order)
            foreach (var part in _parts.Where(p => p != heart && p.Event == heart.Event && !p.Static && p.Enemy.Empowered == null
                         && !p.Enemy.Dead && p.Enemy.World == World && Near(ev, p.Enemy)).ToList())
                Join(ev, part);
            Announce(ev);
            _snapshotDirty = true;
            Log.Info($"{World.DisplayName}: {EventTitle(ev.Event)} comes Empowered ({ev.Parts.Count} monsters)");
        }

        private void Join(EmpoweredEvent ev, EventPart part)
        {
            var enemy = part.Enemy;
            var heart = enemy == ev.Heart;
            var info = new BossInfo
            {
                Boss = enemy.ObjectDesc.IdName,
                Name = Empowered.DisplayName(enemy),
                Dungeon = "Realm",
                BossType = enemy.ObjectType,
                SoulDamage = SoulDamage(enemy),
            };
            enemy.Empowered = new Empowered(info, heart ? EmpoweredRole.Heart : EmpoweredRole.Part, heart ? () => EventShare(ev) : null);
            // its health: the realm's for the players near, as an Empowered boss's is raised
            if (part.Scaled)
            {
                part.BaseHealth = (int)Math.Min(int.MaxValue / 4, Math.Round(part.BaseHealth * EmpoweredHealth.ScaleFor(part.BaseHealth)));
                SetEventHealth(part, Math.Max(1, part.Near.Count));
            }
            enemy.Empowered.Arrive(enemy);
            World.EmpoweredBosses.RemoveAll(b => b.Dead || b.World != World);
            World.EmpoweredBosses.Add(enemy);
            ev.Parts.Add(part);
        }

        /// <summary>The souls' bolt's damage for a realm event's monster: its own XML's (tools/realm_empowered.py).</summary>
        public static int SoulDamage(Enemy enemy) =>
            enemy.ObjectDesc.Projectiles.TryGetValue(Arena.Bolt, out var bolt) ? bolt.MinDamage : 60;

        private static bool Near(EmpoweredEvent ev, Entity e) =>
            (e.X - ev.X) * (e.X - ev.X) + (e.Y - ev.Y) * (e.Y - ev.Y) < EmpoweredReach * EmpoweredReach;

        // the share of the whole event's health left (its monsters that can be hurt), never rising
        private static double EventShare(EmpoweredEvent ev)
        {
            double max = 0, left = 0;
            foreach (var p in ev.Parts)
            {
                var e = p.Enemy;
                if (e.ObjectDesc.Invincible || e.MaxHealth <= 0)
                    continue;
                max += e.MaxHealth;
                if (!e.Dead && e.World != null)
                    left += Math.Max(0, e.Health);
            }
            if (max > 0)
                ev.Share = Math.Min(ev.Share, left / max);
            return ev.Share;
        }

        // the realm hears of it, and sees it on a banner
        private void Announce(EmpoweredEvent ev)
        {
            var title = EventTitle(ev.Event);
            RealmBroadcast($"{title} comes Empowered! The realm's restless dead pour into it: double cores, and three times the chance of its Realmforged item.");
            var shown = ev.Parts.Select(p => p.Enemy).FirstOrDefault(m => m.ObjectDesc.Size > 0) ?? ev.Heart;
            var banner = new ArenaRoundMessage
            {
                Kind = ArenaRoundMessage.EmpoweredEvent,
                Rounds = new[] { (0, title, (byte)0, (byte)0, new[] { shown.ObjectType }) },
            };
            foreach (var p in World.Players.Values)
                p.Client?.SendPacket(banner);
        }

        // each second: follow the hearts, and close the events whose monsters are all gone
        private void EmpoweredTick()
        {
            foreach (var ev in _empowered)
            {
                if (ev.Over >= 0)
                    continue;
                if (!ev.Heart.Dead && ev.Heart.World == World)
                    (ev.X, ev.Y) = (ev.Heart.X, ev.Heart.Y);
                if (ev.Parts.Any(p => !p.Enemy.Dead && p.Enemy.World == World))
                    continue;
                ev.Over = _now;
                // a heart that left rather than died (the Pentaract's eye, when its towers are down)
                // leaves its souls behind otherwise
                foreach (var soul in World.Enemies.Values.Where(s => s.ObjectType == BossResurrection.WailingSoulType
                             && (s.X - ev.X) * (s.X - ev.X) + (s.Y - ev.Y) * (s.Y - ev.Y) < 40 * 40).ToList())
                    World.LeaveWorld(soul);
            }
            _empowered.RemoveAll(e => e.Over >= 0 && _now - e.Over > EmpoweredAfterMs);
        }

        /// <summary>Whether this kill is an Empowered event's (an Empowered monster, or a monster of its
        /// line's bosses where one fights or lately fought): double cores, its Realmforged item thrice as likely.</summary>
        public bool EmpoweredKill(Enemy enemy)
        {
            if (enemy.Empowered != null)
                return enemy.Empowered.Role != EmpoweredRole.Boss || RealmLines.OfBoss(enemy.ObjectDesc.IdName) != null;
            var line = RealmLines.OfBoss(enemy.ObjectDesc.IdName);
            return line != null && _empowered.Any(ev => ev.Line == line && (ev.Over < 0 || _now - ev.Over <= EmpoweredAfterMs) && Near(ev, enemy));
        }
    }
}
