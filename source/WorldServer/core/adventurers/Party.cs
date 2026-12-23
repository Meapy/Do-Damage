using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds;

namespace WorldServer.core.adventurers
{
    /// <summary>
    /// Some of the Lantern Company playing together in one world: out in Realm 2 (RealmCompany) or
    /// with a player in a dungeon (Band). What's here is how one of them keeps up with somebody,
    /// teleports, circles and shoots a monster, and helps the players by them. What they may take off
    /// a monster is each party's own (Share), by CompanyRules' numbers. Whatever a player has hit is
    /// still the player's: the shares of its loot are of the players' damage alone (DamageCounter),
    /// and a kill the Company finishes pays out as if the player had.
    /// </summary>
    public abstract class Party
    {
        protected sealed class Member
        {
            public Adventurer Entity;
            public List<(float X, float Y)> Path = new List<(float X, float Y)>();
            public Enemy Foe;
            public float Shot = 0.6f, Turn, TurnIn, Reach;      // Turn: which way it circles, 1 or -1
            public float SearchIn, LookIn, Cast = 4, HelpIn = 3;
            public float Stuck, Off = float.MaxValue;           // no nearer whoever it follows for so long
            public float Wait, StayFor;
            public Func<(float X, float Y, float Z)?> JumpTo;   // about to teleport there
            public float JumpIn;

            public int Who => Entity.Who;
        }

        protected readonly World World;
        protected readonly Company Company;
        protected readonly WalkPaths Paths;
        protected readonly CompanyTalk Talk = new CompanyTalk();
        protected readonly Dictionary<int, Member> Members = new Dictionary<int, Member>();
        protected TickTime Time;
        private bool _searched;         // one path a tick
        private float _warnIn;

        protected Party(World world)
        {
            World = world;
            Company = world.GameServer.Company;
            Paths = new WalkPaths(world);
        }

        /// <summary>Whether they may shoot at it now.</summary>
        protected abstract bool Fair(Enemy foe);

        /// <summary>What a shot takes off it, and how far down they may take it.</summary>
        protected abstract (int Hit, int Floor) Share(Enemy foe, float cadence);

        /// <summary>One of them has finished a monster.</summary>
        protected virtual void Killed(Member m, bool players)
        {
        }

        protected void Begin(ref TickTime time)
        {
            Time = time;
            _searched = false;
            _warnIn -= time.DeltaTime;
            Talk.Tick(time.DeltaTime);
        }

        protected string Names() => List(Members.Keys);

        public static string List(IEnumerable<int> who)
        {
            var names = who.Select(w => Company.Names[w]).ToArray();
            return names.Length < 2 ? string.Concat(names) : string.Join(", ", names[..^1]) + " and " + names[^1];
        }

        // ---- coming and going

        protected Member Add(int who, (float X, float Y, float Z) at)
        {
            var e = new Adventurer(World.GameServer, who);
            e.Move(at.X, at.Y);
            e.Z = at.Z;
            World.EnterWorld(e);
            // (its flash once everyone has it)
            World.StartNewTimer(300, (w, t) => e.Flash());
            return Members[who] = new Member { Entity = e, Turn = Random.Shared.Next(2) == 0 ? 1 : -1 };
        }

        protected void Remove(int who)
        {
            if (!Members.Remove(who, out var m) || m.Entity.World == null)
                return;
            m.Entity.Flash();
            World.LeaveWorld(m.Entity);
        }

        protected static bool Here(Player p, World world) => p != null && p.World == world && !p.Dead && !p.Ghost && p.Client?.Account != null;

        /// <summary>All of them teleport to a player, one after another, as people do.</summary>
        protected void JumpTo(Player player)
        {
            var n = 0;
            foreach (var m in Members.Values.OrderBy(_ => Random.Shared.Next()))
            {
                var angle = m.Who * MathF.PI / 4;
                Jump(m, () => Here(player, World) ? Near(player, 3, angle) : null, 0.3f + 0.7f * n++ + (float)Random.Shared.NextDouble() * 0.5f);
            }
        }

        protected static void Jump(Member m, Func<(float X, float Y, float Z)?> to, float after)
        {
            m.JumpTo = to;
            m.JumpIn = after;
            m.Foe = null;
            m.Path.Clear();
        }

        // whether it's busy teleporting
        protected bool Jumping(Member m, float dt)
        {
            if (m.JumpTo == null)
                return false;
            m.JumpIn -= dt;
            if (m.JumpIn <= 0)
            {
                if (m.JumpTo() is { } at)
                    Land(m, at);
                m.JumpTo = null;
            }
            return true;
        }

        protected void Land(Member m, (float X, float Y, float Z) at)
        {
            m.Path.Clear();
            m.SearchIn = m.Stuck = 0;
            m.Off = float.MaxValue;
            m.Entity.Jump(Time, Paths, at.X, at.Y, at.Z);
        }

        // ground about that far from somebody, that can be walked to them from
        protected (float X, float Y, float Z)? Near(Entity about, float far, float angle)
        {
            var at = ((int)about.X, (int)about.Y);
            if (Paths.LevelOf(at.Item1, at.Item2, about.Z) is not { } level)
                return null;
            var searches = 0;
            for (var i = 0; i < 16 && searches < 4; i++)
            {
                var a = angle + (i % 2 == 0 ? 1 : -1) * i * 0.4f;
                var d = Math.Max(1.5f, far - i / 6 * 1.2f);
                var to = ((int)MathF.Floor(about.X + MathF.Cos(a) * d), (int)MathF.Floor(about.Y + MathF.Sin(a) * d));
                if (to == at || !Paths.Walkable(to.Item1, to.Item2, level))
                    continue;
                searches++;
                if (Paths.Find(to, level, at, level, (int)far + 5) != null)
                    return (to.Item1 + 0.5f, to.Item2 + 0.5f, about.Z);
            }
            // whoever it is stands where nobody walks (water, a pool): right by them
            return (about.X, about.Y, about.Z);
        }

        protected float NearestPlayer(float x, float y)
        {
            var best = float.MaxValue;
            foreach (var p in World.Players.Values)
                best = Math.Min(best, (float)p.DistTo(x, y));
            return best;
        }

        // ---- walking

        protected void WalkTo(Member m, float x, float y, float? z, float speed, float dt, int within = 32)
        {
            m.SearchIn -= dt;
            if (m.SearchIn <= 0 && !_searched)
            {
                _searched = true;
                m.SearchIn = 0.6f + (float)Random.Shared.NextDouble() * 0.3f;
                m.Path = Paths.To(m.Entity, x, y, z, within) ?? new List<(float X, float Y)>();
            }
            if (m.Path.Count > 0)
                Paths.Step(m.Entity, m.Path, speed * dt);
        }

        // By somebody's side, each in its own place; one that can't get there, or is far behind,
        // teleports.
        protected void Follow(Member m, Entity to, float dt)
        {
            var e = m.Entity;
            var off = (float)e.DistTo(to);
            if (off > CompanyRules.LostAt)
            {
                Rejoin(m, to);
                return;
            }
            var beside = 2 + m.Who % 4 * 0.6f;
            if (off <= beside + 0.6f)
            {
                m.Path.Clear();
                m.Stuck = 0;
                m.Off = off;
                return;
            }
            if (off > beside + 1.5f || m.Path.Count > 0)
            {
                var a = m.Who * 2.4f;
                var (x, y) = (to.X + MathF.Cos(a) * 1.6f, to.Y + MathF.Sin(a) * 1.6f);
                if (Paths.LevelOf((int)to.X, (int)to.Y, to.Z) is not { } level || !Paths.Walkable((int)x, (int)y, level))
                    (x, y) = (to.X, to.Y);
                WalkTo(m, x, y, to.Z, CompanyRules.Pace(off), dt);
            }
            if (off < m.Off - 0.2f)
            {
                m.Stuck = 0;
                m.Off = off;
            }
            else
                m.Stuck += dt;
            if (m.Stuck > CompanyRules.StuckS && off > beside + 1.5f)
                Rejoin(m, to);
        }

        private void Rejoin(Member m, Entity to)
        {
            m.Foe = null;
            if (Near(to, 3, m.Who * MathF.PI / 4) is { } at)
                Land(m, at);
        }

        // ---- fighting

        /// <summary>A monster that can be hurt just now.</summary>
        protected static bool Hurts(Enemy e) => !e.Dead && e.World != null && e.ObjectDesc.Enemy && !e.ObjectDesc.Invincible && e.MaxHealth > 0
            && !e.HasConditionEffect(ConditionEffectIndex.Invincible) && !e.HasConditionEffect(ConditionEffectIndex.Invulnerable)
            && !e.HasConditionEffect(ConditionEffectIndex.Stasis);

        protected static bool HitByPlayers(Enemy e) => e.DamageCounter.TotalDamage > 0;

        protected static bool Boss(Enemy e) => e.ObjectDesc.Quest || e.ObjectDesc.Encounter || e.ObjectDesc.Hero || e.PartOf != null;

        protected Enemy Prey(Entity from, float reach, Func<Enemy, bool> which = null)
        {
            Enemy best = null;
            foreach (var entity in World.EnemiesCollision.HitTest(from.X, from.Y, reach))
                if (entity is Enemy foe && foe.DistTo(from) is var d && d < reach && Hurts(foe) && Fair(foe) && (which == null || which(foe)))
                    (best, reach) = (foe, (float)d);
            return best;
        }

        // no wall between them
        protected bool Clear(Entity from, Entity to)
        {
            var d = (float)from.DistTo(to);
            for (var s = 1f; s < d - 0.5f; s += 0.6f)
            {
                var (x, y) = (from.X + (to.X - from.X) / d * s, from.Y + (to.Y - from.Y) / d * s);
                if (World.Map.Contains((int)x, (int)y) && World.Levels == null
                    && World.Map[(int)x, (int)y] is { ObjType: not 0, ObjDesc: { } desc } && (desc.FullOccupy || desc.EnemyOccupySquare))
                    return false;
            }
            return true;
        }

        /// <summary>To within reach of it, round it and in and out, shooting.</summary>
        protected void Engage(Member m, Enemy foe, float dt)
        {
            var e = m.Entity;
            var range = Company.Range(m.Who);
            var d = (float)foe.DistTo(e);
            if (d > range + 5 || !Clear(e, foe))
            {
                WalkTo(m, foe.X, foe.Y, foe.Z, CompanyRules.TravelSpeed, dt);
                return;
            }
            m.Path.Clear();
            Dodge(m, foe, range, dt);
            m.Shot -= dt;
            if (m.Shot > 0 || d > range + 2)
                return;
            m.Shot = Company.Cadence(m.Who) * (0.9f + (float)Random.Shared.NextDouble() * 0.25f);
            // (a hand's shake in it)
            e.Shoot(MathF.Atan2(foe.Y - e.Y, foe.X - e.X) + ((float)Random.Shared.NextDouble() - 0.5f) * 0.12f);
            Hit(m, foe);
        }

        private void Hit(Member m, Enemy foe)
        {
            // a Hard Mode character's fight is its own
            foreach (var p in foe.DamageCounter.GetHitters().Keys)
                if (p?.IsHardMode == true)
                    return;
            var (hit, floor) = Share(foe, Company.Cadence(m.Who));
            var players = HitByPlayers(foe);
            // nobody's: gone with no death in the open realm, but a dungeon goes by its monsters' deaths
            if (players || World is not worlds.impl.RealmWorld ? foe.Strike(ref Time, hit, floor) : foe.Wear(hit, floor))
                Killed(m, players);
        }

        // Round a foe as a player goes: in and out, one way and then the other, and not on top of a friend.
        private void Dodge(Member m, Enemy foe, float range, float dt)
        {
            m.TurnIn -= dt;
            if (m.TurnIn <= 0)
            {
                m.TurnIn = 0.8f + (float)Random.Shared.NextDouble() * 2.2f;
                if (Random.Shared.NextDouble() < 0.6)
                    m.Turn = -m.Turn;
                m.Reach = (float)Random.Shared.NextDouble() * Math.Min(1.8f, range * 0.35f);
            }
            var by = Members.Values.FirstOrDefault(o => o != m && o.Entity.DistTo(m.Entity) < 0.9f);
            if (by != null && m.Who < by.Who && by.Turn == m.Turn)
                m.Turn = -m.Turn;
            m.Entity.Circle(Paths, foe, range - m.Reach, CompanyRules.DodgeSpeed * dt, ref m.Turn);
            if (Company.Casts(m.Who) is { } color)
            {
                m.Cast -= dt;
                if (m.Cast <= 0)
                {
                    m.Cast = 6 + (float)Random.Shared.NextDouble() * 4;
                    m.Entity.Cast(color, foe);
                }
            }
        }

        // ---- with a player

        /// <summary>By a player's side, at whatever the player is at.</summary>
        protected void Accompany(Member m, Player leader, float dt)
        {
            var off = (float)m.Entity.DistTo(leader);
            m.LookIn -= dt;
            if (m.Foe != null && (off > CompanyRules.Leash || !Hurts(m.Foe) || !Fair(m.Foe) || m.Foe.DistTo(leader) > CompanyRules.Leash))
                m.Foe = null;
            if (m.Foe == null && m.LookIn <= 0 && off < CompanyRules.Leash)
            {
                m.LookIn = 0.3f + (float)Random.Shared.NextDouble() * 0.5f;     // it takes a moment to see it
                m.Foe = Prey(m.Entity, CompanyRules.FightReach, f => f.DistTo(leader) < CompanyRules.FightReach + 1);
            }
            Support(m, dt);
            if (m.Foe != null)
                Engage(m, m.Foe, dt);
            else
                Follow(m, leader, dt);
        }

        /// <summary>What they do for the players by them: Oda mends, Dorrin's shout and Bram's shield in a
        /// fight; and a word for one who's nearly dead.</summary>
        protected void Support(Member m, float dt)
        {
            m.HelpIn -= dt;
            if (m.HelpIn > 0)
                return;
            m.HelpIn = 0.5f;
            var by = World.Players.Values.Where(p => Here(p, World) && !p.IsHardMode && p.DistTo(m.Entity) < CompanyRules.HelpReach).ToArray();
            if (by.Length == 0)
                return;
            if (_warnIn <= 0 && by.FirstOrDefault(p => !p.OutOfCombat && p.Health < p.Stats[0] * CompanyRules.LowHealth) != null)
            {
                _warnIn = CompanyRules.WarnEveryS;
                Talk.Say(m.Entity, CompanyLines.When.Hurt, now: true);
            }
            switch (m.Who)
            {
                case Company.Oda:
                    var hurt = by.Where(p => p.Health < p.Stats[0] * 0.85f && !p.HasConditionEffect(ConditionEffectIndex.Sick))
                        .OrderBy(p => p.Health / (float)p.Stats[0]).FirstOrDefault();
                    if (hurt == null)
                        return;
                    m.HelpIn = CompanyRules.HealEveryS;
                    m.Entity.Ring(0xFFFFFFFF, 4);
                    Player.ActivateHealHp(hurt, CompanyRules.Heals(hurt.Stats[0]));
                    return;
                case Company.Dorrin:
                case Company.Bram:
                    var fighting = by.Where(p => !p.OutOfCombat).ToArray();
                    if (fighting.Length == 0 || m.Foe == null)
                        return;
                    m.HelpIn = CompanyRules.ShoutEveryS;
                    m.Entity.Ring(m.Who == Company.Dorrin ? 0xFFFF5030 : 0xFF6FA8FF, CompanyRules.HelpReach);
                    foreach (var p in fighting)
                        p.ApplyConditionEffect(m.Who == Company.Dorrin ? ConditionEffectIndex.Berserk : ConditionEffectIndex.Armored, CompanyRules.ShoutMs);
                    return;
            }
        }

        // two friends by each other, or one to itself
        protected void Chatter(Member m)
        {
            if (!Talk.Ready || m.Foe != null)
                return;
            var other = Members.Values.FirstOrDefault(o => o != m && o.Foe == null && o.Entity.DistTo(m.Entity) < 6 && CompanyLines.Between(m.Who, o.Who).Length > 0);
            if (other != null && Random.Shared.NextDouble() < 0.6)
                Talk.Chat(m.Entity, other.Entity);
            else
                Talk.Say(m.Entity, CompanyLines.When.Idle);
        }

        protected string Where() => string.Join(", ", Members.Values.Select(m =>
            $"{Company.Names[m.Who]} ({m.Entity.X:0}, {m.Entity.Y:0}{(m.Foe != null ? $", at {m.Foe.ObjectDesc.IdName} {m.Foe.Health}/{m.Foe.MaxHealth}" : "")})"));
    }
}
