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
        private _ LairOfDraconis = () => Behav()
                .Init("LOD Pyyr Statue", new State(new LodStatue()))
                .Init("LOD Nikao Statue", new State(new LodStatue()))
                .Init("LOD Limoz Statue", new State(new LodStatue()))
                .Init("LOD Feargus Statue", new State(new LodStatue()))
                // still through the fights; the world breaks it after the Wyvern's death
                .Init("LOD Altar of Draconis", new State(
                    new ConditionEffectBehavior(ConditionEffectIndex.Invincible, true),
                    new DropPortalOnDeath("Elder Draconis Portal", 0.5, xAdjustment: -3, timeout: 120)));
    }
}
