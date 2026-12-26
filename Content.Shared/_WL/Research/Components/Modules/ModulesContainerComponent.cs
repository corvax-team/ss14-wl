using Content.Shared._WL.Research.Systems;
using Content.Shared._WL.Research.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Lathe;
using Content.Shared.Research.Prototypes;
using Content.Shared.Tools;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype;

namespace Content.Shared._WL.Research.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class ModulesContainerComponent : Component
{
    [DataField(required: true)]
    public ProtoId<ToolQualityPrototype> ExtractTool;

    [DataField]
    public float ExtractDelay = 3f;

    [DataField]
    public SoundSpecifier InsertionSound = new SoundPathSpecifier("/Audio/Items/pistol_magin.ogg");

    [DataField]
    public SoundSpecifier ExtractionSound = new SoundPathSpecifier("/Audio/Items/pistol_magout.ogg");

    [ViewVariables]
    public Container ModulesContainer = default!;
    public const string ContainerName = "modules_slots";

    [DataField("maxModules")]
    public int ModuleSlots = 3;

    [DataField("canActivate")]
    public bool CanActivateModules;

    [DataField]
    public bool ModulesUnlocked = true;

    [DataField]
    public EntityUid? CurrentModule;

    public TimeSpan ColdStartTime;

    [DataField]
    public TimeSpan BaseColdStartCooldown = TimeSpan.FromSeconds(3);

    [ViewVariables]
    public TimeSpan CurrentColdStartCooldown = TimeSpan.FromSeconds(3);

    public ColdStartState StartState = ColdStartState.Idle;
}

public enum ColdStartState
{
    Idle = 0,
    Starting = 1,
    Ready = 2,
    Invalid = 3
}

[Serializable, NetSerializable]
public sealed partial class TryExtractModuleEvent : SimpleDoAfterEvent
{
    public NetEntity Module;

    public TryExtractModuleEvent(NetEntity module)
    {
        Module = module;
    }
}

[ByRefEvent]
public record struct ModuleInsertedEvent(EntityUid Module);

[ByRefEvent]
public record struct ModuleRemovedEvent(EntityUid Module);
