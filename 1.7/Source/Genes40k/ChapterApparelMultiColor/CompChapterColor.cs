using Core40k;
using Verse;

namespace Genes40k;

public class CompChapterColor : CompMultiColor
{
    public new CompProperties_ChapterColor Props => (CompProperties_ChapterColor)props;
    
    private Genes40kModSettings modSettings = null;
    protected Genes40kModSettings ModSettings => modSettings ??= LoadedModManager.GetMod<Genes40kMod>().GetSettings<Genes40kModSettings>();
    
    //Armor generated onto a pawn outside the player's faction stays unpainted unless a chapter is applied to it.
    private bool skipPlayerColours;
    protected bool UsePlayerColours => !skipPlayerColours;

    public override void Notify_Equipped(Pawn pawn)
    {
        skipPlayerColours = !InitialSet && pawn.Faction is not { IsPlayer: true };
        try
        {
            base.Notify_Equipped(pawn);
        }
        finally
        {
            skipPlayerColours = false;
        }
    }

    public override void InitialColors()
    {
        base.InitialColors();
        if (!UsePlayerColours)
        {
            return;
        }

        DrawColor = ModSettings?.chapterColorOne ?? DrawColor;
        DrawColorTwo = ModSettings?.chapterColorTwo ?? DrawColorTwo;
        DrawColorThree = ModSettings?.chapterColorThree ?? DrawColorThree;
    }

    //Going back to the base texture from an alternate form resets the colours; keep the chapter colours then too.
    public override void SetDefaultColors()
    {
        base.SetDefaultColors();
        DrawColor = ModSettings?.chapterColorOne ?? DrawColor;
        DrawColorTwo = ModSettings?.chapterColorTwo ?? DrawColorTwo;
        DrawColorThree = ModSettings?.chapterColorThree ?? DrawColorThree;
    }
}