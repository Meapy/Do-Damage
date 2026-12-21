using System;
using System.Linq;
using WorldServer.core.net.datas;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// One of the Lantern Company (SETUP-LOCAL.md, "The Lantern Company"; drawn by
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

        /// <summary>Whether any player is close enough to see it, or a spot it means to stand on.</summary>
        public static bool Watched(worlds.World world, float x, float y, float margin = 4) =>
            world.Players.Values.Any(p => p.DistTo(x, y) <= Math.Max(p.SightRadius, 15) + margin);

        /// <summary>Whether it may speak now: someone hears, and nobody who would is in a fight.</summary>
        public bool Audience() =>
            World != null && World.Players.Values.Any(p => p.SqDistTo(this) <= CompanyRules.HearRange * CompanyRules.HearRange)
            && World.Players.Values.All(p => p.OutOfCombat || p.SqDistTo(this) > CompanyRules.HearRange * CompanyRules.HearRange);
    }
}
