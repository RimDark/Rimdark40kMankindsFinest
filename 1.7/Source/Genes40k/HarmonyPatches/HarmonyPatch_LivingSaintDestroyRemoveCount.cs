using HarmonyLib;
using Verse;

namespace Genes40k;

[HarmonyPatch(typeof(Pawn), "Destroy")]
public class LivingSaintDestroyRemoveCount
{
    public static void Postfix(Pawn __instance, DestroyMode mode)
    {
        //Dying also destroys the pawn (KillFinalize); dead saints must stay tracked so they can return
        if (mode == DestroyMode.KillFinalize || __instance?.genes == null || __instance.Dead || !__instance.IsLivingSaint())
        {
            return;
        }

        var gComp = Current.Game.GetComponent<GameComponent_LivingSaint>();
        gComp.RemoveSaintFromSpawnable(__instance);
    }
}
