using Content.Shared._WL.Combat.Components;

namespace Content.Shared._WL.Combat.Events;

[ByRefEvent]
public record struct AfterCombatActionEvent(EntityUid Source, CombatIntent Intent, bool Agressive);
