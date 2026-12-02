using Shared.resources;
using WorldServer.core.structures;
using WorldServer.core.worlds;

namespace WorldServer.core.objects
{
    // The Royal Guard (the Unforgotten Scepter's `guard`, the Elder Forgotten King's white bag): the
    // two great statues that stood before the Forgotten King's throne, Tom (the big one) and Jerry
    // (the small one), answer whoever holds his scepter now.
    //
    // Every decree calls them (AERoyalDecree): any not already at the King's side rise there out of
    // a red mist, and both stay GuardMs after the last decree, so a King who keeps decreeing keeps
    // his guard. Their fighting is their behaviour's (BehaviorDb.DoomedAllies.cs): both go for the
    // Condemned first. Tom marches on them, firing rings of stone and bursts of fire; Jerry circles
    // the King, as he circled the old one, firing at them. Their shots are the King's, so what they
    // kill counts as his, and a Condemned enemy they bring down pays tribute as any other.
    //
    // Tom answers the decree: as the seal lands, if he stands within TomLeapReach of it he leaps
    // there and brings his fists down on it, TomSlamDamage to the enemies within TomSlamRadius,
    // their armour broken for TomSlamBrokenMs.
    public partial class Player
    {
        public const string TomId = "Royal Guard Tom";
        public const string JerryId = "Royal Guard Jerry";
        public const float TomLeapReach = 14;
        public const float TomSlamRadius = 2.5f;
        public const int TomSlamDamage = 420;
        public const int TomSlamBrokenMs = 3000;
        // how long after the seal lands Tom's fists come down
        public const int TomSlamDelayMs = 180;
        // the Forgotten King's red, the guard's mist and Tom's slam
        public const uint GuardColor = 0xFFE04040;

        private Entity _tom, _jerry;
        private long _guardUntil;

        private bool Serves(Entity guard) => guard != null && !guard.Dead && guard.World == World && World != null;

        // a decree with a `guard`: calls the guard, or keeps them a while longer
        private void CallGuard(int guardMs)
        {
            if (World == null || guardMs <= 0)
                return;
            _guardUntil = Now + guardMs;
            _tom = Serves(_tom) ? _tom : RaiseGuard(TomId, -1.5f, guardMs);
            _jerry = Serves(_jerry) ? _jerry : RaiseGuard(JerryId, 1.5f, guardMs);
        }

        private Entity RaiseGuard(string id, float side, int guardMs)
        {
            var at = new Position(X + side, Y + 0.5f);
            var guard = SpawnAlly(id, at, 0);
            if (guard == null)
                return null;
            RelicFx(Fx.Pillar, guard, at, 1.5f, 0xFFB8B0B0);
            RelicFx(Fx.Forgotten, guard, at, 1, GuardColor, 900);
            DismissLater(guard, guardMs);
            return guard;
        }

        // dismissed once no decree has kept it for guardMs (each decree checks again when its own
        // time is up); one that's no longer this King's guard goes at once
        private void DismissLater(Entity guard, int ms)
        {
            var world = guard.World;
            world?.StartNewTimer(ms, (w, t) =>
            {
                if (guard.World != w)
                    return;
                var kept = (guard == _tom || guard == _jerry) && World == w && !Dead;
                var left = (int)(_guardUntil - Now);
                if (kept && left > 50)
                {
                    DismissLater(guard, left);
                    return;
                }
                RelicFx(Fx.Forgotten, guard, PosOf(guard), 1, GuardColor, 500);
                w.LeaveWorld(guard);
                if (guard == _tom)
                    _tom = null;
                if (guard == _jerry)
                    _jerry = null;
            });
        }

        // the seal has landed at `spot`: Tom leaps to it and slams
        private void TomAnswers(Position spot)
        {
            if (!Serves(_tom) || _tom.DistTo(spot.X, spot.Y) > TomLeapReach)
                return;
            var tom = _tom;
            After(TomSlamDelayMs, (w, t) =>
            {
                if (!Serves(tom))
                    return;
                RelicFx(Fx.Forgotten, tom, PosOf(tom), 1, GuardColor, 300);
                tom.Move(spot.X, spot.Y);
                RelicFx(Fx.Earthshaker, tom, spot, TomSlamRadius, GuardColor, 900);
                foreach (var e in EnemiesNear(spot.X, spot.Y, TomSlamRadius))
                {
                    if (e.HasConditionEffect(ConditionEffectIndex.Invincible))
                        continue;
                    RelicDamage(e, TomSlamDamage, ref t, false);
                    if (!e.Dead)
                        e.ApplyConditionEffect(ConditionEffectIndex.ArmorBroken, TomSlamBrokenMs);
                }
            });
        }
    }
}
