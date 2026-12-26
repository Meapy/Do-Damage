using System;
using System.Collections.Generic;
using System.Linq;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.logic.behaviors;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Crucible's white bags (tools/build_crucible.py, WHITES; 1% each from its champion):
    // Ferrogrim's Bastion Turret (Mechanic), Nerissa's Tidepearl (Druid), Pyrrhax's Meteor Mortar
    // (Pirate), Chronarch's Coat of Stolen Hours (Blademaster), Vaelith's Final Aria (Bard),
    // Tavrex's Conductor (Sorcerer), Nocthul's Brush (Ninja), Ouroveth's Fang (Summoner)
    // and Mirabel's Marked Deck (Trickster).
    // What each does beyond its numbers, by its <RelicPower>: CrucibleAbility runs when the ability
    // is used (the turret is a Mechanic's turret, Player.Turrets.cs, slamming as Turret.Slam). The numbers here
    // are the ones their tooltips give: change both together.
    partial class Player
    {
        // Vaelith's Final Aria's look (ShowEffect Relic, drawn by the Rust client from 2.6.4:
        // client-rs/app/src/particles/relic.rs, look 48): a verse ringing out from the player to
        // its radius, objectType which verse (0 to 3, the last the crescendo)
        private const int AriaLook = 48;
        private const uint AriaGold = 0xFFFFD24A, AriaViolet = 0xFFC070FF;

        // the verses: (radius, damage), every AriaVerseMs, following the player; the last the
        // crescendo (its tooltip, in build_crucible.py's WHITES, says the same)
        private static readonly (float Radius, int Damage)[] AriaVerses = { (6, 250), (7, 320), (8, 400), (9, 700) };
        private const int AriaVerseMs = 600, AriaCrescendoMs = 3000;

        // Pyrrhax's Meteor Mortar's looks (client-rs relic.rs, looks 49 and 50): the shell's flight
        // from the player to where it lands over `ms`, and a blast (objectType 0 the shell landing,
        // its pool burning `ms`; 1 a meteor falling onto it over `ms`)
        private const int MortarShot = 49, MortarBlast = 50;
        private const uint MortarFire = 0xFFFF6A14;
        private const int MortarFlightMs = 700;
        // the shell: its blast's radius and damage (enemies paralysed for MortarStunMs)
        private const float MortarRadius = 3;
        private const int MortarDamage = 750, MortarStunMs = 1500;
        // then the meteors, one every MortarMeteorEveryMs onto a spot within MortarScatter of the
        // crater, each falling for MortarFallMs (its spot marked) and striking what's within MortarMeteorRadius
        private const int MortarMeteors = 4, MortarMeteorEveryMs = 300, MortarFallMs = 450, MortarMeteorDamage = 280;
        private const float MortarScatter = 3.5f, MortarMeteorRadius = 1.6f;
        // and the pool of slag left in the crater, burning what's in it every MortarPoolEveryMs
        private const int MortarPoolTicks = 6, MortarPoolEveryMs = 500, MortarPoolDamage = 90;
        private const float MortarPoolRadius = 2.5f;

        // the Bastion Turret raised where it lands (look 51, objectType 0, Player.Turrets.cs) and its
        // slam (objectType 1, Turret.cs): every BastionSlamMs, BastionSlamDamage to the enemies
        // within BastionSlamRadius, their armor broken for BastionBrokenMs, the players in it Armored
        public const int BastionLook = 51;
        public const uint BastionIron = 0xFFFF9A2A;
        private const float BastionSlamRadius = 3.5f;
        private const int BastionSlamDamage = 380, BastionSlamMs = 3000, BastionBrokenMs = 2000;

        // Nerissa's Tidepearl (look 52, objectType the wave): waves of the tide rolling out from
        // where its pearl lands, every TideEveryMs, each to TideRadius: TideDamage to enemies, TideHeal to allies
        private const int TideLook = 52, TideWaves = 3, TideEveryMs = 450, TideDamage = 220, TideHeal = 60;
        private const float TideRadius = 5.5f;
        private const uint TideColor = 0xFF46C2B4;

        // Chronarch's Coat of Stolen Hours (look 53): time stops round the blademaster (enemies within
        // HoursRadius slowed, the blademaster hasted, for HoursMs), and the clock's hand sweeps round
        // twice, HoursSweepMs each, cutting each enemy within reach once a sweep for HoursDamage
        private const int HoursLook = 53, HoursMs = 3000, HoursSweeps = 2, HoursSweepMs = 800, HoursSteps = 12, HoursDamage = 320;
        private const float HoursRadius = 6;
        private const uint HoursColor = 0xFF4AF0FF;

        // Tavrex's Conductor (Sorcerer): a cast with no rod standing plants one where it's aimed
        // (ConductorRange at most) for ConductorMs; each cast while it stands also bursts from it,
        // ConductorDamage to the enemies within ConductorRadius, the third its last, ConductorLast and
        // a moment's paralysis (its tooltip, build_crucible.py's WHITES, says the same)
        private const float ConductorRange = 8, ConductorRadius = 5;
        private const int ConductorMs = 6000, ConductorBursts = 3, ConductorDamage = 420, ConductorLast = 900, ConductorStunMs = 1000;
        private Position _conductor;
        private World _conductorWorld;
        private long _conductorUntil;
        private int _conductorLeft;

        private void Conductor(Position aimed, ref TickTime time)
        {
            if (_conductorWorld != World || _conductorLeft <= 0 || time.TotalElapsedMs >= _conductorUntil)
            {
                _conductor = ClampAbilityTarget(aimed, ConductorRange);
                _conductorWorld = World;
                _conductorUntil = time.TotalElapsedMs + ConductorMs;
                _conductorLeft = ConductorBursts;
                Stormspire.Fx(World, Stormspire.Planted, _conductor, 1, Id, ConductorMs, Stormspire.Gold);
                return;
            }
            var last = --_conductorLeft == 0;
            Stormspire.Fx(World, Stormspire.Burst, _conductor, ConductorRadius, Id, color: Stormspire.Gold);
            foreach (var e in EnemiesNear(_conductor.X, _conductor.Y, ConductorRadius))
            {
                RelicDamage(e, last ? ConductorLast : ConductorDamage, ref time, false);
                if (last)
                    e.ApplyConditionEffect(ConditionEffectIndex.Paralyzed, ConductorStunMs);
            }
            if (last)
                Stormspire.Fx(World, Stormspire.Planted, _conductor, 1, Id, 1, Stormspire.Gold); // gone
        }

        // Nocthul's Brush (Ninja): while it's held (NinjaSpeedy) the ninja paints where they run, a
        // dab every BrushGap tiles at most BrushDabs of them, each wet for BrushMs: every BrushEveryMs
        // the enemies within BrushRadius of any take BrushDamage, and allies on it are Speedy. Let go,
        // it throws its star (its tooltip, build_crucible.py's WHITES, says the same)
        private const float BrushRadius = 1.4f, BrushGap = 1.1f;
        private const int BrushMs = 3000, BrushEveryMs = 500, BrushDamage = 130, BrushDabs = 24, BrushSpeedyMs = 1000;
        private readonly System.Collections.Generic.List<(Position At, long Until)> _brush = new();
        private World _brushWorld;
        private long _brushTick;

        private void BrushPaint(ref TickTime time)
        {
            var now = time.TotalElapsedMs;
            if (_brushWorld != World)
            {
                _brush.Clear();
                _brushWorld = World;
            }
            if (HasConditionEffect(ConditionEffectIndex.NinjaSpeedy) && Inventory[1]?.RelicPower == "Brush"
                && (_brush.Count == 0 || this.DistTo(_brush[^1].At.X, _brush[^1].At.Y) >= BrushGap))
            {
                if (_brush.Count >= BrushDabs)
                    _brush.RemoveAt(0);
                var at = new Position(X, Y);
                _brush.Add((at, now + BrushMs));
                Gallery.Fx(World, Gallery.Trail, at, BrushRadius, Id, BrushMs, Gallery.Glow);
            }
            if (_brush.Count == 0)
                return;
            _brush.RemoveAll(b => now >= b.Until);
            if (now < _brushTick)
                return;
            _brushTick = now + BrushEveryMs;
            var struck = new System.Collections.Generic.HashSet<Enemy>();
            foreach (var (at, _) in _brush)
            {
                foreach (var e in EnemiesNear(at.X, at.Y, BrushRadius))
                    struck.Add(e);
                foreach (var p in World.Players.Values)
                    if (!p.Dead && p.DistTo(at.X, at.Y) <= BrushRadius)
                        p.ApplyConditionEffect(ConditionEffectIndex.Speedy, BrushSpeedyMs);
            }
            foreach (var e in struck)
                RelicDamage(e, BrushDamage, ref time, false);
        }

        // The First Climber's Band (a ring for anyone): in a fight, every ClimbMs nothing hurts its
        // wearer is a step up, ClimbSteps at most; each adds ClimbEach percent to their weapon's hits.
        // A blow costs ClimbSlips of them. On the last step they're Speedy, and every ClimbDawn hits
        // the sun comes down on what they struck: ClimbBurst within ClimbReach (its tooltip,
        // build_crucible.py's WHITES, says the same). Out of combat they're back at the foot
        private const int ClimbMs = 3000, ClimbSteps = 10, ClimbSlips = 4, ClimbDawn = 12, ClimbBurst = 900, ClimbShownMs = 5000;
        private const double ClimbEach = 0.025;
        private const float ClimbReach = 2.5f;
        private int _climb, _climbHits;
        private long _climbAt, _climbShown;

        internal static int ClimbAfter(int steps) => Math.Max(0, steps - ClimbSlips);

        private void ClimbTick()
        {
            if (Power(3) != "FirstClimb" || OutOfCombat || Health <= 0)
            {
                if (_climb > 0)
                    ClimbTo(0);
                _climbAt = Now + ClimbMs;
                return;
            }
            if (_climb < ClimbSteps && Now >= _climbAt)
            {
                _climbAt = Now + ClimbMs;
                ClimbTo(_climb + 1);
            }
            else if (_climb > 0 && Now >= _climbShown)
                ClimbTo(_climb);
            if (_climb == ClimbSteps && !HasConditionEffect(ConditionEffectIndex.Speedy))
                ApplyConditionEffect(ConditionEffectIndex.Speedy, 1000);
        }

        // hurt by anything
        private void ClimbSlip()
        {
            if (Power(3) != "FirstClimb")
                return;
            _climbAt = Now + ClimbMs;
            if (_climb > 0)
                ClimbTo(ClimbAfter(_climb));
        }

        private void ClimbTo(int steps)
        {
            var up = steps > _climb;
            _climb = steps;
            _climbShown = Now + ClimbShownMs - 600;
            Summit.Fx(World, Summit.Steps, Here, up && steps == ClimbSteps ? 1 : 0, Id, steps == 0 ? 0 : ClimbShownMs, Summit.Gold, steps);
        }

        // their weapon struck `enemy` for `dmg`
        private void ClimbHit(Enemy enemy, int dmg, ref TickTime time)
        {
            if (_climb == 0 || Power(3) != "FirstClimb")
                return;
            RelicDamage(enemy, Math.Max(1, (int)(dmg * ClimbEach * _climb)), ref time, true);
            if (_climb < ClimbSteps || ++_climbHits < ClimbDawn)
                return;
            _climbHits = 0;
            var at = PosOf(enemy);
            Summit.Fx(World, Summit.Noon, at, ClimbReach, Id, 0, Summit.Gold);
            foreach (var e in EnemiesNear(at.X, at.Y, ClimbReach))
                RelicDamage(e, ClimbBurst, ref time, false);
        }

        // Ouroveth's Fang (Summoner): the first cast calls its wyrmling, a head and a tail that
        // hunt for WyrmlingMs (its behaviours in BehaviorDb.CrucibleUpper.cs); each after sends it
        // diving where it's aimed, WyrmlingReach tiles at most: WyrmlingBite within WyrmlingMaw, its
        // time from the start again. Every bite that lands and every enemy that dies within
        // WyrmlingSmell of it makes it a length longer, WyrmlingMost at most, each WyrmlingGrowth
        // percent to its damage (its tooltip, build_crucible.py's WHITES, says the same)
        public const string WyrmlingHead = "Wyrmling Summon", WyrmlingCoil = "Wyrmling Coil", WyrmlingTail = "Wyrmling Tail";
        private const int WyrmlingMs = 30000, WyrmlingBite = 700, WyrmlingMost = 6, WyrmlingGrowth = 15, WyrmlingDiveMs = 320;
        private const float WyrmlingReach = 9, WyrmlingMaw = 2.5f, WyrmlingSmell = 12;
        private Entity _wyrmling;
        private readonly System.Collections.Generic.List<Entity> _wyrmlingBody = new();
        private int _wyrmlingBase, _wyrmlingLife;

        private bool WyrmlingOut => _wyrmling is { Dead: false } w && w.World != null && w.World == World;

        private void Wyrmling(Position pos, Item item)
        {
            if (!WyrmlingOut)
            {
                _wyrmlingBody.Clear();
                _summons.RemoveAll(s => s.Dead || s.World != World);
                var at = new Position(X, Y);
                _wyrmling = SpawnAlly(WyrmlingHead, at, 0);
                if (_wyrmling == null)
                    return;
                _wyrmlingBase = _wyrmling.AllyDamagePercent = WisAllyPercent(RealmAllyPercent(item));
                _summons.Add(_wyrmling);
                if (WyrmlingLength(WyrmlingTail, _wyrmling) is { } tail)
                    _wyrmlingBody.Add(tail);
                WyrmlingGrow();
                WyrmlingStays();
                return;
            }
            var to = ClampAbilityTarget(pos, WyrmlingReach);
            var head = _wyrmling;
            WyrmlingStays();
            Strike.Glide(head, to, WyrmlingDiveMs, () => { });
            After(WyrmlingDiveMs, (w, t) =>
            {
                if (!WyrmlingOut || _wyrmling != head)
                    return;
                Gallery.Fx(World, Serpent.Bite, to, WyrmlingMaw, Id, (int)(System.Math.Atan2(to.Y - Y, to.X - X) * 1000), Serpent.Glow, Serpent.Look);
                var bit = false;
                foreach (var e in EnemiesNear(to.X, to.Y, WyrmlingMaw))
                {
                    RelicDamage(e, head.AllyDamage(WyrmlingBite), ref t, false);
                    bit = true;
                }
                if (bit)
                    WyrmlingGrow();
            });
        }

        // its time from the start again (whichever timer was running finds it's had more)
        private void WyrmlingStays()
        {
            var (head, life) = (_wyrmling, ++_wyrmlingLife);
            World.StartNewTimer(WyrmlingMs, (w, t) =>
            {
                if (life == _wyrmlingLife && head.World == w)
                    w.LeaveWorld(head); // (its body goes with it: WormSegment)
            });
        }

        private Entity WyrmlingLength(string id, Entity ahead)
        {
            var e = SpawnAlly(id, new Position(ahead.X, ahead.Y), 0);
            if (e is Enemy self)
                self.ParentEntity = ahead as Enemy;
            return e;
        }

        private void WyrmlingGrow()
        {
            var coils = _wyrmlingBody.Count - 1;
            if (!WyrmlingOut || coils < 0 || coils >= WyrmlingMost)
                return;
            // behind the last of its coils, before its tail
            var ahead = coils == 0 ? _wyrmling : _wyrmlingBody[coils - 1];
            if (WyrmlingLength(WyrmlingCoil, ahead) is not Enemy coil)
                return;
            if (_wyrmlingBody[coils] is Enemy tail)
                tail.ParentEntity = coil;
            _wyrmlingBody.Insert(coils, coil);
            _wyrmling.AllyDamagePercent = _wyrmlingBase * (100 + WyrmlingGrowth * coils) / 100;
            Gallery.Fx(World, Serpent.Grew, new Position(_wyrmling.X, _wyrmling.Y), 1.4f, _wyrmling.Id, 0, Serpent.Glow, Serpent.Look);
        }

        // an enemy died (Enemy.Death)
        public void WyrmlingFeeds(Enemy victim)
        {
            if (WyrmlingOut && victim.World == World && victim.ObjectDesc.Enemy && _wyrmling.DistTo(victim.X, victim.Y) <= WyrmlingSmell)
                WyrmlingGrow();
        }

        // Mirabel's Marked Deck (Trickster): one card of each suit, shuffled; each use plays the top
        // one and shows the next over the Trickster's head, so it can be planned for. Hearts heal and
        // clubs quicken whoever is within DeckAllies; diamonds rain where it's aimed; spades put the
        // Trickster there, and burst where they stood, a likeness of them left in it (its tooltip,
        // build_crucible.py's WHITES, says the same)
        private const float DeckAllies = 7, DeckAim = 9, DeckRain = 3, DeckLeap = 7, DeckBurst = 3.5f;
        private const int DeckHeal = 180, DeckRainDamage = 950, DeckRainMs = 450, DeckBuffMs = 4000, DeckBurstDamage = 700, DeckDecoyMs = 2500, DeckShownMs = 20000;
        private readonly List<Suit> _marked = new();

        private void DealMarked(Position aimed, ref TickTime time)
        {
            if (_marked.Count == 0)
                _marked.AddRange(MarkedShuffle(Random.Shared, null));
            var suit = _marked[0];
            _marked.RemoveAt(0);
            if (_marked.Count == 0)
                _marked.AddRange(MarkedShuffle(Random.Shared, suit));
            var here = new Position(X, Y);
            switch (suit)
            {
                case Suit.Hearts:
                case Suit.Clubs:
                    House.Fx(World, House.Purse, here, DeckAllies, Id, 0, suit == Suit.Hearts ? House.Red : 0xFF5CE08C);
                    foreach (var p in World.Players.Values.Where(p => !p.Dead && p.DistTo(X, Y) <= DeckAllies))
                        if (suit == Suit.Hearts)
                            ActivateHealHp(p, DeckHeal, from: this);
                        else
                        {
                            p.ApplyConditionEffect(ConditionEffectIndex.Damaging, DeckBuffMs);
                            p.ApplyConditionEffect(ConditionEffectIndex.Berserk, DeckBuffMs);
                        }
                    break;
                case Suit.Diamonds:
                {
                    var to = ClampAbilityTarget(aimed, DeckAim);
                    Mark(to, DeckRain, DeckRainMs, House.Gold);
                    After(DeckRainMs, (w, t) =>
                    {
                        House.Fx(w, House.Purse, to, DeckRain, 0);
                        foreach (var e in EnemiesNear(to.X, to.Y, DeckRain))
                            RelicDamage(e, DeckRainDamage, ref t, false);
                    });
                    break;
                }
                case Suit.Spades:
                {
                    var to = ClampAbilityTarget(aimed, DeckLeap);
                    var decoy = new Decoy(this, DeckDecoyMs, 0, here, 0);
                    decoy.Move(X, Y);
                    decoy.Z = Z;
                    World.EnterWorld(decoy);
                    House.Fx(World, House.Flutter, here, DeckBurst, Id, 0, House.Violet);
                    foreach (var e in EnemiesNear(X, Y, DeckBurst))
                        RelicDamage(e, DeckBurstDamage, ref time, false);
                    if (World.IsPassable(to.X, to.Y))
                        TeleportPosition(time, to, true);
                    break;
                }
            }
            House.Fx(World, House.Suit, here, 1, Id, DeckShownMs, House.Gold, (int)_marked[0]);
        }

        // the four, shuffled, never beginning with the one just played
        internal static List<Suit> MarkedShuffle(Random rng, Suit? last)
        {
            var four = new[] { Suit.Hearts, Suit.Diamonds, Suit.Clubs, Suit.Spades }.OrderBy(_ => rng.Next()).ToList();
            if (four[0] == last)
                (four[0], four[3]) = (four[3], four[0]);
            return four;
        }

        private void CrucibleAbility(Position pos, ref TickTime time)
        {
            if (World == null)
                return;
            var item = Inventory[1];
            switch (item?.RelicPower)
            {
                // a Bard's song (the item's Ballad): the aria is its Finale (FinalAria, from
                // Player.Ballad.cs)
                case "FinalAria":
                    break;
                // the scepter's lightning is its own Lightning; then the rod
                case "Conductor":
                    Conductor(pos, ref time);
                    break;
                // the brush paints while it's held (BrushPaint, from Player.Effects.cs)
                case "Brush":
                    break;
                case "Wyrmling":
                    Wyrmling(pos, item);
                    break;
                case "MarkedDeck":
                    DealMarked(pos, ref time);
                    break;
                // the shell arcs to where it's aimed (9 tiles at most), its landing marked; it
                // bursts, meteors rain round the crater, and a pool of slag burns on in it
                // the turret is the item's BuildTower (Player.Turrets.cs), raised where it lands
                case "BastionTurret":
                    break;
                // (Nerissa's Tidepearl is a Druid's pearl, its TidePearl; its tide rolls out where
                // it lands: NerissaTide, from Player.TidePearls.cs)
                // the jacket's buffs are its own Activates; then the stolen hours
                case "StolenHours":
                {
                    var at = new Position(X, Y);
                    MortarFx(HoursLook, at, HoursRadius, HoursSweeps * HoursSweepMs, color: HoursColor);
                    ApplyConditionEffect(ConditionEffectIndex.Speedy, HoursMs);
                    foreach (var e in EnemiesNear(X, Y, HoursRadius))
                        e.ApplyConditionEffect(ConditionEffectIndex.Slowed, HoursMs);
                    // the hand, from 12 o'clock (north) clockwise: step k cuts the sector it crosses
                    for (var sweep = 0; sweep < HoursSweeps; sweep++)
                        for (var k = 0; k < HoursSteps; k++)
                        {
                            var step = k;
                            After(sweep * HoursSweepMs + (k + 1) * HoursSweepMs / HoursSteps, (w, t) => HoursCut(at, step, ref t));
                        }
                    break;
                }
                case "MeteorMortar":
                {
                    var to = ClampAbilityTarget(pos, 9);
                    MortarFx(MortarShot, to, 0, MortarFlightMs);
                    Mark(to, MortarRadius, MortarFlightMs, MortarFire);
                    After(MortarFlightMs, (w, t) => MortarLands(to, ref t));
                    break;
                }
            }
        }

        private void MortarFx(int look, Position at, float radius, int ms, int objectType = 0, uint color = MortarFire) =>
            World?.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = Id, Pos1 = at, Pos2 = new Position(radius, look),
                Color = new ARGB(color), Duration = ms, ObjectType = (ushort)objectType, SourceId = Id,
            }, ref at);

        private void NerissaTide(Position at, ref TickTime time)
        {
            for (var i = 0; i < TideWaves; i++)
            {
                var wave = i;
                if (wave == 0)
                    TideWave(at, wave, ref time);
                else
                    After(wave * TideEveryMs, (w, t) => TideWave(at, wave, ref t));
            }
        }

        private void TideWave(Position at, int wave, ref TickTime time)
        {
            if (World == null || Dead)
                return;
            MortarFx(TideLook, at, TideRadius, 0, wave, TideColor);
            foreach (var e in EnemiesNear(at.X, at.Y, TideRadius))
                RelicDamage(e, TideDamage, ref time, false);
            foreach (var p in World.Players.Values)
                if (!p.Dead && p.DistTo(at.X, at.Y) <= TideRadius)
                    ActivateHealHp(p, TideHeal);
            HealTurrets(at.X, at.Y, TideRadius, TideHeal);
        }

        // the hand's step `step` (of HoursSteps, from north clockwise): the enemies within reach in
        // the sector it has just crossed
        private void HoursCut(Position at, int step, ref TickTime time)
        {
            if (World == null)
                return;
            var width = 360.0 / HoursSteps;
            foreach (var e in EnemiesNear(at.X, at.Y, HoursRadius))
            {
                // degrees clockwise from north (y grows southward)
                var deg = (Math.Atan2(e.X - at.X, -(e.Y - at.Y)) * 180 / Math.PI + 360) % 360;
                if (deg >= step * width && deg < (step + 1) * width)
                    RelicDamage(e, HoursDamage, ref time, false);
            }
        }

        private void MortarLands(Position at, ref TickTime time)
        {
            var poolMs = MortarPoolTicks * MortarPoolEveryMs;
            MortarFx(MortarBlast, at, MortarRadius, poolMs);
            Crucible.ShakeNear(World, at);
            foreach (var e in EnemiesNear(at.X, at.Y, MortarRadius))
            {
                RelicDamage(e, MortarDamage, ref time, false);
                if (!e.Dead)
                    e.ApplyConditionEffect(ConditionEffectIndex.Paralyzed, MortarStunMs);
            }
            for (var i = 0; i < MortarMeteors; i++)
            {
                var a = Random.Shared.NextDouble() * Math.PI * 2;
                var d = MortarScatter * Math.Sqrt(0.25 + 0.75 * Random.Shared.NextDouble());
                var spot = new Position(at.X + (float)(Math.Cos(a) * d), at.Y + (float)(Math.Sin(a) * d));
                After(250 + i * MortarMeteorEveryMs, (w, t) =>
                {
                    Mark(spot, MortarMeteorRadius, MortarFallMs, MortarFire);
                    MortarFx(MortarBlast, spot, MortarMeteorRadius, MortarFallMs, 1);
                });
                After(250 + i * MortarMeteorEveryMs + MortarFallMs, (w, t) =>
                {
                    foreach (var e in EnemiesNear(spot.X, spot.Y, MortarMeteorRadius))
                        RelicDamage(e, MortarMeteorDamage, ref t, false);
                });
            }
            for (var n = 1; n <= MortarPoolTicks; n++)
                After(n * MortarPoolEveryMs, (w, t) =>
                {
                    foreach (var e in EnemiesNear(at.X, at.Y, MortarPoolRadius))
                        RelicDamage(e, MortarPoolDamage, ref t, false);
                });
        }

        // Vaelith's Final Aria: its four verses, one every AriaVerseMs, following the Bard.
        private void FinalAria(ref TickTime time)
        {
            for (var i = 0; i < AriaVerses.Length; i++)
            {
                var verse = i;
                if (verse == 0)
                    AriaVerse(verse, ref time);
                else
                    After(verse * AriaVerseMs, (w, t) => AriaVerse(verse, ref t));
            }
        }

        private void AriaVerse(int verse, ref TickTime time)
        {
            if (World == null || Dead)
                return;
            var (radius, damage) = AriaVerses[verse];
            var last = verse == AriaVerses.Length - 1;
            var at = new Position(X, Y);
            World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = Id, Pos1 = at, Pos2 = new Position(radius, AriaLook),
                Color = new ARGB(last ? AriaViolet : AriaGold), Duration = last ? AriaCrescendoMs : 0, ObjectType = (ushort)verse, SourceId = Id,
            }, ref at);
            foreach (var e in EnemiesNear(X, Y, radius))
            {
                RelicDamage(e, damage, ref time, false);
                if (last && !e.Dead)
                    e.ApplyConditionEffect(ConditionEffectIndex.ArmorBroken, AriaCrescendoMs);
            }
            if (!last)
                return;
            foreach (var p in World.Players.Values)
                if (!p.Dead && p.DistTo(X, Y) <= radius)
                    p.ApplyConditionEffect(ConditionEffectIndex.Berserk, AriaCrescendoMs);
        }
    }
}
