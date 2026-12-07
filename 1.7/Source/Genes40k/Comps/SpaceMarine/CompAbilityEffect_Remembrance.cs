using RimWorld;
using Verse;

namespace Genes40k;

public class CompAbilityEffect_Remembrance : CompAbilityEffect
{
    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        var pawn = parent.pawn;

        if (target.Thing is not Corpse corpse)
        {
            return;
        }

        foreach (var allDef in DefDatabase<SkillDef>.AllDefs)
        {
            var pawnSkill = pawn.skills.GetSkill(allDef);
            var corpseSkill = corpse.InnerPawn.skills.GetSkill(allDef);

            var xpToGive = corpseSkill.XpTotalEarned * 0.05f * pawn.GetStatValue(StatDefOf.GlobalLearningFactor);

            pawnSkill.Learn(xpToGive);
        }
            
        // Food need can be disabled, e.g. by the living saint gene
        var food = pawn.needs?.food;
        if (food != null)
        {
            food.CurLevelPercentage += 0.05f;
        }
        corpse.Strip();
        corpse.Destroy();
    }
    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        var corpse = target.Thing as Corpse;
        return corpse != null && corpse.InnerPawn.RaceProps.Humanlike;
    }
}