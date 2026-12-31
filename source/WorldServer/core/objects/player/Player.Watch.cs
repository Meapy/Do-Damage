using System.Collections.Generic;
using Shared.resources;
using WorldServer.core.structures;

namespace WorldServer.core.objects
{
    // What the client says it did, told to the server's private part as it comes in
    // (source/Directory.Build.targets). Without that part the partial methods are empty: nothing
    // is kept, and everything is taken as it always was. All on the world's thread.
    public partial class Player
    {
        // a Move, before it's taken; refused, the player stays where the server has them
        partial void OnMove(int time, float x, float y, ref bool take);
        // put somewhere by the server (a Goto of ours is on its way), and a Goto's answer
        partial void OnPutAt(float x, float y);
        partial void OnGotoAck();
        // a shot of ours, before it's taken; refused, it still uses up its roll
        partial void OnShot(int time, Item item, int slot, Position from, float angle, ref bool take);
        // monsters' shots the client has taken in, and when by its clock (-1: it says it has no such
        // shooter): first with the time open to be put right, then as it stands
        partial void OnShotsTold(List<ValidatedProjectile> shots, ref int time);
        partial void OnShotsSeen(List<ValidatedProjectile> shots, int time);
        // a tick sent, after every shot sent before it; and answered, before its time is noted
        partial void OnTickSent(int tickId);
        partial void OnTickAnswered(int tickId);
        // the client says ground hurt us
        partial void OnGroundTold();
        // the keys the client says are held (ReplayRecorder.Key* bits; 255: it can tell them)
        partial void OnKeys(byte keys);
        // what the client says of one of them: that it hit us, or something else
        partial void OnShotAnswered(ValidatedProjectile shot, bool hitUs);
        // our shot said to have hit something, before it does
        partial void OnHit(ValidatedProjectile shot, Entity target, int time, ref bool take);
        // hurt by a monster's shot, after the damage is off our health
        partial void OnShotHurt(int damage);
        // damage about to come off our health, after all that lessens it
        partial void OnTake(ref int damage);
        // whether what we do hurts monsters
        partial void OnDeal(ref bool counts);
        // asked for the Nexus
        partial void OnEscape();
        // a boss we hurt has fallen; and a white bag's item has dropped for us
        partial void OnBossFell(Enemy boss);
        partial void OnWhiteBag(Item item);
        // whether a kill's experience and the records a death pays for are counted
        partial void OnEarn(ref bool counts);

        internal bool TakesMove(int time, float x, float y)
        {
            var take = true;
            OnMove(time, x, y, ref take);
            return take;
        }

        internal bool TakesShot(int time, Item item, int slot, Position from, float angle)
        {
            var take = true;
            OnShot(time, item, slot, from, angle, ref take);
            return take;
        }

        internal bool Earns
        {
            get
            {
                var counts = true;
                OnEarn(ref counts);
                return counts;
            }
        }

        internal int Taken(int damage)
        {
            OnTake(ref damage);
            return damage;
        }

        internal bool Deals
        {
            get
            {
                var counts = true;
                OnDeal(ref counts);
                return counts;
            }
        }

        internal void EscapeAsked() => OnEscape();
        internal void BossFell(Enemy boss) => OnBossFell(boss);
        internal void WhiteBagFor(Item item) => OnWhiteBag(item);
        internal void KeysTold(byte keys) => OnKeys(keys);
    }
}
