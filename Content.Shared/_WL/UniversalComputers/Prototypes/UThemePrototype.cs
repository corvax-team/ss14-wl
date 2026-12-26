using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using System.Numerics;

namespace Content.Shared._WL.UComputers.Prototypes;

[Prototype]
public sealed partial class UThemePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    private LocId Name { get; set; }

    [ViewVariables(VVAccess.ReadOnly)]
    public string LocalizedName => Loc.GetString(Name);

    [DataField]
    public SpriteSpecifier? Icon;

    [DataField("wallpaper")]
    public string? BackgroundImagePath;

    [DataField]
    public Vector2 BackgroundScale = Vector2.One;

    [DataField]
    public Dictionary<ButtonStateTheme, Color> ButtonsColors = new();
}

public enum ButtonStateTheme
{
    Base,
    Hovered,
    Pressed,
    Choosed
}
