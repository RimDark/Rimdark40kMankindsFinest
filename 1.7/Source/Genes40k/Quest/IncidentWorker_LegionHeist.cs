using RimWorld;
using Verse;

namespace Genes40k;

public class IncidentWorker_LegionMaterialHeist  : IncidentWorker
{
	private GameComponent_UnlockedMaterials GameComp => GameComponent_UnlockedMaterials.Instance;
	
	protected override bool CanFireNowSub(IncidentParms parms)
	{
		if (!base.CanFireNowSub(parms))
		{
			return false;
		}
		if (parms.target is not Map map || GameComp == null)
		{
			return false;
		}

		if (ModsConfig.BiotechActive && map.GameConditionManager.ConditionIsActive(GameConditionDefOf.NoxiousHaze))
		{
			return false;
		}

		if (!GameComp.AnyLockedLegionMaterialRemaining())
		{
			return false;
		}
		
		return TryFindEntryCell(map, out _);
	}

	protected override bool TryExecuteWorker(IncidentParms parms)
	{
		if (parms.target is not Map map || GameComp == null)
		{
			return false;
		}

		if (!TryFindEntryCell(map, out var cell))
		{
			return false;
		}	
		var pawn = GenerateHeister();

		var legionMaterial = ThingMaker.MakeThing(GameComp.GetRandomLockedLegionMaterial());
		pawn.inventory.innerContainer.TryAdd(legionMaterial);
		
		DropPodUtility.DropThingsNear(cell, map, [pawn], canRoofPunch: false);

		var job = JobMaker.MakeJob(Genes40kDefOf.BEWH_WaitLegionHeist);
		pawn.jobs.jobQueue.EnqueueFirst(job);
		
		var title = def.letterLabel.Formatted().CapitalizeFirst();
		var text2 = def.letterText.Formatted(pawn.Named("PAWN")).AdjustedFor(pawn).CapitalizeFirst();
		SendStandardLetter(title, text2, def.letterDef, parms, pawn);
		return true;
	}

	private static Pawn GenerateHeister()
	{
		var kind = Genes40kDefOf.BEWH_FirstbornPawnLegionMaterialHeist;

		// The heister ends up factionless, but is generated under a hidden faction and released from it afterwards.
		// Mods that rewrite freshly generated pawns (Big and Small's infiltrators) only respect a pawn's xenotype
		// when it has a faction, so a factionless marine could come out as one of their xenotypes instead.
		var generationFaction = Faction.OfAncients;
		var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, generationFaction, forceGenerateNewPawn: true));
		if (pawn.Faction != null)
		{
			pawn.SetFactionDirect(null);
		}

		var xenotype = pawn.genes?.Xenotype;
		if (ModsConfig.BiotechActive && kind.xenotypeSet != null && (xenotype == null || !kind.xenotypeSet.Contains(xenotype) || pawn.def != kind.race))
		{
			Log.Warning($"[Mankind's Finest] Crashed astartes {pawn.LabelShort} was generated as xenotype '{xenotype?.defName ?? "none"}' (race '{pawn.def.defName}') instead of a space marine. Another mod changed the pawn after generation.");
		}

		return pawn;
	}

	private bool TryFindEntryCell(Map map, out IntVec3 cell)
	{
		var cellFound = CellFinder.TryFindRandomCell(map, c => map.reachability.CanReachColony(c), out var cellToLand);
		cell = cellToLand;
		return cellFound;
	}
}