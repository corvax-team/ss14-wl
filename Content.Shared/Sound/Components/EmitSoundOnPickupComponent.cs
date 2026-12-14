using Robust.Shared.GameStates;

namespace Content.Shared.Sound.Components;

/// <summary>
/// Simple sound emitter that emits sound on entity pickup
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class EmitSoundOnPickupComponent : BaseEmitSoundComponent
{
    // WL-Changes-Start
    [DataField, AutoNetworkedField]
    public bool PlayWhenStealthy = false;
    // WL-Changes-End
}
