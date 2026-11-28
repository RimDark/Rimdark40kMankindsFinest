using System;
using System.Collections.Generic;
using System.Linq;
using Core40k;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Genes40k;

public class Ability_SteelRain : VEF.Abilities.Ability
{
    protected DefModExtension_DropPod defMod = null;

    public override bool CanHitTarget(LocalTargetInfo target, bool sightCheck)
    {
        if (CasterPawn?.Map?.Biome != null && CasterPawn.Map.Biome.inVacuum)
        {
            return false;
        }
        return base.CanHitTarget(target, sightCheck);
    }
    
    public override string ExtraLabelMouseAttachment(LocalTargetInfo target)
    {
        if (CasterPawn?.Map?.Biome != null && CasterPawn.Map.Biome.inVacuum)
        {
            return "BEWH.MankindsFinest.Ability.CantUseInVacuum".Translate(def.label);
        }
        return null;
    }
    
    public override void Cast(params GlobalTargetInfo[] targets)
    {
        base.Cast(targets);
        foreach (var globalTargetInfo in targets)
        {
            var possibleCells = GenRadial.RadialCellsAround(globalTargetInfo.Cell, GetRadiusForPawn(), useCenter: true).Where(c => c.InBounds(pawn.Map) && !c.Fogged(pawn.Map)).ToList();

            var cellsToSpawn = new List<IntVec3>();
            if (!possibleCells.Where(c => c.GetEdifice(pawn.Map) == null).TryRandomElement(out var initialCell))
            {
                continue;
            }
                
            cellsToSpawn.Add(initialCell);
            possibleCells.Remove(initialCell);

            defMod = def.GetModExtension<DefModExtension_DropPod>();
            for (var i = 0; i < defMod.dropPodAmount-1; i++)
            {
                if (!possibleCells.Where(c => cellsToSpawn.All(c2 => c2.DistanceTo(c) > 5) && c.GetEdifice(pawn.Map) == null).TryRandomElement(out var spawnCell))
                {
                    break;
                }
                cellsToSpawn.Add(spawnCell);
                possibleCells.Remove(spawnCell);
            }
            SpawnSkyfaller(cellsToSpawn);
        }
    }

    // The faction is hidden and only generated with the world, so it is missing in saves
    // where the mod was added later or where another mod controlled faction generation.
    protected static Faction GetOrCreateFaction(FactionDef factionDef)
    {
        var faction = Find.FactionManager.FirstFactionOfDef(factionDef);
        if (faction != null)
        {
            return faction;
        }

        FactionGenerator.CreateFactionAndAddToManager(factionDef);
        faction = Find.FactionManager.FirstFactionOfDef(factionDef);
        if (faction == null)
        {
            return null;
        }

        // Start out with the same stance towards everyone as the player has
        foreach (var other in Find.FactionManager.AllFactionsListForReading)
        {
            if (other == faction || other.IsPlayer)
            {
                continue;
            }

            var playerRelation = Faction.OfPlayer.RelationWith(other, true);
            if (playerRelation == null)
            {
                continue;
            }

            faction.SetRelation(new FactionRelation(other, playerRelation.kind)
            {
                baseGoodwill = playerRelation.baseGoodwill,
            });
        }

        return faction;
    }

    protected virtual void SpawnSkyfaller(List<IntVec3> cellsToSpawn)
    {
        if (defMod.fromFaction == null)
        {
            return;
        }
        
        var faction = GetOrCreateFaction(defMod.fromFaction);

        if (faction == null)
        {
            Log.Error($"[Mankind's Finest] {def.defName}: could not find or create faction {defMod.fromFaction.defName}, no drop pods were spawned.");
            return;
        }

        var offworldMarine = Find.FactionManager.FirstFactionOfDef(Genes40kDefOf.BEWH_OffworldMarinesFaction);

        if (offworldMarine != null)
        {
            var goodwill = offworldMarine.PlayerGoodwill;
            if (goodwill < 0f)
            {
                Faction.OfPlayer.TryAffectGoodwillWith(offworldMarine, Math.Abs(goodwill), canSendMessage: false, canSendHostilityLetter: false, HistoryEventDefOf.PeaceTalksSuccess);
            }
        }

        foreach (var cell in cellsToSpawn)
        {
            var innerThing = (Building_DropDrop)ThingMaker.MakeThing(defMod.innerThing);
                
            innerThing.SetFactionDirect(faction);
                
            var pawnsToSpawn = new List<Pawn>();

            var drawColor = new Color(1f, 1f, 1f, 0.2f);
            
            for (var i = 0; i < defMod.marinesToSpawn; i++)
            {
                var spawnPawn = PawnGenerator.GeneratePawn(Genes40kDefOf.BEWH_FirstbornPawn, faction);
                var chapter = defMod.chapterColour ?? Genes40kUtils.SetupChapterForPawn(spawnPawn, !defMod.usePlayerColours);

                if (chapter != null)
                {
                    drawColor = chapter.primaryColour;
                }
                    
                pawnsToSpawn.Add(spawnPawn);
            }

            foreach (var pawnToSpawn in pawnsToSpawn)
            {
                foreach (var apparel in pawnToSpawn.apparel.WornApparel.Where(apparel => apparel.HasComp<CompBiocodable>()))
                {
                    apparel.GetComp<CompBiocodable>().CodeFor(pawnToSpawn);
                }

                if (pawnToSpawn.equipment?.Primary?.TryGetComp<CompBiocodable>() is { } primaryBiocodable)
                {
                    primaryBiocodable.CodeFor(pawnToSpawn);
                }
            }
            
            innerThing.DrawColor = drawColor;
            innerThing.marinesToSpawn = pawnsToSpawn;

            var skyfaller = SkyfallerMaker.SpawnSkyfaller(defMod.skyFaller, innerThing, cell, pawn.Map);
            skyfaller.DrawColor = drawColor;
        }
    }
}