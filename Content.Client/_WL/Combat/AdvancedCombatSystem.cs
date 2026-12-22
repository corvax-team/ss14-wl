using Content.Shared._WL.Combat;
using Content.Shared._WL.Combat.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Client._WL.Combat;

public sealed partial class AdvancedCombatSystem : SharedAdvancedCombatSystem
{
    protected override bool ThrowHeldItem(EntityUid uid, EntityCoordinates coordinates) { return false; }

    public override bool InRange(EntityUid user, EntityUid target, float range, ICommonSession? session)
    {
        var xform = Transform(target);
        var targetCoordinates = xform.Coordinates;
        var targetLocalAngle = xform.LocalRotation;

        return Interaction.InRangeUnobstructed(user, target, targetCoordinates, targetLocalAngle, range, overlapCheck: false);
    }
}
