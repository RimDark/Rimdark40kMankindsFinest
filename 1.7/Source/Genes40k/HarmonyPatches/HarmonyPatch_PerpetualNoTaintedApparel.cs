using HarmonyLib;
using RimWorld;

namespace Genes40k;

[HarmonyPatch(typeof(Apparel), nameof(Apparel.Notify_PawnKilled))]
public class PerpetualNoTaintedApparel
{
    public static void Prefix(Apparel __instance, out bool __state)
    {
        __state = __instance.WornByCorpse;
    }

    public static void Postfix(Apparel __instance, bool __state)
    {
        if (__state || !__instance.WornByCorpse)
        {
            return;
        }

        var wearer = __instance.Wearer;
        var perpetualGene = wearer?.genes?.GetFirstGeneOfType<Gene_Perpetual>();

        //Only pawns that will resurrect keep their apparel untainted
        if (perpetualGene == null || perpetualGene.DontAddToPerpetualTracker || wearer.PawnHasAlteredCarbonStack())
        {
            return;
        }

        __instance.WornByCorpse = false;
    }
}
