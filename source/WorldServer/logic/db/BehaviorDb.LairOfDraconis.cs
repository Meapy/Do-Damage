using System;
using System.Linq;
using Shared.resources;
using WorldServer.core.objects;
using WorldServer.core.worlds.impl;
using WorldServer.logic.behaviors;
using WorldServer.logic.loot;

namespace WorldServer.logic
{
    // The Lair of Draconis's hall: the four dragon statues pick the next dragon when hit to their last point (LodStatue; the
    // world does the rest, DraconisWorld.Hall.cs). The dragons are BehaviorDb.LairOfDraconis<Dragon>.cs, the Wyvern and its
    // helpers BehaviorDb.LairOfDraconisWyvern.cs. After Exalted Sanctum's port of the dungeon (AGPL-3.0).
    partial class BehaviorDb
    {
        private _ LairOfDraconis = () => LodHall(Behav(), false);
        private _ ElderLairOfDraconis = () => LodHall(Behav(), true);

        // the Elder lair (BehaviorDb.Elder.cs) is the same dungeon with Elder monsters: their health and damage are their XML's
        // (tools/make_elder.py), and they attack a third more often (LodFight.Volley)
        private static Ctor LodHall(Ctor db, bool elder)
        {
            string E(string id) => ElderDefines(id, elder);
            return db
                .Init(E("LOD Pyyr Statue"), new State(new LodStatue()))
                .Init(E("LOD Nikao Statue"), new State(new LodStatue()))
                .Init(E("LOD Limoz Statue"), new State(new LodStatue()))
                .Init(E("LOD Feargus Statue"), new State(new LodStatue()))
                // still through the fights; the world breaks it after the Wyvern's death
                .Init(E("LOD Altar of Draconis"), new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new DropPortalOnDeath("Elder Draconis Portal", elder ? 0 : 0.5, xAdjustment: -3, timeout: 120)));
        }
    }
}
