using Content.Shared.Alert;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Combat.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AdvancedCombatComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool InCombat;

    [DataField, AutoNetworkedField]
    public float CombatCollideModifier = 10f;

    [DataField, AutoNetworkedField]
    public bool EnableByIndicator = true;

    [DataField("actions")]
    public Dictionary<CombatAction, float> ActionsChances = new();

    [DataField("baseResist")]
    public Dictionary<CombatResist, float> BaseResistChances = new();

    [DataField("combatResist")]
    public Dictionary<CombatResist, float> CombatResistChances = new();

    #region Disarm

    [DataField, AutoNetworkedField]
    public TimeSpan KnockdownTime = TimeSpan.FromSeconds(1);

    [DataField]
    public float PushSpeed = 10f;

    [DataField]
    public float DisarmStaminaDamage = 5f;

    [DataField("disarmSuccessSound")]
    public SoundSpecifier DisarmSuccessSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    #endregion

    [DataField]
    public HashSet<CombatIntent> AgressiveIntents = new();

    [DataField]
    public float DisarmRange = 1.5f;
}

[Serializable, NetSerializable]
public enum CombatIntent {
    None = 0,
    Disarm = 1,
    Grab = 2,
    Harm = 3
}

[Serializable, NetSerializable]
public enum CombatAction {
    None = 0,
    Push = 1,
    Disarm = 2,
    Knockdown = 3
}

[Serializable, NetSerializable]
public enum CombatResist {
    None = 0,
    Push = 1,
    Disarm = 2,
    Knockdown = 3
}
