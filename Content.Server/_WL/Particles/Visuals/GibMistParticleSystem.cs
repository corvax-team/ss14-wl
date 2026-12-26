using Content.Shared._WL.Particles;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Gibbing;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._WL.Particles;

public sealed partial class GibMistParticleSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    [SubscribeLocalEvent]
    private void OnBeingGibbed(Entity<BloodstreamComponent> ent, ref BeingGibbedEvent args)
    {
        var color = Color.Red;
        var contents = ent.Comp.BloodReferenceSolution.Contents;

        if (contents.Count > 0 && _proto.TryIndex(contents[0].Reagent.Prototype, out ReagentPrototype? reagentProto))
            color = reagentProto.SubstanceColor;

        RaiseNetworkEvent(new GibMistParticleEvent(_transform.GetMapCoordinates(ent), color), Filter.Pvs(ent.Owner));
    }
}
