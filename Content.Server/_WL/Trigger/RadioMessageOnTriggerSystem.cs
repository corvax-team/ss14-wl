using Content.Server.Radio.EntitySystems;
using Content.Shared._WL.Trigger.Components.Effects;
using Content.Shared.Pinpointer;
using Content.Shared.Trigger;
using Robust.Shared.Utility;

namespace Content.Server._WL.Trigger.Systems;

public sealed partial class RadioMessageOnTriggerSystem : XOnTriggerSystem<RadioMessageOnTriggerComponent>
{
    [Dependency] private NavMapSystem _navMap = default!;
    [Dependency] private RadioSystem _radio = default!;

    protected override void OnTrigger(Entity<RadioMessageOnTriggerComponent> ent, EntityUid target, ref TriggerEvent args)
    {
        var location = FormattedMessage.RemoveMarkupPermissive(_navMap.GetNearestBeaconString(target));
        var message = Loc.GetString(ent.Comp.Message, ("location", location));

        _radio.SendRadioMessage(ent.Owner, message, ProtoMan.Index(ent.Comp.RadioChannel), ent.Owner);
        args.Handled = true;
    }
}
