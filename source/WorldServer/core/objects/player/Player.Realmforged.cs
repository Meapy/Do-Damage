using System;
using System.Collections.Generic;
using System.Linq;
using Shared.database.character.inventory;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.core.worlds.impl;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Realmforged items (Shared/resources/RealmLines.cs, tools/build_realm_lines.py): each in the
    // form its forger chose at the Realmforge (ItemData.Form), tempered up to rank V (ItemData.Temper).
    //
    // - Tempering: a weapon does TemperDamage% more a rank (its shots, through ImprintShot.Realm, as
    //   the Rust client works them out); an ability TemperAbility% more of what it does (its damage,
    //   heals and shields: ActivateEffect.Scaled, and its own shots) for a mana point less a rank.
    //   Rank III (AwakenedAt) awakens the form's power: the numbers marked "awakened" below.
    // - The Realm Bond: in a realm (RealmWorld: the realm and Realm 2), a Realmforged weapon does
    //   BondDamage% more, and every form's power BondPower% more (its numbers: Bonded).
    // - The Chronicle: the event bosses, gods and realm closes each Realmforged item worn has helped
    //   with (RealmChronicle), which its tooltip shows with the milestones' titles.
    //
    // Each form's power works on its class's own ability, through a hook in that class's file
    // (Player.Flow.cs, Ward.cs, TidePearls.cs, Turrets.cs, Judgement.cs, Ballad.cs, Forcefield.cs)
    // or on the hits of the item's shots (EnemyHit: RealmHit, RealmAbilityHit, RealmAllyHit).
    public partial class Player
    {
        // the looks' colours
        private const uint CubeBlue = 0xFF60C8FF, TesseractViolet = 0xFFB070FF, SandGold = 0xFFE8C068,
            CoinGold = 0xFFFFD040, EyeViolet = 0xFFC890FF, CrystalBlue = 0xFF9FE8FF, SpectreGreen = 0xFF90FFC8,
            ShellTeal = 0xFF80E0D0, BoneWhite = 0xFFE8E0C8, BrandRed = 0xFFFF4030, JadeGreen = 0xFF50E090,
            GarnetRed = 0xFFD02848, ScaleRed = 0xFFE05030, SentryCyan = 0xFF60F0FF, HoneyGold = 0xFFFFC830,
            StarWhite = 0xFFFFF4C0, SporeGreen = 0xFF9AD040, RimeBlue = 0xFFB8E8FF, NightBlue = 0xFF7868D8,
            StoneViolet = 0xFFA496EC, CureGreen = 0xFF96E250, LanternOrange = 0xFFFF9828, TitanBlue = 0xFF5AC8FF;

        // each line's colour, by its core: the Realmforge's sparks and its materials' flight
        private static readonly Dictionary<string, uint> LineColors = new Dictionary<string, uint>
        {
            ["Cube Fragment"] = CubeBlue, ["Pentaract Iris"] = EyeViolet, ["Lost Crystal"] = CrystalBlue,
            ["Spectral Plank"] = SpectreGreen, ["Sphinx Scarab"] = SandGold, ["Hermit Shell"] = ShellTeal,
            ["Shrine Ember"] = 0xFFFF9A40, ["Jade Sliver"] = JadeGreen, ["Dragon Scale"] = ScaleRed,
            ["Sentry Core"] = SentryCyan, ["Royal Honeycomb"] = HoneyGold, ["Gilded Coin"] = CoinGold,
            ["Starborn Fragment"] = StarWhite, ["Blight Spore"] = SporeGreen, ["Rime Crystal"] = RimeBlue,
            ["Plague Phial"] = CureGreen, ["Grinning Seed"] = LanternOrange, ["Kaiju Scute"] = TitanBlue,
        };

        public static uint LineColor(RealmLine line) =>
            line != null && LineColors.TryGetValue(line.Core, out var c) ? c : StoneViolet;

        // The looks of the realm's signature items' powers (ShowEffect Relic, drawn by the Rust
        // client: client-rs/app/src/particles/realm.rs, the same numbers and what each kind means)
        private enum RealmLook : byte
        {
            Cubes = 81, Tesseract = 82, Eye = 83, Guard = 84, Field = 85, Haunt = 86, Gunner = 87, Sand = 88,
            Coin = 89, TidePull = 90, Bone = 91, Jade = 92, Scales = 93, Breath = 94, Sentry = 95, Bees = 96,
            Jelly = 97, Star = 98, Night = 99, Spore = 100, Frost = 101, Forge = 102, Loot = 103,
            Cure = 127, Lantern = 128, Titan = 129,
        }

        // on: the object it follows or flies to; at: where it is (or starts); kind: what it is (the
        // look's own numbers, realm.rs)
        private void RealmFx(RealmLook look, Entity on, Position at, float radius, uint color, int ms = 0, int kind = 0)
        {
            if (World == null)
                return;
            World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic, TargetObjectId = (on ?? this).Id, Pos1 = at,
                Pos2 = new Position(radius, (int)look), Color = new ARGB(color), Duration = ms,
                ObjectType = (ushort)Math.Clamp(kind, 0, ushort.MaxValue), SourceId = Id,
            }, ref at);
        }

        // a heading in whole degrees, 0 to 359, as the looks take it
        private static int Degrees(float radians) => ((int)MathF.Round(radians * 180 / MathF.PI) % 360 + 360) % 360;

        // how long a look takes to fly from one place to another (a cube, a bolt, a bee), so the
        // damage lands when it does
        private static int FlightMs(Position from, Position to, int least = 120) =>
            least + (int)(MathF.Sqrt((to.X - from.X) * (to.X - from.X) + (to.Y - from.Y) * (to.Y - from.Y)) * 45);

        // the Realmforge at work on this player (RealmforgeHandler): action, the item it made or
        // changed, the slot it's in
        public void RealmForgeFx(byte action, ushort made, byte slot)
        {
            if (!GameServer.Resources.GameData.Items.TryGetValue(made, out var item))
                return;
            var rank = slot < Inventory.Length && Inventory[slot]?.ObjectType == made ? Inventory.Data[slot]?.TemperRank ?? 0 : 0;
            RealmFx(RealmLook.Forge, this, Here, 1.2f, LineColor(RealmLines.OfItem(item.ObjectId)), 1400, action + 16 * rank);
        }

        // ---- the item and its form ----

        // the Realmforged item in this slot (0 weapon, 1 ability): its line, form and temper
        private (RealmLine Line, int Form, int Temper)? Realm(int slot)
        {
            if (slot < 0 || slot >= Inventory.Length)
                return null;
            var item = Inventory[slot];
            if (item == null || !item.Realmforged)
                return null;
            var line = RealmLines.OfItem(item.ObjectId);
            if (line == null)
                return null;
            var data = Inventory.Data[slot];
            return (line, data?.FormIndex ?? 0, data?.TemperRank ?? 0);
        }

        // the form's power of the Realmforged item in this slot, or null
        private string RealmPower(int slot) => Realm(slot) is { } r ? r.Line.Forms[r.Form] : null;

        private bool RealmAwakened(int slot) => Realm(slot) is { } r && RealmLines.Awakened(r.Temper);

        // in a realm: the Realm Bond holds
        public bool InRealm => World is RealmWorld;

        // a power's number, with the Realm Bond in a realm
        private int Bonded(int n) => RealmLines.Power(n, InRealm);

        private int BondedMs(int ms) => RealmLines.Power(ms, InRealm);

        // the weapon's shots: its temper, the Bond, and the awakened Tesseract's reach
        private ImprintShot RealmWeaponShot =>
            Realm(0) is { } r
                ? ImprintShot.Realm(Inventory[0], r.Temper, InRealm,
                    r.Line.Forms[r.Form] == "Tesseract" && RealmLines.Awakened(r.Temper) ? 5 : 0)
                : ImprintShot.None;

        // the ability's own shots (a star, the blades, a cannonball): its temper, and its form's cut
        // (a Shiny one's power on top)
        private ImprintShot RealmAbilityShot =>
            (Realm(1) is { } r
                ? ImprintShot.Percent(RealmLines.AbilityPercent(r.Temper) * FormShotPercent(r.Line.Forms[r.Form]) / 100)
                : ImprintShot.None).Shined(ShinyAt(1, ShinyRolls.Power), 0, 0);

        // its summons' and turret's hits (Entity.AllyDamagePercent), tempered as its own shots are
        private int RealmAllyPercent(Item item) =>
            ShinyPowered(item, item.Realmforged && Inventory[1] == item && Realm(1) is { } r ? RealmLines.AbilityPercent(r.Temper) : 100);

        // the forms that pay for their power with their ability's own shots
        private static int FormShotPercent(string power) => power switch
        {
            "GhostCrew" => 95,          // 760-840 for the second ball
            "DragonsBreath" => 94,      // 490-550 for the burn
            _ => 100,
        };

        // the weapon's shots pierce armour unless the form says otherwise (the Lion's Pounce trades it
        // for its finishing blow; the Rust client works it out the same, combat.rs)
        public bool RealmPierces(bool desc) => desc && RealmPower(0) != "LionsPounce";

        // a tempered ability's mana cost
        // (nothing while the Arena's Overcharge lasts, Player.ArenaPowers.cs)
        private int MpCostOf(Item item, int slot) =>
            slot == 1 && Overcharged ? 0 :
            slot == 1 && Inventory[1] == item
                ? ShinyRolls.MpCost(Realm(1) is { } r ? RealmLines.MpCost(item.MpCost, r.Temper) : item.MpCost, ShinyAt(1, ShinyRolls.Mana))
                : item.MpCost;

        // The ability's effects as this one does them: tempered, and as its form changes them.
        // (and a Shiny one's power: Player.Shiny.cs)
        private IEnumerable<ActivateEffect> RealmEffects(Item item, int slot) =>
            ShinyEffects(item, slot, slot != 1 || !item.Realmforged || Realm(1) is not { } r
                ? item.ActivateEffects
                : RealmEffectsOf(item, r.Line.Forms[r.Form], r.Temper));

        /// <summary>A Realmforged ability's effects in this form (its power) at this temper rank.</summary>
        public static List<ActivateEffect> RealmEffectsOf(Item item, string power, int temper)
        {
            var awake = RealmLines.Awakened(temper);
            var pct = RealmLines.AbilityPercent(temper);
            var effects = new List<ActivateEffect>();
            foreach (var e in item.ActivateEffects)
            {
                // the Crystal Wall stands in for the coat's defense aura
                if (power == "CrystalWall" && e.Effect == ActivateEffects.StatBoostAura)
                    continue;
                var eff = e.Scaled(pct);
                switch (power)
                {
                    case "AllSeeing" when e.Effect == ActivateEffects.Forcefield:
                        eff = eff.With(nameof(ActivateEffect.Amount), eff.Amount * 13 / 15);
                        break;
                    case "TidePull" when e.Effect == ActivateEffects.TidePearl:
                        eff = eff.With(nameof(ActivateEffect.TotalDamage), eff.TotalDamage * 15 / 16)
                            .With(nameof(ActivateEffect.PulseDamage), eff.PulseDamage * 15 / 16);
                        if (awake)
                            eff = eff.With(nameof(ActivateEffect.Radius), 4.5f);
                        break;
                    case "Skullbrand" when e.Effect == ActivateEffects.Ward:
                        eff = eff.With(nameof(ActivateEffect.Amount), eff.Amount * 150 / 160);
                        break;
                    case "Overclock" when e.Effect == ActivateEffects.BuildTower:
                        eff = eff.With(nameof(ActivateEffect.AllyMs), Math.Max(100, eff.AllyMs / 2))
                            .With(nameof(ActivateEffect.DurationMS), 10000)
                            .With(nameof(ActivateEffect.TurretHp), 1000)
                            .With(nameof(ActivateEffect.TotalDamage), 1400 * pct / 100);
                        break;
                    case "RoyalJelly" when e.Effect == ActivateEffects.FlowStrike:
                        eff = eff.With(nameof(ActivateEffect.Amount), eff.Amount * 380 / 420);
                        break;
                    case "LongNight" when e.Effect == ActivateEffects.Judgement:
                        eff = eff.With(nameof(ActivateEffect.DurationMS), eff.DurationMS + 1000)
                            .With(nameof(ActivateEffect.GuardPercent), awake ? 55 : 50);
                        break;
                    case "BlightedBond" when e.Effect == ActivateEffects.Summon:
                        eff = eff.With(nameof(ActivateEffect.ObjectId), eff.ObjectId + " Bond");
                        break;
                }
                effects.Add(eff);
            }
            return effects;
        }

        // ---- the weapons' powers ----

        private readonly Dictionary<int, long> _sleightLast = new Dictionary<int, long>();
        private readonly Dictionary<int, int> _greedHits = new Dictionary<int, int>();
        private int _tessTarget, _tessHits;

        // a weapon shot hit an enemy for dmg (after defense)
        private void RealmHit(Enemy enemy, int dmg, bool killed, ref TickTime time)
        {
            if (_inRelic || World == null || Realm(0) is not { } r)
                return;
            var awake = RealmLines.Awakened(r.Temper);
            switch (r.Line.Forms[r.Form])
            {
                // a kill bursts into cubes, each at an enemy round it, past its defense
                case "CubicSplit":
                    if (!killed)
                        break;
                    var cubes = awake ? 6 : 4;
                    var reach = awake ? 3f : 2.5f;
                    var at = PosOf(enemy);
                    RealmFx(RealmLook.Cubes, enemy, at, reach, CubeBlue);
                    var cubeHit = Bonded(150);
                    foreach (var e in EnemiesNear(at.X, at.Y, reach).Where(e => e != enemy)
                                 .OrderBy(e => e.SqDistTo(at.X, at.Y)).Take(cubes))
                    {
                        var target = e;
                        var fly = FlightMs(at, PosOf(e), 150);
                        RealmFx(RealmLook.Cubes, e, at, 0, CubeBlue, fly, 1);
                        After(fly, (w, t) =>
                        {
                            if (!target.Dead && target.World == w)
                                RelicDamage(target, cubeHit, ref t, true);
                        });
                    }
                    break;
                // every 30th hit on one enemy (ten volleys of three): a second later it takes most of
                // that volley again, past its defense
                case "Tesseract":
                    if (killed)
                        break;
                    if (enemy.Id != _tessTarget)
                    {
                        _tessTarget = enemy.Id;
                        _tessHits = 0;
                    }
                    if (++_tessHits % 30 != 0)
                        break;
                    var fold = Bonded(dmg * 9 / 10);
                    RealmFx(RealmLook.Tesseract, enemy, PosOf(enemy), 0.9f, TesseractViolet, 1000);
                    After(1000, (w, t) =>
                    {
                        if (enemy.Dead || enemy.World != w)
                            return;
                        RealmFx(RealmLook.Tesseract, enemy, PosOf(enemy), 1.2f, TesseractViolet, 0, 1);
                        RelicDamage(enemy, fold, ref t, true);
                    });
                    break;
                // 40% more to an enemy under a quarter of its health, past its defense; awakened, a
                // kill it makes gives a Chi back
                case "LionsPounce":
                    if (killed || enemy.MaxHealth <= 0 || enemy.Health * 4 >= enemy.MaxHealth)
                        break;
                    if (HitFxDue(300))
                        RealmFx(RealmLook.Sand, enemy, PosOf(enemy), 0.8f, SandGold);
                    RelicDamage(enemy, Bonded(Math.Max(1, dmg * 40 / 100)), ref time, true);
                    if (awake && enemy.Health <= 0 && Chi < ChiMax && Inventory[0]?.SlotType == FistSlotType)
                        Chi++;
                    break;
                // double on an enemy not hit in the last 3 s (2 awakened), past its defense
                case "Sleight":
                    if (killed)
                    {
                        _sleightLast.Remove(enemy.Id);
                        break;
                    }
                    var fresh = !_sleightLast.TryGetValue(enemy.Id, out var last) || Now - last > (awake ? 2000 : 3000);
                    _sleightLast[enemy.Id] = Now;
                    if (_sleightLast.Count > 200)
                        _sleightLast.Clear();
                    if (!fresh)
                        break;
                    // a coin flipped off the enemy back to its thief
                    RealmFx(RealmLook.Coin, this, PosOf(enemy), 0, CoinGold, FlightMs(PosOf(enemy), Here, 200));
                    RelicDamage(enemy, Bonded(dmg), ref time, true);
                    break;
                // every 30 hits on one enemy: its stolen coins burst, past its defense, and Speedy
                case "Greed":
                    if (killed)
                    {
                        _greedHits.Remove(enemy.Id);
                        break;
                    }
                    _greedHits.TryGetValue(enemy.Id, out var hits);
                    if (++hits < 30)
                    {
                        _greedHits[enemy.Id] = hits;
                        break;
                    }
                    _greedHits.Remove(enemy.Id);
                    if (_greedHits.Count > 100)
                        _greedHits.Clear();
                    RealmFx(RealmLook.Coin, enemy, PosOf(enemy), 1.2f, CoinGold, 0, 1);
                    RelicDamage(enemy, Bonded(150 * (100 + RealmLines.TemperDamage * r.Temper) / 100), ref time, true);
                    ApplyConditionEffect(ConditionEffectIndex.Speedy, BondedMs(awake ? 4000 : 2000));
                    break;
            }
        }

        // the Riddle of the Sands: a Chi every second punch, not every third
        private int ChiPunchesNow => RealmPower(0) == "SandRiddle" ? 2 : ChiPunches;

        // a Flow of all five Chi (Player.Flow.cs): the awakened Riddle makes its Monk Speedy
        private void RealmFullFlow()
        {
            if (RealmPower(0) != "SandRiddle" || !RealmAwakened(0))
                return;
            ApplyConditionEffect(ConditionEffectIndex.Speedy, BondedMs(3000));
            RealmFx(RealmLook.Sand, this, Here, 1.2f, SandGold, BondedMs(3000), 1);
        }

        // ---- the abilities' powers ----

        private readonly HashSet<int> _realmEchoes = new HashSet<int>();     // our own echo shots
        private readonly HashSet<int> _garnetShots = new HashSet<int>();
        private bool _nextGarnet = true;
        private int _crewCasts;
        private int _crystalGuardHits;
        private long _crystalGuardUntil;
        private int _tollGiven;
        private long _brandReadyAt;
        private int _scales;
        private int _songs;
        private int _sporelings;
        private readonly Dictionary<int, long> _barrowUntil = new Dictionary<int, long>();
        private readonly Dictionary<int, int> _blight = new Dictionary<int, int>();
        private int _starfalls;
        private int _bashes;

        // the ability was used, at pos (after its effects)
        private void RealmAbility(Item item, Position pos, ref TickTime time)
        {
            if (World == null || Realm(1) is not { } r)
                return;
            var awake = RealmLines.Awakened(r.Temper);
            switch (r.Line.Forms[r.Form])
            {
                // the halo Exposes the enemies round its Ascendant
                case "AllSeeing":
                    RealmFx(RealmLook.Eye, this, Here, 6, EyeViolet, 1200, 1);
                    foreach (var e in EnemiesNear(X, Y, 6))
                        e.ApplyConditionEffect(ConditionEffectIndex.Exposed, BondedMs(awake ? 4000 : 3000));
                    break;
                // the next hits taken within 6 s are halved
                case "CrystalGuard":
                    _crystalGuardHits = awake ? 5 : 3;
                    _crystalGuardUntil = Now + 6000;
                    RealmFx(RealmLook.Guard, this, Here, 0.8f, CrystalBlue, 6000, _crystalGuardHits);
                    RelicNote("Crystal Guard", CrystalBlue);
                    break;
                // crystals rise round the Blademaster: a field that turns some of every blow
                case "CrystalWall":
                    RealmField(Here, 3, Bonded(15), awake ? 6000 : 4000, CrystalBlue, Forcefield.STYLE_CRYSTAL);
                    RelicNote("Crystal Wall", CrystalBlue);
                    break;
                // the cannonball's path haunted
                case "HauntedWake":
                    HauntPath(item, pos, awake ? 3000 : 2000);
                    break;
                // every third shot, a spectral gunner fires a second ball beside the Pirate
                case "GhostCrew":
                    if (++_crewCasts % 3 != 0)
                        break;
                    var aim = MathF.Atan2(pos.Y - Y, pos.X - X);
                    var side = new Position(X + MathF.Cos(aim + MathF.PI / 2) * 0.8f, Y + MathF.Sin(aim + MathF.PI / 2) * 0.8f);
                    RealmFx(RealmLook.Gunner, this, side, 1, SpectreGreen, 300, Degrees(aim));
                    After(300, (w, t) => RealmShoot(item, side, aim, 50 * RealmLines.AbilityPercent(r.Temper) / 100));
                    break;
                // a new ward: what the Bone Toll gives it back starts again
                case "BoneToll":
                    _tollGiven = 0;
                    break;
                // a song begins: every third (second awakened) frees the party and speeds it
                case "FrozenRefrain":
                    if (++_songs % (awake ? 2 : 3) != 0)
                        break;
                    var range = item.ActivateEffects.Select(e => e.Range).DefaultIfEmpty(8).Max();
                    RealmFx(RealmLook.Frost, this, Here, range, RimeBlue, 0, 1);
                    RelicNote("Frozen Refrain", RimeBlue);
                    foreach (var p in World.Players.Values)
                        if (!p.Dead && p.DistTo(X, Y) <= range)
                        {
                            foreach (var c in new[] { ConditionEffectIndex.Slowed, ConditionEffectIndex.Paralyzed,
                                         ConditionEffectIndex.Stunned, ConditionEffectIndex.Dazed })
                                p.RemoveCondition(c);
                            p.ApplyConditionEffect(ConditionEffectIndex.Speedy, BondedMs(2000));
                        }
                    break;
                // the wings' lances call down stars
                case "Starfall":
                    _starfalls = awake ? 3 : 2;
                    break;
                // every third bash the light climbs the plates and the beam goes the way of the bash
                case "AtomicBreath":
                    if (++_bashes % 3 != 0)
                        break;
                    AtomicBreath(MathF.Atan2(pos.Y - Y, pos.X - X),
                        Bonded((awake ? 1300 : 900) * RealmLines.AbilityPercent(r.Temper) / 100));
                    break;
                // the ground breaks round the Knight, further out each time
                case "Aftershock":
                    Aftershock(awake ? 3 : 2, Bonded(150 * RealmLines.AbilityPercent(r.Temper) / 100));
                    break;
                // the night folds round the Vaelith for as long as the wings do
                case "LongNight":
                    var night = RealmEffects(item, 1).FirstOrDefault(e => e.Effect == ActivateEffects.Judgement)?.DurationMS ?? 3000;
                    RealmFx(RealmLook.Night, this, Here, 2.5f, NightBlue, night);
                    break;
            }
        }

        // the Crystal Guard: what of a hit gets through
        private int RealmAbsorb(int dmg)
        {
            if (_crystalGuardHits <= 0 || dmg <= 0)
                return dmg;
            if (Now > _crystalGuardUntil)
            {
                _crystalGuardHits = 0;
                return dmg;
            }
            _crystalGuardHits--;
            // a crystal breaks off; the rest stay till the guard ends
            RealmFx(RealmLook.Guard, this, Here, 0.8f, CrystalBlue, (int)Math.Max(1, _crystalGuardUntil - Now), _crystalGuardHits + 16);
            return dmg / 2;
        }

        // a field like an Ascendant's (Forcefield.cs) in the power's colour and look
        private Forcefield RealmField(Position at, float radius, int percent, int ms, uint color, int style)
        {
            var field = new Forcefield(this, radius, percent, ms, color) { Style = style };
            field.Move(at.X, at.Y);
            field.Z = Z;
            World.EnterWorld(field);
            return field;
        }

        // an ability's shot fired by the server at `percent` of its damage, from `from` along `angle`;
        // its hits come back as the ability's (RealmAbilityHit), never echoing again
        private int RealmShoot(Item item, Position from, float angle, int percent)
        {
            if (World == null || item == null || item.Projectiles.Length == 0)
                return -1;
            var desc = item.Projectiles[0];
            var roll = Random.Shared.Next(desc.MinDamage, desc.MaxDamage + 1);
            // its own look where the item has one (projectile 1: the jade echo, the ghost crew's
            // ball), its damage the item's own shot's
            var look = item.Projectiles.FirstOrDefault(p => p.BulletType == 1) ?? desc;
            var id = GetNextBulletId(1, true);
            _realmEchoes.Add(id);
            if (_realmEchoes.Count > 64)
                _realmEchoes.Remove(_realmEchoes.Min());
            World.BroadcastIfVisible(new ServerPlayerShoot(Id, id, item.ObjectType, from, angle,
                (int)(roll * percent / 100 * Stats.GetAttackMult()), look), ref from);
            return id;
        }

        // the Haunted Wake: the cannonball's way, haunted for `ms`
        private void HauntPath(Item item, Position pos, int ms)
        {
            if (item.Projectiles.Length == 0)
                return;
            var p = item.Projectiles[0];
            var reach = p.Speed * p.LifetimeMS / 10000f;
            var aim = MathF.Atan2(pos.Y - Y, pos.X - X);
            var from = Here;
            var end = new Position(X + MathF.Cos(aim) * reach, Y + MathF.Sin(aim) * reach);
            RealmFx(RealmLook.Haunt, this, from, reach, SpectreGreen, ms, Degrees(aim));
            var damage = Bonded(30);
            for (var n = 1; n <= ms / 500; n++)
                After(n * 500, (w, t) =>
                {
                    foreach (var e in EnemiesNear((from.X + end.X) / 2, (from.Y + end.Y) / 2, reach / 2 + 0.8f))
                        if (TidePearl.OnWay(from.X, from.Y, end.X, end.Y, e.X, e.Y, 0.8f, out _))
                            RelicDamage(e, damage, ref t, true);
                });
        }

        // the ability's shot was fired by the client (PlayerShoot, slot 1): the star's echo and colours
        private void RealmAbilityShoot(Item item, int bulletId, Position from, float angle)
        {
            if (_realmEchoes.Contains(bulletId) || Realm(1) is not { } r)
                return;
            var awake = RealmLines.Awakened(r.Temper);
            switch (r.Line.Forms[r.Form])
            {
                // a jade echo flies the same way 0.4 s later
                case "JadeEcho":
                    After(400, (w, t) =>
                    {
                        RealmFx(RealmLook.Jade, this, from, 0, JadeGreen, 0, 2 + 4 * Degrees(angle));
                        RealmShoot(item, from, angle, Bonded(awake ? 30 : 20) * RealmLines.AbilityPercent(r.Temper) / 100);
                    });
                    break;
                // garnet and jade by turns
                case "GarnetJade":
                    if (_nextGarnet)
                        _garnetShots.Add(bulletId);
                    if (_garnetShots.Count > 32)
                        _garnetShots.Remove(_garnetShots.Min());
                    _nextGarnet = !_nextGarnet;
                    break;
            }
        }

        // one of the ability's shots hit an enemy for dmg (after defense)
        private void RealmAbilityHit(Enemy enemy, int dmg, int bulletId, ref TickTime time)
        {
            if (_inRelic || World == null || Realm(1) is not { } r)
                return;
            var awake = RealmLines.Awakened(r.Temper);
            var killed = enemy.Health <= 0;
            switch (r.Line.Forms[r.Form])
            {
                case "GhostCrew":
                    // the gunner's ball, awakened, slows
                    if (awake && !killed && _realmEchoes.Contains(bulletId))
                        enemy.ApplyConditionEffect(ConditionEffectIndex.Slowed, BondedMs(1000));
                    break;
                case "GarnetJade":
                    if (killed)
                        break;
                    if (_garnetShots.Contains(bulletId))
                    {
                        // garnet: a quarter more, past its defense, and no slow
                        enemy.RemoveCondition(ConditionEffectIndex.Slowed);
                        RealmFx(RealmLook.Jade, enemy, PosOf(enemy), 0.8f, GarnetRed);
                        RelicDamage(enemy, Bonded(Math.Max(1, dmg / 4)), ref time, true);
                    }
                    else
                    {
                        // jade: slowed longer and Exposed, and awakened, a small enemy held
                        enemy.ApplyConditionEffect(ConditionEffectIndex.Slowed, BondedMs(3000));
                        enemy.ApplyConditionEffect(ConditionEffectIndex.Exposed, BondedMs(2000));
                        if (awake && !enemy.ObjectDesc.Quest)
                            enemy.ApplyConditionEffect(ConditionEffectIndex.Paralyzed, 1000);
                        RealmFx(RealmLook.Jade, enemy, PosOf(enemy), 0.6f, JadeGreen, BondedMs(3000), 1);
                    }
                    break;
                // each blade that hits hardens its Samurai's scales
                case "Scales":
                    var step = awake ? 3 : 2;
                    if (_scales + step > (awake ? 15 : 10))
                        break;
                    _scales += step;
                    TimedStatBoost(21, Bonded(step), 4000);
                    RealmFx(RealmLook.Scales, this, Here, 0.75f, ScaleRed, 4000, _scales / step);
                    After(4000, (w, t) => _scales = Math.Max(0, _scales - step));
                    break;
                // blades that hit set the enemy burning
                case "DragonsBreath":
                    if (!killed)
                    {
                        enemy.Bleed(this, Bonded(Math.Max(1, dmg * (awake ? 20 : 15) / 100)), 2000);
                        if (HitFxDue(250))
                            RealmFx(RealmLook.Breath, enemy, PosOf(enemy), 0.6f, ScaleRed, 2000);
                    }
                    break;
            }
        }

        // a summon's shot hit an enemy for dmg (its hits are its summoner's: AllyShoot)
        private void RealmAllyHit(Enemy enemy, int dmg, int container, ref TickTime time)
        {
            if (_inRelic || World == null || Realm(1) is not { } r)
                return;
            if (!GameServer.Resources.GameData.ObjectTypeToId.TryGetValue((ushort)container, out var id) || !id.StartsWith("Blight Mother Ally"))
                return;
            var awake = RealmLines.Awakened(r.Temper);
            switch (r.Line.Forms[r.Form])
            {
                // an enemy her shots kill rises as a Sporeling for 4 s
                case "Sporelings":
                    if (enemy.Health > 0 || _sporelings >= (awake ? 5 : 3))
                        break;
                    _sporelings++;
                    var at = PosOf(enemy);
                    RealmFx(RealmLook.Spore, this, at, 0.6f, SporeGreen, 4000);
                    var bite = Bonded(100);
                    for (var n = 1; n <= 4; n++)
                    {
                        var last = n == 4;
                        After(n * 1000, (w, t) =>
                        {
                            var target = EnemiesNear(at.X, at.Y, 5).OrderBy(e => e.SqDistTo(at.X, at.Y)).FirstOrDefault();
                            if (target != null)
                            {
                                // its lash, landing a moment later
                                RealmFx(RealmLook.Spore, target, at, 0, SporeGreen, 200, 1);
                                After(200, (w2, t2) =>
                                {
                                    if (!target.Dead && target.World == w2)
                                        RelicDamage(target, bite, ref t2, true);
                                });
                            }
                            if (last)
                                _sporelings = Math.Max(0, _sporelings - 1);
                        });
                    }
                    break;
                // her shots poison: 60 over 2 s, stacking
                case "BlightedBond":
                    if (enemy.Health <= 0)
                        break;
                    _blight.TryGetValue(enemy.Id, out var stacks);
                    if (stacks >= (awake ? 5 : 3))
                        break;
                    _blight[enemy.Id] = stacks + 1;
                    if (HitFxDue(300))
                        RealmFx(RealmLook.Spore, enemy, PosOf(enemy), 0.5f, SporeGreen, 2000, 2 + 16 * (stacks + 1));
                    var tick = Bonded(15);
                    for (var n = 1; n <= 4; n++)
                    {
                        var last = n == 4;
                        After(n * 500, (w, t) =>
                        {
                            if (!enemy.Dead && enemy.World == w)
                                RelicDamage(enemy, tick, ref t, true);
                            if (last && _blight.TryGetValue(enemy.Id, out var s))
                            {
                                if (s <= 1)
                                    _blight.Remove(enemy.Id);
                                else
                                    _blight[enemy.Id] = s - 1;
                            }
                        });
                    }
                    break;
            }
        }

        // anything of ours killed an enemy (RelicKill)
        private void RealmKill(Entity victim)
        {
            if (victim == null || World == null || RealmPower(1) != "BoneToll")
                return;
            // the Bone Toll: each enemy killed within the censer's reach while its ward holds gives the
            // ward back points, up to a cap a cast
            var item = Inventory[1];
            var range = item.ActivateEffects.Select(e => e.Range).DefaultIfEmpty(6.5f).Max();
            if (victim.DistTo(X, Y) > range)
                return;
            var awake = RealmAwakened(1);
            var cap = Bonded(awake ? 150 : 100);
            if (_tollGiven >= cap)
                return;
            var give = Math.Min(Bonded(awake ? 30 : 20), cap - _tollGiven);
            var any = false;
            foreach (var p in World.Players.Values)
                if (!p.Dead && p.DistTo(X, Y) <= range && p.WardFrom(this))
                {
                    p.RestoreWard(give);
                    any = true;
                }
            if (any)
            {
                _tollGiven += give;
                RealmFx(RealmLook.Bone, this, PosOf(victim), 0, BoneWhite, FlightMs(PosOf(victim), Here, 250));
            }
        }

        // a ward this Father raised broke on `on` (Player.Ward.cs): the Skullbrand curses the enemies
        // round it, at most every 8 s
        public void RealmWardBroke(Player on)
        {
            if (World == null || on.World != World || RealmPower(1) != "Skullbrand" || Now < _brandReadyAt)
                return;
            _brandReadyAt = Now + 8000;
            var ms = BondedMs(RealmAwakened(1) ? 4000 : 3000);
            RealmFx(RealmLook.Bone, on, PosOf(on), 3, BrandRed, 900, 1);
            foreach (var e in EnemiesNear(on.X, on.Y, 3))
            {
                e.ApplyConditionEffect(ConditionEffectIndex.Curse, ms);
                RealmFx(RealmLook.Bone, e, PosOf(e), 0.5f, BrandRed, ms, 2);
            }
        }

        // the Ascendant's halo raised its forcefield (Player.UseItem.Doomed.cs)
        private void RealmForcefield(Forcefield field)
        {
            if (RealmPower(1) != "FiveEyes")
                return;
            var damage = Bonded(RealmAwakened(1) ? 300 : 200);
            var readyAt = 0L;
            // the first blow it turns from an ally every 2 s flies back as an eye bolt
            field.OnBlock = shielded =>
            {
                if (World == null || field.World != World || Now < readyAt)
                    return;
                var foe = EnemiesNear(shielded.X, shielded.Y, 10).OrderBy(e => e.SqDistTo(shielded.X, shielded.Y)).FirstOrDefault();
                if (foe == null)
                    return;
                readyAt = Now + 2000;
                // an eye opens over the shielded player and its bolt strikes as it lands
                var fly = FlightMs(PosOf(shielded), PosOf(foe), 150);
                RealmFx(RealmLook.Eye, foe, PosOf(shielded), 0, EyeViolet, fly);
                After(fly, (w, t) =>
                {
                    if (!foe.Dead && foe.World == w)
                        RelicDamage(foe, damage, ref t, true);
                });
            };
        }

        // a pearl landed (Player.TidePearls.cs)
        private void RealmPearlLands(TidePearl pearl)
        {
            var power = RealmPower(1);
            if (power == null)
                return;
            var awake = RealmAwakened(1);
            var at = new Position(pearl.X, pearl.Y);
            var ms = pearl.Eff.DurationMS > 0 ? pearl.Eff.DurationMS : 5000;
            switch (power)
            {
                // allies in the pool take less
                case "ShellWard":
                    RealmField(at, pearl.Radius, Bonded(awake ? 15 : 10), ms, ShellTeal, Forcefield.STYLE_SHELL);
                    break;
                // the pool draws the small enemies round it to its middle over a second
                case "TidePull":
                    RealmFx(RealmLook.TidePull, this, at, pearl.Radius, ShellTeal, 1000);
                    for (var n = 1; n <= 5; n++)
                        After(n * 200, (w, t) =>
                        {
                            foreach (var e in EnemiesNear(at.X, at.Y, pearl.Radius))
                            {
                                if (e.ObjectDesc.Quest || e.MaxHealth > 20000 || e.ObjectDesc.StasisImmune)
                                    continue;
                                var nx = e.X + (at.X - e.X) * 0.25f;
                                var ny = e.Y + (at.Y - e.Y) * 0.25f;
                                if (w.IsPassable(nx, ny))
                                    e.Move(nx, ny);
                            }
                        });
                    break;
            }
        }

        // a turret stood up where it was thrown (Player.Turrets.cs)
        private void RealmTurretLanded(Turret turret, Position at, ActivateEffect eff)
        {
            switch (RealmPower(1))
            {
                // its shield generator: allies near it take less
                case "ShieldGenerator":
                    RealmField(at, 3, Bonded(RealmAwakened(1) ? 15 : 10), eff.DurationMS > 0 ? eff.DurationMS : 20000, SentryCyan,
                        Forcefield.STYLE_SHIELD);
                    break;
                // overclocked: red-hot all its life, and awakened, it bursts again when it goes
                case "Overclock":
                    RealmFx(RealmLook.Sentry, turret, at, 0.8f, SentryCyan, 10000);
                    if (RealmAwakened(1))
                        turret.EchoBlast = true;
                    break;
            }
        }

        // the Monk's fountain heals `p` for `heal` (Player.Flow.cs): the Royal Jelly's
        private int RealmHeal(Player p, int heal, ref int chiBack)
        {
            if (RealmPower(1) != "RoyalJelly")
                return heal;
            if (p.Health * 2 < p.Stats[0])
            {
                heal *= 2;
                RealmFx(RealmLook.Jelly, p, PosOf(p), 0.6f, HoneyGold);
                if (RealmAwakened(1) && chiBack < 2)
                    chiBack++;
            }
            foreach (var c in new[] { ConditionEffectIndex.Sick, ConditionEffectIndex.Bleeding, ConditionEffectIndex.Weak })
                p.RemoveCondition(c);
            return Bonded(heal);
        }

        // the fountain burst where the Monk landed (Player.Flow.cs): the Swarm's bees
        private void RealmFlowBurst(Position end, int chiBack)
        {
            if (chiBack > 0 && Inventory[0]?.SlotType == FistSlotType)
                Chi = Math.Min(ChiMax, Chi + chiBack);
            if (RealmPower(1) != "Swarm")
                return;
            var bees = RealmAwakened(1) ? 3 : 2;
            var sting = Bonded(20);
            // the hive where the Monk landed, its bees darting out each second and stinging as they land
            RealmFx(RealmLook.Bees, this, end, 0.8f, HoneyGold, 4300, 16 * bees);
            for (var n = 1; n <= 4; n++)
                After(n * 1000, (w, t) =>
                {
                    var near = EnemiesNear(end.X, end.Y, 6).OrderBy(e => e.SqDistTo(end.X, end.Y)).Take(bees).ToList();
                    for (var b = 0; b < bees && near.Count > 0; b++)
                    {
                        var e = near[b % near.Count];
                        var fly = FlightMs(end, PosOf(e), 150);
                        RealmFx(RealmLook.Bees, e, end, 0, HoneyGold, fly, 1);
                        After(fly, (w2, t2) =>
                        {
                            if (!e.Dead && e.World == w2)
                                RelicDamage(e, sting, ref t2, true);
                        });
                    }
                });
        }

        // a lance of the wings' own struck an enemy (Player.Judgement.cs): the Starfall's stars
        private void RealmLanceHit(Enemy enemy)
        {
            if (_starfalls <= 0 || RealmPower(1) != "Starfall")
                return;
            _starfalls--;
            var at = PosOf(enemy);
            // the star falls for a second and strikes as it lands (its burst is the look's own)
            RealmFx(RealmLook.Star, this, at, 1.5f, StarWhite, 1000);
            var damage = Bonded(100);
            After(1000, (w, t) =>
            {
                foreach (var e in EnemiesNear(at.X, at.Y, 1.5f))
                    RelicDamage(e, damage, ref t, false);
            });
        }

        // an overclocked turret's second burst where it stood, half a second after the first
        public void RealmEchoBlast(Position at, float radius, int damage)
        {
            if (World == null || damage <= 0)
                return;
            After(500, (w, t) =>
            {
                RealmFx(RealmLook.Sentry, this, at, radius, SentryCyan, 0, 1);
                foreach (var e in EnemiesNear(at.X, at.Y, radius))
                    RelicDamage(e, damage, ref t, false);
            });
        }

        // the Long Night: each blow the wings catch counts twice (Player.Judgement.cs)
        private bool RealmCatchTwice => RealmPower(1) == "LongNight";

        // a blow the Long Night caught twice: its flash
        private void RealmNightCatch()
        {
            if (HitFxDue(150))
                RealmFx(RealmLook.Night, this, Here, 1, NightBlue, 0, 1);
        }

        // the song's beat Inspired the party (Player.Ballad.cs): the Barrow Chill hardens them
        private void RealmInspired(Player p)
        {
            if (RealmPower(1) != "BarrowChill")
                return;
            if (_barrowUntil.TryGetValue(p.Id, out var until) && Now < until)
                return;
            _barrowUntil[p.Id] = Now + 3000;
            if (_barrowUntil.Count > 50)
                _barrowUntil.Clear();
            p.TimedStatBoost(21, Bonded(RealmAwakened(1) ? 8 : 5), 3000);
            RealmFx(RealmLook.Frost, p, PosOf(p), 0.6f, RimeBlue, 3000);
        }

        // ---- the Flask of the Last Cure (Player.UseItem.Abilities.cs, AEPoisonGrenade) ----

        // the glass breaks where the flask landed, on either of the line's flasks, then the form's part
        private void RealmFlaskLands(Item item, Position at, float radius)
        {
            if (World == null || RealmLines.OfItem(item.ObjectId)?.Core != "Plague Phial")
                return;
            RealmFx(RealmLook.Cure, this, at, radius, CureGreen);
            if (Inventory[1] != item)
                return;
            var awake = RealmAwakened(1);
            switch (RealmPower(1))
            {
                // the enemies it landed on go through its side effects, one after another
                case "SideEffects":
                    var sick = EnemiesNear(at.X, at.Y, radius);
                    var stage = BondedMs(2000);
                    for (var n = 0; n < (awake ? 3 : 2); n++)
                    {
                        var which = n;
                        After(n * stage, (w, t) =>
                        {
                            foreach (var e in sick)
                            {
                                if (e.Dead || e.World != w)
                                    continue;
                                e.ApplyConditionEffect(which switch
                                {
                                    0 => ConditionEffectIndex.Slowed,
                                    1 => ConditionEffectIndex.Exposed,
                                    _ => ConditionEffectIndex.Curse,
                                }, stage);
                                e.DamageCounter?.DebuffedBy(this, stage);
                                RealmFx(RealmLook.Cure, e, PosOf(e), 0.7f, CureGreen, stage, 1 + 4 * which);
                            }
                        });
                    }
                    break;
                // the cure pools where it landed and heals whoever stands in it
                case "BedsideManner":
                    const float pool = 3;
                    var ms = awake ? 6000 : 4000;
                    var heal = Bonded(40);
                    RealmFx(RealmLook.Cure, this, at, pool, CureGreen, ms, 2);
                    for (var n = 1; n <= ms / 500; n++)
                        After(n * 500, (w, t) =>
                        {
                            if (Dead)
                                return;
                            foreach (var p in w.Players.Values)
                                if (!p.Dead && p.DistTo(at.X, at.Y) <= pool)
                                    ActivateHealHp(p, heal, false, this);
                        });
                    break;
            }
        }

        // ---- the Jack-o'-Lantern Trap (Trap.cs) ----

        // what a trap of this item's does beyond a trap's: either of the line's is a lantern that
        // grins till it springs, and the Realmforged one plays its form
        private void RealmTrap(Item item, Trap trap)
        {
            if (RealmLines.OfItem(item.ObjectId)?.Core != "Grinning Seed")
                return;
            trap.Color = LanternOrange;
            trap.Landed = () =>
            {
                if (World != null && World == trap.World)
                    RealmFx(RealmLook.Lantern, trap, PosOf(trap), trap.Radius, LanternOrange, 10000);
            };
            trap.Sprung = (at, caught) =>
            {
                if (World == null || World != trap.World)
                    return;
                RealmFx(RealmLook.Lantern, trap, at, trap.Radius, LanternOrange, 0, 1);
                if (Inventory[1] != item)
                    return;
                var awake = RealmAwakened(1);
                switch (RealmPower(1))
                {
                    // the face lights up where it stood, and it bursts again
                    case "Trick":
                        var damage = Bonded(300 * RealmLines.AbilityPercent(Realm(1)?.Temper ?? 0) / 100);
                        for (var n = 0; n < (awake ? 2 : 1); n++)
                            After(n * 1000, (w, t) =>
                            {
                                RealmFx(RealmLook.Lantern, this, at, trap.Radius, LanternOrange, 1000, 2);
                                After(1000, (w2, t2) =>
                                {
                                    if (Dead)
                                        return;
                                    RealmFx(RealmLook.Lantern, this, at, trap.Radius, LanternOrange, 0, 3);
                                    foreach (var e in EnemiesNear(at.X, at.Y, trap.Radius))
                                        RelicDamage(e, damage, ref t2, true);
                                });
                            });
                        break;
                    // a sweet to every player near for each enemy caught
                    case "Treat":
                        var sweets = Math.Min(caught, awake ? 8 : 5);
                        if (sweets == 0)
                            break;
                        foreach (var p in World.Players.Values)
                        {
                            if (p.Dead || p.DistTo(at.X, at.Y) > 8)
                                continue;
                            var to = p;
                            var fly = FlightMs(at, PosOf(p), 350);
                            RealmFx(RealmLook.Lantern, p, at, 0, LanternOrange, fly, 4 + 8 * sweets);
                            After(fly, (w, t) =>
                            {
                                if (to.Dead || to.World != w)
                                    return;
                                ActivateHealHp(to, Bonded(20 * sweets), false, this);
                                ActivateHealMp(to, Bonded(5 * sweets), false, this);
                            });
                        }
                        break;
                }
            };
        }

        // ---- the Titan's Backplate ----

        // light climbs the plates, then the beam: 10 tiles the way of the bash, 1.2 to either side
        private void AtomicBreath(float aim, int damage)
        {
            const float reach = 10, half = 1.2f;
            const int charge = 450;
            RealmFx(RealmLook.Titan, this, Here, 1, TitanBlue, charge);
            After(charge, (w, t) =>
            {
                if (Dead)
                    return;
                var from = Here;
                var end = new Position(from.X + MathF.Cos(aim) * reach, from.Y + MathF.Sin(aim) * reach);
                RealmFx(RealmLook.Titan, this, from, reach, TitanBlue, 600, 1 + 4 * Degrees(aim));
                foreach (var e in EnemiesNear((from.X + end.X) / 2, (from.Y + end.Y) / 2, reach / 2 + half))
                    if (TidePearl.OnWay(from.X, from.Y, end.X, end.Y, e.X, e.Y, half, out _))
                        RelicDamage(e, damage, ref t, true);
            });
        }

        // the ground breaking round where the Knight bashed: 3.5 tiles, then 5.5, then 7.5
        private void Aftershock(int shocks, int damage)
        {
            var at = Here;
            for (var n = 0; n < shocks; n++)
            {
                var radius = 3.5f + 2 * n;
                var stage = n;
                After(250 + n * 400, (w, t) =>
                {
                    if (Dead)
                        return;
                    RealmFx(RealmLook.Titan, this, at, radius, TitanBlue, 700, 2 + 4 * stage);
                    foreach (var e in EnemiesNear(at.X, at.Y, radius))
                    {
                        RelicDamage(e, damage, ref t, false);
                        if (!e.Dead)
                            e.ApplyConditionEffect(ConditionEffectIndex.Slowed, BondedMs(2000));
                    }
                });
            }
        }

        // ---- the Chronicle ----

        // an event boss, a god or a realm close this player helped with: every Realmforged item they
        // wear counts it (RealmLines.ChronicleEvents...)
        public void RealmChronicle(int index)
        {
            if (Inventory == null)
                return;
            for (var slot = 0; slot < 4; slot++)
            {
                var item = Inventory[slot];
                if (item == null || !item.Realmforged)
                    continue;
                var data = Inventory.Data[slot] ?? new ItemData { ObjectId = item.ObjectId };
                var counts = new int[RealmLines.ChronicleLength];
                if (data.Chronicle != null)
                    Array.Copy(data.Chronicle, counts, Math.Min(data.Chronicle.Length, counts.Length));
                var before = RealmLines.Milestone(counts[RealmLines.ChronicleEvents]);
                counts[index]++;
                var copy = ItemData.CreateData(data.GetData());
                copy.Chronicle = counts;
                Inventory.Data[slot] = copy;
                var after = RealmLines.Milestone(counts[RealmLines.ChronicleEvents]);
                if (after > before)
                    SendInfo($"Your {item.DisplayName} has defeated {RealmLines.Milestones[after - 1].Events} event bosses: {RealmLines.Milestones[after - 1].Title}!");
            }
        }
    }
}
