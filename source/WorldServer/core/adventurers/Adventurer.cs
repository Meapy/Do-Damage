using System;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// One of the Lantern Company (docs/changes/2026-12.md, "The Lantern Company"; drawn by
    /// tools/draw_company.py): an NPC who walks about the Nexus (NexusCompany) or Realm 2
    /// (RealmCompany). A static object that walks, not an Enemy as the Nexus's villagers are: in a
    /// realm a Scepter's lightning and poisons would find an Enemy, invincible or not. So nothing
    /// hits it, nobody collides with it, monsters don't see it, and it's never counted as a player.
    /// </summary>
    public class Adventurer : StaticObject
    {
        /// <summary>Which of the Company (Company.Names).</summary>
        public int Who { get; }

        public Adventurer(GameServer manager, int who, bool guide = false)
            : base(manager, manager.Resources.GameData.IdToObjectType[(guide ? "Company Guide " : "Company ") + Company.Names[who]], null, true, false, false)
        {
            Who = who;
            Walks = true;
        }

        // whoever is guiding a new player isn't also seen as the ordinary adventurer: there's only
        // ever one Tilly (Companion)
        public override bool CanBeSeenBy(Player player) => player.Guides?.IsGuiding(Who) != true;

        /// <summary>A balloon over it, for the players near who see it: never a line in the chat.</summary>
        public void Say(string text)
        {
            if (World == null)
                return;
            foreach (var p in World.Players.Values)
                if (p.SqDistTo(this) <= CompanyRules.HearRange * CompanyRules.HearRange && CanBeSeenBy(p))
                    p.Client.SendPacket(Balloon(text));
        }

        protected Text Balloon(string text) =>
            new Text { Name = "#" + ObjectDesc.DisplayName, ObjectId = Id, NumStars = -1, BubbleTime = 5, Recipient = "*Bubble*", Txt = text };

        /// <summary>Fires its weapon that way: the shot is real to look at and harmless (the client draws an
        /// ally's shot, and faces and swings whoever fired it).</summary>
        public void Shoot(float angle)
        {
            if (World == null)
                return;
            var weapon = Company.Weapon(GameServer, Who);
            var item = GameServer.Resources.GameData.Items[weapon];
            // as a player's: all the weapon fires at once, spread as it spreads them
            var gap = item.ArcGap * MathF.PI / 180;
            for (var i = 0; i < item.NumProjectiles; i++)
                Show(new AllyShootMessage(GetNextBulletId(), Id, weapon, angle + (i - (item.NumProjectiles - 1) / 2f) * gap));
        }

        /// <summary>Its ability, to look at: Oda's mending about herself, a staff's spell on the foe.</summary>
        public void Cast(uint color, Entity foe) => Show(new ShowEffect
        {
            EffectType = EffectType.AreaBlast,
            TargetObjectId = Who == Company.Oda ? Id : foe.Id,
            Pos1 = new Position(Who == Company.Oda ? 4 : 2.5f, 0),
            Color = new ARGB(color),
        });

        private void Show(OutgoingMessage message)
        {
            if (World == null)
                return;
            foreach (var p in World.Players.Values)
                if (p.SqDistTo(this) <= p.SightRadius * p.SightRadius && CanBeSeenBy(p))
                    p.Client.SendPacket(message);
        }

        /// <summary>A ring of its colour about it: what it does for those by it.</summary>
        public void Ring(uint color, float radius) =>
            Show(new ShowEffect { EffectType = EffectType.AreaBlast, TargetObjectId = Id, Pos1 = new Position(radius, 0), Color = new ARGB(color) });

        /// <summary>A teleport's flash, where it is.</summary>
        public void Flash() =>
            Show(new ShowEffect { EffectType = EffectType.Teleport, TargetObjectId = Id, Pos1 = new Position(X, Y), Color = new ARGB(0xFFFFFFFF) });

        /// <summary>It teleports, as a player does (Player.TeleportPosition).</summary>
        public void Jump(worlds.TickTime time, worlds.WalkPaths paths, float x, float y, float z)
        {
            Flash();
            Z = z;
            paths.MoveTo(this, x, y);
            if (World == null)
                return;
            foreach (var p in World.Players.Values)
                if (CanBeSeenBy(p) && p.Client != null)
                {
                    p.AwaitGotoAck(time.TotalElapsedMs);
                    p.Client.SendPacket(new GotoMessage(Id, new Position(X, Y)));
                }
            Flash();
        }

        private long _heard;

        /// <summary>A player says something: the nearest of them has an answer to a hello or a thank you.</summary>
        public override void OnChatTextReceived(Player player, string text)
        {
            var now = Environment.TickCount64;
            if (this is Companion || World == null || CompanyLines.Answers(text) is not { } when || now - _heard < 8000 || !CanBeSeenBy(player)
                || this.DistTo(player) > 9 || World.Adventurers.Any(a => a != this && a is not Companion && a.DistTo(player) < this.DistTo(player)))
                return;
            _heard = now;
            var lines = CompanyLines.Of(Who, when);
            World.StartNewTimer(1100 + Random.Shared.Next(1200), (w, t) => Say(lines[Random.Shared.Next(lines.Length)]));
        }

        /// <summary>
        /// A step round a foe at its weapon's reach, stepping in and out; it turns round where the
        /// ground ends. Whether it could take it.
        /// </summary>
        public bool Circle(worlds.WalkPaths paths, Entity foe, float range, float step, ref float turn)
        {
            var angle = MathF.Atan2(Y - foe.Y, X - foe.X) + turn * 0.5f;
            var (gx, gy) = (foe.X + MathF.Cos(angle) * range - X, foe.Y + MathF.Sin(angle) * range - Y);
            var d = MathF.Sqrt(gx * gx + gy * gy);
            if (d < 0.05f)
                return true;
            step = Math.Min(step, d);
            var (nx, ny) = (X + gx / d * step, Y + gy / d * step);
            if (paths.LevelOf((int)X, (int)Y, Z) is int level && paths.Walkable((int)nx, (int)ny, level))
            {
                paths.MoveTo(this, nx, ny);
                return true;
            }
            turn = -turn;
            return false;
        }

        /// <summary>Whether somebody would hear it.</summary>
        public bool Heard() => World != null && World.Players.Values.Any(p => p.SqDistTo(this) <= CompanyRules.HearRange * CompanyRules.HearRange);

        /// <summary>Whether it may speak now: someone hears, and nobody who would is in a fight.</summary>
        public bool Audience() =>
            World != null && World.Players.Values.Any(p => p.SqDistTo(this) <= CompanyRules.HearRange * CompanyRules.HearRange)
            && World.Players.Values.All(p => p.OutOfCombat || p.SqDistTo(this) > CompanyRules.HearRange * CompanyRules.HearRange);
    }
}
