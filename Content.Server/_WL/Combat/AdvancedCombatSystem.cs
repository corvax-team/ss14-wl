using Content.Server.Hands.Systems;
using Content.Server.NPC.Components;
using Content.Server.NPC.Systems;
using Content.Shared._WL.Combat;
using Content.Shared._WL.Combat.Events;
using Content.Shared._WL.Combat.Systems;
using Robust.Shared.Map;

namespace Content.Server._WL.Combat;

public sealed partial class AdvancedCombatSystem : SharedAdvancedCombatSystem
{
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private NPCRetaliationSystem _retilate = default!;

    protected override bool ThrowHeldItem(EntityUid uid, EntityCoordinates coordinates) =>
        _hands.ThrowHeldItem(uid, coordinates);

    [SubscribeLocalEvent]
    private void OnAfterCombat(Entity<NPCRetaliationComponent> ent, ref AfterCombatActionEvent args)
    {
        if (args.Agressive)
            _retilate.TryRetaliate(ent, args.Source);
    }
}
