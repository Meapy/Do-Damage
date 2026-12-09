using System;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.structures;
using WorldServer.networking.packets.outgoing;
using WorldServer.utils;

namespace WorldServer.logic.behaviors
{
    // One volley of a monster's shots, as Shoot sends it, for behaviours that pick their own angles
    // and starting points (AimedLaser, ShootTurning).
    internal static class EnemyShot
    {
        // a roll of the shot's damage (from the calling behaviour's Random, one per world thread), raised by the monster's damage scale and halved while Weak
        public static int Damage(Entity host, ProjectileDesc desc, Random rng)
        {
            var dmg = (double)rng.Next(desc.MinDamage, desc.MaxDamage);
            if (host is Enemy enemy)
                dmg *= enemy.DamageScale;
            if (host.HasConditionEffect(ConditionEffectIndex.Weak))
                dmg /= 2;
            return (int)dmg;
        }

        // `count` shots from `from`, the first at `angle` and each next `angleInc` further (radians)
        public static void Fire(Entity host, ProjectileDesc desc, int damage, Position from, float angle, float angleInc = 0, int count = 1)
        {
            if (count < 1 || host.World == null)
                return;
            host.World.BroadcastEnemyShootIfVisible(new EnemyShootMessage()
            {
                Spawned = host.Spawned,
                BulletId = host.GetNextBulletId(count),
                OwnerId = host.Id,
                StartingPos = from,
                Angle = angle,
                Damage = (short)damage,
                BulletType = (byte)desc.BulletType,
                AngleInc = angleInc,
                NumShots = (byte)count,
                ObjectType = host.ObjectType,
                ProjectileDesc = desc,
            }, host);
        }

        // how many of `count` shots a Dazed monster still fires (Shoot's rule: half, rounded up)
        public static int Shots(Entity host, int count) =>
            host.HasConditionEffect(ConditionEffectIndex.Dazed) ? (int)Math.Ceiling(count / 2.0) : count;
    }
}
