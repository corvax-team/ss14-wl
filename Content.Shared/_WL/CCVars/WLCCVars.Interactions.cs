using Robust.Shared.Configuration;

namespace Content.Shared._WL.CCVars;

public sealed partial class WLCVars
{
    public static readonly CVarDef<bool> InvertWalk =
        CVarDef.Create("control.invert_walk", false, CVar.CLIENTONLY | CVar.ARCHIVE);
}
