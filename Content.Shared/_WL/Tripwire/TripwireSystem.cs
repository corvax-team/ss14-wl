using System.Numerics;
using Content.Shared._WL.Tripwire;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Components;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.Sticky;
using Content.Shared.Sticky.Components;
using Content.Shared.Sticky.Systems;
using Content.Shared.Tag;
using Content.Shared.Throwing;
using Content.Shared.Tools.Systems;
using Content.Shared.Trigger.Components;
using Content.Shared.Trigger.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Map.Components;
using Robust.Shared.Network;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Prototypes;

public sealed partial class TripwireSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private StickySystem _sticky = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private TriggerSystem _trigger = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedStackSystem _stack = default!;

    private static readonly ProtoId<TagPrototype> WallTag = "Wall";

    [SubscribeLocalEvent]
    private void OnStuck(Entity<TripwireTriggerComponent> ent, ref EntityStuckEvent args)
    {
        ent.Comp.State = TripwireState.Idle;
    }

    [SubscribeLocalEvent]
    private void OnUnstuck(Entity<TripwireTriggerComponent> ent, ref EntityUnstuckEvent args)
    {
        Disarm(ent);
    }

    [SubscribeLocalEvent]
    private void OnRemovedFromContainer(Entity<TripwireTriggerComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        Disarm(ent);
    }

    private void Disarm(Entity<TripwireTriggerComponent> ent)
    {
        if (ent.Comp.State == TripwireState.Triggered)
            return;

        ClearSegments(ent);
        ent.Comp.State = TripwireState.Idle;
    }

    [SubscribeLocalEvent]
    private void OnWireAfterInteract(Entity<TripwireWireComponent> wire, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target)
            return;

        if (!_tag.HasTag(target, WallTag))
            return;

        if (_net.IsClient)
        {
            args.Handled = true;
            return;
        }

        if (wire.Comp.PendingItem is { } pending
            && (TerminatingOrDeleted(pending)
                || !TryComp<TripwireTriggerComponent>(pending, out var pt)
                || pt.State != TripwireState.Idle
                || !TryComp<StickyComponent>(pending, out var pendingSticky)
                || pendingSticky.StuckTo == null))
        {
            wire.Comp.PendingItem = null;
        }

        if (wire.Comp.PendingItem == null)
        {
            if (TryFindItem(target) is not { } found)
                return;

            wire.Comp.PendingItem = found;
            _popup.PopupEntity(Loc.GetString("tripwire-start"), args.User, args.User);

            args.Handled = true;
            return;
        }

        if (TryBuild(wire.Comp.PendingItem.Value, target, wire.Owner))
        {
            wire.Comp.PendingItem = null;
            _popup.PopupEntity(Loc.GetString("tripwire-successfully"), args.User, args.User);
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("tripwire-outside-radius"), args.User, args.User);
        }

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnSegmentInteractUsing(Entity<TripwireSegmentComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_tool.HasQuality(args.Used, SharedToolSystem.CutQuality))
            return;

        args.Handled = _tool.UseTool(
            args.Used,
            args.User,
            ent,
            1f,
            SharedToolSystem.CutQuality,
            new TripwireCutEvent());
    }

    [SubscribeLocalEvent]
    private void OnSegmentCut(Entity<TripwireSegmentComponent> ent, ref TripwireCutEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        if (TryComp<TripwireTriggerComponent>(ent.Comp.Item, out var triggerComp))
            Disarm((ent.Comp.Item, triggerComp));

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnSegmentCollide(Entity<TripwireSegmentComponent> ent, ref StartCollideEvent args)
    {
        if (_net.IsClient)
            return;

        if (!HasComp<MobStateComponent>(args.OtherEntity))
            return;

        if (!TryComp<PhysicsComponent>(args.OtherEntity, out var otherPhys) || otherPhys.CollisionMask != (int)CollisionGroup.MobLayer)
            return;

        var item = ent.Comp.Item;

        if (!TryComp<TripwireTriggerComponent>(item, out var triggerComp) || triggerComp.State != TripwireState.Armed)
            return;

        if (triggerComp.Ignored.Contains(args.OtherEntity))
            return;

        if (!TryComp<InputMoverComponent>(args.OtherEntity, out var mover) || !mover.Sprinting)
            return;

        triggerComp.State = triggerComp.Disposable ? TripwireState.Triggered : TripwireState.Idle;

        ClearSegments((item, triggerComp));

        if (triggerComp.UnstickOnTrigger && TryComp<StickyComponent>(item, out var sticky))
            _sticky.ForceUnstick((item, sticky));

        if (triggerComp.ThrowOnTrigger)
        {
            var victim = args.OtherEntity;
            var grenadePos = _transform.GetWorldPosition(item);
            var toVictim = _transform.GetWorldPosition(victim) - grenadePos;

            var heading = TryComp<PhysicsComponent>(victim, out var phys)
                ? phys.LinearVelocity
                : Vector2.Zero;

            Vector2 throwDir;

            if (heading.LengthSquared() > 0.25f)
            {
                var cross = toVictim.X * heading.Y - toVictim.Y * heading.X;
                var side = (cross >= 0f ? 1f : -1f) * -1f;

                var (sin, cos) = MathF.SinCos(side * MathF.PI / 4f);
                var h = heading.Normalized();

                throwDir = new Vector2(h.X * cos - h.Y * sin, h.X * sin + h.Y * cos);
            }
            else
            {
                throwDir = toVictim.LengthSquared() > 0.01f ? toVictim.Normalized() : Vector2.UnitX;
            }

            _throwing.TryThrow(item, throwDir * triggerComp.TripwireThrowDistance, triggerComp.TripwireThrowSpeed);
        }

        if (HasComp<TimerTriggerComponent>(item))
        {
            _trigger.ActivateTimerTrigger(item, args.OtherEntity);
        }
        else
        {
            _trigger.Trigger(item, args.OtherEntity);
        }
    }

    [SubscribeLocalEvent]
    private void OnSegmentEndCollide(Entity<TripwireSegmentComponent> ent, ref EndCollideEvent args)
    {
        if (_net.IsClient)
            return;

        if (!TryComp<TripwireTriggerComponent>(ent.Comp.Item, out var triggerComp))
            return;

        var mob = args.OtherEntity;

        foreach (var seg in triggerComp.Segments)
        {
            if (seg == ent.Owner || TerminatingOrDeleted(seg))
                continue;

            if (_physics.GetEntitiesIntersectingBody(seg, (int)CollisionGroup.MobLayer).Contains(mob))
                return;
        }

        triggerComp.Ignored.Remove(mob);
    }

    [SubscribeLocalEvent]
    private void OnSegmentTerminating(Entity<TripwireSegmentComponent> ent, ref EntityTerminatingEvent args)
    {
        if (!TryComp<TripwireTriggerComponent>(ent.Comp.Item, out var triggerComp))
            return;

        if (!triggerComp.Segments.Remove(ent))
            return;

        Disarm((ent.Comp.Item, triggerComp));
    }

    [SubscribeLocalEvent]
    private void OnItemTerminating(Entity<TripwireTriggerComponent> ent, ref EntityTerminatingEvent args)
    {
        ClearSegments(ent);
    }

    private bool TryBuild(EntityUid item, EntityUid farWall, EntityUid wire)
    {
        if (_net.IsClient)
            return false;

        if (!TryComp<TripwireTriggerComponent>(item, out var triggerComp)
            || !TryComp<StickyComponent>(item, out var sticky)
            || sticky.StuckTo is not { } nearWall)
            return false;

        var xform = Transform(nearWall);

        if (xform.GridUid is not { } grid
            || Transform(farWall).GridUid != grid
            || !TryComp<MapGridComponent>(grid, out var gridComp))
            return false;

        var a = _map.CoordinatesToTile(grid, gridComp, xform.Coordinates);
        var b = _map.CoordinatesToTile(grid, gridComp, Transform(farWall).Coordinates);
        var d = b - a;

        if (d == Vector2i.Zero || (d.X != 0 && d.Y != 0))
            return false;

        var gap = Math.Abs(d.X + d.Y) - 1;

        if (gap < 1 || gap > triggerComp.MaxGap)
            return false;

        var step = new Vector2i(Math.Sign(d.X), Math.Sign(d.Y));

        if (TryComp<StackComponent>(wire, out var stack) && stack.Count < gap)
            return false;

        for (var i = 1; i <= gap; i++)
        {
            if (IsWallAt(grid, gridComp, a + step * i))
                return false;
        }

        for (var i = 1; i <= gap; i++)
        {
            var coords = _map.GridTileToLocal(grid, gridComp, a + step * i);
            var seg = SpawnAttachedTo(triggerComp.SegmentProto, coords);
            Comp<TripwireSegmentComponent>(seg).Item = item;

            if (step.X == 0)
                _transform.SetLocalRotation(seg, Angle.FromDegrees(90));

            triggerComp.Segments.Add(seg);
        }

        foreach (var seg in triggerComp.Segments)
        {
            foreach (var other in _physics.GetEntitiesIntersectingBody(seg, (int)CollisionGroup.MobLayer))
            {
                if (HasComp<MobStateComponent>(other))
                    triggerComp.Ignored.Add(other);
            }
        }

        triggerComp.State = TripwireState.Armed;

        if (stack != null)
            _stack.ReduceCount((wire, stack), gap);

        return true;
    }

    private void ClearSegments(Entity<TripwireTriggerComponent> triggerComp)
    {
        var list = triggerComp.Comp.Segments.ToArray();
        triggerComp.Comp.Segments.Clear();

        foreach (var seg in list)
        {
            if (!TerminatingOrDeleted(seg))
                QueueDel(seg);
        }

        triggerComp.Comp.Ignored.Clear();
    }

    private bool IsWallAt(EntityUid grid, MapGridComponent comp, Vector2i tile)
    {
        foreach (var anchored in _map.GetAnchoredEntities(grid, comp, tile))
        {
            if (_tag.HasTag(anchored, WallTag))
                return true;
        }
        return false;
    }

    private EntityUid? TryFindItem(EntityUid wall)
    {
        foreach (var ent in _sticky.GetStuckEntities(wall))
        {
            if (TryComp<TripwireTriggerComponent>(ent, out var triggerComp) && triggerComp.State == TripwireState.Idle)
                return ent;
        }

        return null;
    }
}
