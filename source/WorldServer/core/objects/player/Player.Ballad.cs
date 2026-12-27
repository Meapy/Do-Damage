using System;
using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.net.datas;
using WorldServer.core.net.stats;
using WorldServer.core.structures;
using WorldServer.core.worlds;
using WorldServer.networking.packets.outgoing;

namespace WorldServer.core.objects
{
    // The Bard's Ballad (<Activate duration range radius pulseDamage noteDamage maxDistance harmony
    // impactDamage amount condDuration>Ballad</Activate>, the Bard's lutes).
    //
    // The lute strikes up a song for `duration`, keeping time: a beat every BeatMs. On every beat
    // the song pulses, `pulseDamage` to the enemies within `radius` of the Bard, and the players
    // within `range` are Inspired until the next (their shots fly faster and further).
    //
    // While it plays, the lute is the Bard's to play in time: the ability again (NoteMp, not the
    // lute's MpCost, and none of the things an ability use sets off) plays a note, judged against the
    // nearest beat as the Bard heard it (Judge: the press mapped to the server's clock, less the trip
    // there and back). Within PerfectMs it's Perfect, within GoodMs Good: the Crescendo rises a step
    // (up to CrescendoMax) and the note flies where they aim, a wave of sound `maxDistance` tiles
    // long striking every enemy within NoteWidth of its way for `noteDamage` (GoodPercent of it if
    // Good); the players within `range` are in Harmony, +`harmony` Attack and Dexterity for each
    // step of the Crescendo for HarmonyMs (and the turrets there fire as much faster). Off the beat,
    // or a second note on one beat, it's a Miss: a sour note, the Crescendo a step down.
    //
    // At the top of the Crescendo, the next note in time is the Finale: a shockwave of
    // `impactDamage` within FinaleScale x `radius`, the players within `range` healed `amount` and
    // Berserk for `condDuration` seconds; the song ends there. Otherwise it ends when its time is up,
    // or when the Bard dies or leaves the world.
    //
    // The Bard's heart is still Inspired, their allies' shots flying further: Inspired is
    // InspiredSpeed% (a quarter further), and in the song each step of the Crescendo adds
    // ResonanceStep% more (Resonance, which the Rust client reads off the SpeedMult stat), so a
    // song played well reaches nearly half again as far. After the Finale (the Encore) the party
    // keeps the song's full reach for `condDuration`, and when a song ends any other way, its
    // Inspired and Resonance linger LingerMs.
    //
    // So the song pays its way played or not; played well it makes the whole party hit harder and
    // faster, and ends in a burst the party times its own damage to.
    //
    // The song is a stat (StatDataType.Song: 1 + the Crescendo + 8 x tier; 0 silent), sent to
    // everyone; the Rust client draws it (particles/ballad.rs) and plays notes for the ability while
    // it's on. The looks are Relic ShowEffects, the tier in ObjectType, the Bard the target:
    // LOOK_SONG as it starts (pos2.x the radius, Duration how long), LOOK_BEAT on each beat (pos2.x
    // the radius, Duration how late after the beat it went out, ObjectType + 16 x the Crescendo),
    // LOOK_NOTE for each note (pos1 where from, pos2.x its reach, Duration its heading in degrees,
    // ObjectType + 16 x the grade + 64 x the Crescendo after) and LOOK_FINALE (pos2.x its radius).
    public partial class Player
    {
        public const int LOOK_SONG = 77, LOOK_BEAT = 78, LOOK_NOTE = 79, LOOK_FINALE = 80;
        public const int BeatMs = 750;
        public const int PerfectMs = 90, GoodMs = 170;
        public const int NoteMp = 10;
        public const int CrescendoMax = 4;
        public const int GoodPercent = 60;
        public const int HarmonyMs = 2500;
        public const float NoteWidth = 0.8f, NoteSpeed = 20f, NoteReach = 8;
        public const float FinaleScale = 1.6f;
        public const int InspiredSpeed = 125, ResonanceStep = 5, LingerMs = 3000;
        // the longest round trip taken off a note's press: past it the beat can't be judged fairly
        public const int MaxTripMs = 400;

        public enum Grade { Miss = 0, Good = 1, Perfect = 2 }

        // the lutes' colours by tier: Novice's pine, Oakwood, Iron, Silver, the Battle Lute's brass,
        // the Regal Lute's crimson and gold, the Skyward Lute's sky, the Nebular Lute's violet, the
        // Nether Lute's fire; ballad.rs knows them too
        public static readonly uint[] SongColors =
        {
            0xFFE8C890, 0xFFD8A060, 0xFFC8D0DC, 0xFFE8F4FF, 0xFFFFC850,
            0xFFFF6A7A, 0xFF8AD8FF, 0xFFB890FF, 0xFFFF7A30,
        };

        // A song while it plays.
        private sealed class Song
        {
            public World World;
            public Item Item;
            public ActivateEffect Eff;
            public int Tier, Beats, Crescendo;
            public uint Color;
            // on the world's clock (TickTime.TotalElapsedMs): when it began, and the next beat to pulse
            public long Start;
            public int NextBeat = 1;
            // the last beat a note was played on (a second on it is a Miss)
            public int Noted;
        }

        private Song _song;
        // a Bard's Resonance on this player: how much further their Inspired shots fly, until when
        private int _resonance;
        private long _resonanceUntil;
        public int Resonance => Now < _resonanceUntil ? _resonance : 0;

        // How far (in percent) Inspired shots fly with a song at `crescendo`.
        public static int InspiredReach(int crescendo) => InspiredSpeed + ResonanceStep * Math.Clamp(crescendo, 0, CrescendoMax);

        // A Bard's song resonating on this player: the strongest holding counts, the longest kept.
        private void Resonate(int percent, int ms)
        {
            var now = Now;
            if (now >= _resonanceUntil || percent >= _resonance)
                _resonance = percent;
            _resonanceUntil = Math.Max(_resonanceUntil, now + ms);
        }
        private StatTypeValue<int> _songStat;
        // the song playing (1 + Crescendo + 8 x tier; 0 silent)
        public int SongStat
        {
            get => _songStat.GetValue();
            private set => _songStat.SetValue(value);
        }

        public static int SongCode(int tier, int crescendo) =>
            1 + Math.Clamp(crescendo, 0, CrescendoMax) + 8 * Math.Clamp(tier, 0, 15);

        // How many beats a song of `ms` keeps.
        public static int SongBeats(int ms) => Math.Max(1, ms / BeatMs);

        // A note pressed at `at` (the world's clock, as the Bard heard it) on a song begun at `start`
        // of `beats` beats: the beat it's nearest and how far off it is, ms.
        public static (int Beat, int Off) NearestBeat(long start, int beats, long at)
        {
            var k = (int)Math.Round((at - start) / (double)BeatMs);
            k = Math.Clamp(k, 1, Math.Max(1, beats));
            return (k, (int)Math.Abs(at - (start + (long)k * BeatMs)));
        }

        public static Grade Judge(int off) => off <= PerfectMs ? Grade.Perfect : off <= GoodMs ? Grade.Good : Grade.Miss;

        // The Crescendo after a note of `grade`.
        public static int NextCrescendo(int crescendo, Grade grade) =>
            grade == Grade.Miss ? Math.Max(0, crescendo - 1) : Math.Min(CrescendoMax, crescendo + 1);

        // What a note of `grade` does of the lute's `noteDamage`.
        public static int NoteDamageFor(int noteDamage, Grade grade) =>
            grade == Grade.Perfect ? noteDamage : grade == Grade.Good ? (noteDamage * GoodPercent + 50) / 100 : 0;

        // Whether the ability in slot 1 is a lute to play notes on now: a song of it playing here.
        private bool PlayingOn(Item item) =>
            _song != null && _song.World == World && item != null && _song.Item.ObjectType == item.ObjectType;

        private void AEBallad(TickTime time, Item item, Position target, ActivateEffect eff)
        {
            var world = World;
            if (world == null)
                return;
            // an untiered lute plays as grandly as the last tier, in its own colour
            var tier = item.Tier < 0 ? SongColors.Length - 1 : Math.Clamp(item.Tier, 0, SongColors.Length - 1);
            var color = eff.Color != 0 && eff.Color != uint.MaxValue ? eff.Color | 0xFF000000 : SongColors[tier];
            var ms = eff.DurationMS > 0 ? eff.DurationMS : 6000;
            _song = new Song
            {
                World = world,
                Item = item,
                Eff = eff,
                Tier = tier,
                Beats = SongBeats(ms),
                Color = color,
                Start = time.TotalElapsedMs,
            };
            SongStat = SongCode(tier, 0);
            InspireParty(eff, BeatMs + 400, 0);
            var at = new Position(X, Y);
            world.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(SongRadius(eff), LOOK_SONG),
                Color = new ARGB(color),
                Duration = _song.Beats * BeatMs,
                ObjectType = (ushort)tier,
                SourceId = Id,
            }, ref at);
        }

        private static float SongRadius(ActivateEffect eff) => eff.Radius > 0 ? eff.Radius : 3;
        private static float PartyRange(ActivateEffect eff) => eff.Range > 0 ? eff.Range : 6;

        // Every tick: the beats that have come, and the song's end.
        private void SongTick(ref TickTime time)
        {
            var song = _song;
            if (song == null)
                return;
            if (World != song.World || Dead)
            {
                EndSong();
                return;
            }
            var now = time.TotalElapsedMs;
            while (song.NextBeat <= song.Beats && now >= song.Start + (long)song.NextBeat * BeatMs)
            {
                var late = (int)(now - (song.Start + (long)song.NextBeat * BeatMs));
                song.NextBeat++;
                // a beat missed by a long stall only counts, it doesn't pulse twice at once
                if (late < BeatMs)
                    Beat(song, late, ref time);
            }
            // the last beat can still be played on a little after it; the song's reach lingers
            if (now >= song.Start + (long)song.Beats * BeatMs + GoodMs)
            {
                InspireParty(song.Eff, LingerMs, song.Crescendo);
                EndSong();
            }
        }

        private void EndSong()
        {
            _song = null;
            SongStat = 0;
        }

        private void Beat(Song song, int late, ref TickTime time)
        {
            var at = new Position(X, Y);
            var radius = SongRadius(song.Eff);
            World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(radius, LOOK_BEAT),
                Color = new ARGB(song.Color),
                Duration = late,
                ObjectType = (ushort)(song.Tier + 16 * song.Crescendo),
                SourceId = Id,
            }, ref at);
            InspireParty(song.Eff, BeatMs + 400, song.Crescendo);
            if (song.Eff.PulseDamage > 0)
                foreach (var e in EnemiesNear(X, Y, radius))
                    RelicDamage(e, AbilityDamage(song.Eff.PulseDamage), ref time, false);
        }

        // The players within the song's range Inspired for `ms`, their shots reaching as far as the
        // Crescendo carries them.
        private void InspireParty(ActivateEffect eff, int ms, int crescendo)
        {
            var range = PartyRange(eff);
            var extra = ResonanceStep * Math.Clamp(crescendo, 0, CrescendoMax);
            foreach (var p in World.Players.Values)
                if (!p.Dead && p.DistTo(X, Y) <= range)
                {
                    p.ApplyConditionEffect(ConditionEffectIndex.Inspired, ms);
                    if (extra > 0)
                        p.Resonate(extra, ms);
                    // a Realmforged lute's Barrow Chill (Player.Realmforged.cs)
                    RealmInspired(p);
                    if (p != this)
                        p.BuffedBy(this, ms, ConditionEffectIndex.Inspired);
                }
        }

        // The ability pressed while a song of this lute plays: a note, not a new song. False if it
        // isn't one (no song, or another lute's), and the ability goes on as usual.
        private bool PlayNote(int clientTime, TickTime time, Item item, Position target)
        {
            var song = _song;
            if (!PlayingOn(item))
                return false;
            if (Mana < NoteMp || HasConditionEffect(ConditionEffectIndex.Silenced))
                return true;
            Mana -= NoteMp;

            // when they pressed it, on the world's clock, as they heard the beat: the press mapped
            // there (which carries the trip here), less the trip there and back (the beat reached them
            // that late)
            var trip = Math.Clamp(RoundTrip < 0 ? Latency * 2 : RoundTrip, 0, MaxTripMs);
            var pressed = _cnt > 0 ? C2STime(clientTime) - trip : time.TotalElapsedMs - trip;
            // the client's clock can't put a press in the future, nor long before it got here
            pressed = Math.Clamp(pressed, time.TotalElapsedMs - MaxTripMs - BeatMs, time.TotalElapsedMs);
            var (beat, off) = NearestBeat(song.Start, song.Beats, pressed);
            var grade = beat <= song.Noted ? Grade.Miss : Judge(off);
            if (grade != Grade.Miss)
                song.Noted = beat;

            var finale = grade != Grade.Miss && song.Crescendo >= CrescendoMax;
            song.Crescendo = NextCrescendo(song.Crescendo, grade);
            SongStat = SongCode(song.Tier, song.Crescendo);

            var aim = MathF.Atan2(target.Y - Y, target.X - X);
            if (float.IsNaN(aim))
                aim = 0;
            var from = new Position(X, Y);
            var reach = song.Eff.MaximumDistance > 0 ? song.Eff.MaximumDistance : NoteReach;
            var degrees = (int)MathF.Round(aim * 180 / MathF.PI);
            World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = from,
                Pos2 = new Position(reach, LOOK_NOTE),
                Color = new ARGB(song.Color),
                Duration = ((degrees % 360) + 360) % 360,
                ObjectType = (ushort)(song.Tier + 16 * (int)grade + 64 * song.Crescendo),
                SourceId = Id,
            }, ref from);
            if (grade == Grade.Miss)
                return true;

            NoteWave(from, aim, reach, AbilityDamage(NoteDamageFor(song.Eff.NoteDamage, grade)));
            Harmonize(song.Eff, song.Crescendo);
            // the reach rises with the note, not a beat later
            InspireParty(song.Eff, BeatMs + 400, song.Crescendo);
            if (finale)
                Finale(song, ref time);
            return true;
        }

        // A note's wave of sound from `from` towards `aim`, `reach` tiles (stopped by a wall),
        // striking every enemy within NoteWidth of its way once.
        private void NoteWave(Position from, float aim, float reach, int damage)
        {
            if (damage <= 0)
                return;
            var len = LanceLength(from.X, from.Y, aim, reach, LanceBlocked);
            if (len < 0.3f)
                return;
            var (ex, ey) = (from.X + MathF.Cos(aim) * len, from.Y + MathF.Sin(aim) * len);
            foreach (var e in EnemiesNear(from.X + (ex - from.X) / 2, from.Y + (ey - from.Y) / 2, len / 2 + NoteWidth))
            {
                if (!TidePearl.OnWay(from.X, from.Y, ex, ey, e.X, e.Y, NoteWidth, out var u))
                    continue;
                var enemy = e;
                After(Math.Max(1, (int)(u * len / NoteSpeed * 1000)), (w, t) => RelicDamage(enemy, damage, ref t, false));
            }
        }

        // Harmony: +`harmony` Attack and Dexterity a step of the Crescendo to the players in range
        // (the strongest Harmony on them counts, refreshed by each note), and the turrets there.
        private void Harmonize(ActivateEffect eff, int crescendo)
        {
            var amount = Math.Max(0, eff.Harmony) * crescendo;
            if (amount <= 0)
                return;
            var range = PartyRange(eff);
            foreach (var p in World.Players.Values)
            {
                if (p.Dead || p.DistTo(X, Y) > range)
                    continue;
                foreach (var stat in new[] { StatDataType.Attack, StatDataType.Dexterity })
                {
                    var idx = StatsManager.GetStatIndex(stat);
                    var player = p;
                    player.Stats.Boost.ActivateBoost[idx].Push(amount, true);
                    player.Stats.Boost.ExtendBoostCondition(idx, HarmonyMs);
                    player.Stats.ReCalculateValues();
                    World.StartNewTimer(HarmonyMs, (w, t) =>
                    {
                        player.Stats.Boost.ActivateBoost[idx].Pop(amount, true);
                        player.Stats.ReCalculateValues();
                    });
                }
                if (p != this)
                    p.BuffedBy(this, HarmonyMs);
            }
            BoostTurrets(X, Y, range, StatDataType.Dexterity, amount, HarmonyMs, true);
        }

        // The Finale: the shockwave, the party healed and Berserk, and the song done.
        private void Finale(Song song, ref TickTime time)
        {
            var eff = song.Eff;
            var radius = SongRadius(eff) * FinaleScale;
            var at = new Position(X, Y);
            World.BroadcastIfVisible(new ShowEffect
            {
                EffectType = EffectType.Relic,
                TargetObjectId = Id,
                Pos1 = at,
                Pos2 = new Position(radius, LOOK_FINALE),
                Color = new ARGB(song.Color),
                Duration = eff.EffectDuration > 0 ? (int)(eff.EffectDuration * 1000) : 0,
                ObjectType = (ushort)song.Tier,
                SourceId = Id,
            }, ref at);
            foreach (var e in EnemiesNear(X, Y, radius))
            {
                var enemy = e;
                After(1, (w, t) => RelicDamage(enemy, AbilityDamage(eff.ImpactDamage), ref t, false));
            }
            // Vaelith's Final Aria: the aria itself (Player.CruciblePowers.cs)
            if (song.Item.RelicPower == "FinalAria")
                FinalAria(ref time);
            // the Lute of the Great Hunt: its hounds (Player.RelicPowers.cs)
            if (song.Item.RelicPower == "GreatHunt")
                GreatHunt();
            var berserkMs = (int)(eff.EffectDuration * 1000);
            var range = PartyRange(eff);
            foreach (var p in World.Players.Values)
            {
                if (p.Dead || p.DistTo(X, Y) > range)
                    continue;
                if (eff.Amount > 0)
                    ActivateHealHp(p, eff.Amount, false, this);
                if (berserkMs > 0)
                {
                    p.ApplyConditionEffect(ConditionEffectIndex.Berserk, berserkMs);
                    if (p != this)
                        p.BuffedBy(this, berserkMs, ConditionEffectIndex.Berserk);
                }
            }
            // the Encore: the song's full reach held as long as the fury
            InspireParty(eff, Math.Max(LingerMs, berserkMs), CrescendoMax);
            if (eff.Amount > 0)
                HealTurrets(X, Y, range, eff.Amount);
            if (berserkMs > 0)
                BuffTurrets(X, Y, range, ConditionEffectIndex.Berserk, berserkMs);
            EndSong();
        }
    }
}
