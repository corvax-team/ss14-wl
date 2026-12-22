using System.Numerics;
using Content.Shared._WL.Body.Events;
using Content.Shared._WL.Combat.Components;
using Content.Shared._WL.Combat.Events;
using Content.Shared._WL.CombatIndicator;
using Content.Shared._WL.Resist;
using Content.Shared.ActionBlocker;
using Content.Shared.Administration.Logs;
using Content.Shared.Alert;
using Content.Shared.Database;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Effects;
using Content.Shared.Input;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory.VirtualItem;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Input.Binding;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics.Joints;
using Robust.Shared.Player;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._WL.Combat.Systems;

public sealed partial class SharedGrabSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedAdvancedCombatSystem _combat = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedGunSystem _guns = default!;
    [Dependency] private StatusEffectsSystem _statusEffects = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedHandsSystem _handsSystem = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedVirtualItemSystem _virtual = default!;
    [Dependency] private SharedColorFlashEffectSystem _color = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;

    [Dependency] private ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private PullingSystem _pull = default!;

    [Dependency] private ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GrabberComponent, PullStoppedMessage>(OnPullStopped);
    }

    private void OnPullStopped(EntityUid uid, GrabberComponent comp, PullStoppedMessage args) =>
        FreeFromGrab(args.PulledUid, args.PullerUid);

    [SubscribeLocalEvent]
    private void OnThrow(Entity<CombatThrowerComponent> ent, ref BeforeThrowEvent args)
    {
        if (!TryComp<GrabberComponent>(ent, out var grabber) ||
                !TryComp<VirtualItemComponent>(args.ItemUid, out var virtualComp) ||
                !TryComp<CombatThrowableComponent>(virtualComp.BlockingEntity, out var throwable) ||
                !grabber.HardGrabStages.Contains(grabber.GrabStage))
            return;

        args.ItemUid = virtualComp.BlockingEntity;
        args.ThrowSpeed = ent.Comp.ThrowSpeed;

        _stamina.TakeStaminaDamage(ent, throwable.ThrowerStaminaDamage);
    }

    [SubscribeLocalEvent]
    private void OnThrownHit(Entity<CombatThrowableComponent> ent, ref ThrowDoHitEvent args)
    {
        if (ent.Comp.ThrowedCollidedStunDuration is {} throwedDuration &&
                (_stun.TryKnockdown(ent.Owner, throwedDuration, true, true, false, false)))
            _adminLogger.Add(LogType.DisarmedKnockdown, LogImpact.Medium, $"{ToPrettyString(ent):ent} knocked down by collide {ToPrettyString(args.Target):ent}");

        if (ent.Comp.ThrowedStunDuration is {} collideDuration &&
                (_stun.TryKnockdown(args.Target, collideDuration, true, true, false, false)))
            _adminLogger.Add(LogType.DisarmedKnockdown, LogImpact.Medium, $"{ToPrettyString(ent):ent} knocked down {ToPrettyString(args.Target):ent} while throwed.");

        _stamina.TakeStaminaDamage(args.Target, ent.Comp.HitStaminaDamage, source: ent);

        if (ent.Comp.LastThrowedDamage + ent.Comp.ThrowedDamageCooldown > _timing.CurTime)
            return;

        _stamina.TakeStaminaDamage(ent, ent.Comp.HitStaminaDamage, source: ent);
        var dmg = _damageable.ChangeDamage(ent.Owner, ent.Comp.HitDamage * _damageable.UniversalThrownDamageModifier, origin: ent);
        if (!dmg.Empty)
        {
            ent.Comp.LastThrowedDamage = _timing.CurTime;

            _color.RaiseEffect(Color.Red, new List<EntityUid> { ent.Owner }, Filter.Pvs(ent.Owner, entityManager: EntityManager));
            _guns.PlayImpactSound(args.Target, dmg, ent.Comp.HitSound, false);
        }

        Dirty(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnRespiratorCheck(Entity<GrabbableComponent> ent, ref InhaleModifierEvent args)
    {
        args.Modifier *= ent.Comp.RespiratorRatio;
    }

    [SubscribeLocalEvent]
    private void OnUseVirtual(Entity<VirtualItemComponent> ent, ref UseInHandEvent args)
    {
        if (!TryComp<GrabbableComponent>(ent.Comp.BlockingEntity, out var grabbable) ||
                !TryComp<GrabberComponent>(args.User, out var grabber) ||
                grabber.GrabStage == GrabStage.None)
            return;

        DoGrabAttack((args.User, grabber), (ent.Comp.BlockingEntity, grabbable));

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnGrabAlert(Entity<GrabberComponent> ent, ref GrabAlertEvent args)
    {
        if (args.Handled)
            return;

        if (!TryComp<PullerComponent>(ent, out var puller) ||
                puller.Pulling is not {} pullable ||
                !TryComp<GrabbableComponent>(pullable, out var grabbable))
            return;

        TryIncraceGrabStage(ent.AsNullable(), pullable);
    }

    [SubscribeLocalEvent]
    private void OnGrabbedAlert(Entity<GrabbableComponent> ent, ref GrabbedAlertEvent args)
    {
        if (args.Handled)
            return;

        if (_pull.GetPuller(ent) is not {} puller)
            return;

        TryUngrab(ent.AsNullable(), puller);
    }

    [SubscribeLocalEvent]
    private void OnResist(Entity<GrabbableComponent> ent, ref ResistMessage args)
    {
        if (_pull.GetPuller(ent) is not {} puller)
            return;

        TryUngrab(ent.AsNullable(), puller);
    }

    [SubscribeLocalEvent]
    private void OnUngrabDoAfter(Entity<GrabbableComponent> ent, ref UngrabDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        args.Handled = true;

        FreeFromGrab(ent.AsNullable());

        _audio.PlayPredicted(ent.Comp.UngrabSuccessSound, ent, ent);
    }

    [SubscribeLocalEvent]
    private void HandleMoveAttempt(Entity<GrabbableComponent> ent, ref UpdateCanMoveEvent args)
    {
        if (_pull.GetPuller(ent) is not {} puller ||
                !TryComp<GrabberComponent>(puller, out var grabber))
            return;

        if (IsHoldHardGrab((puller, grabber)))
            args.Cancel();
    }

    public bool IsHoldHardGrab(Entity<GrabberComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        return ent.Comp.HardGrabStages.Contains(ent.Comp.GrabStage);
    }

    public void DoGrabAttack(Entity<GrabberComponent?> ent, Entity<GrabbableComponent?> target, ICommonSession? session = null)
    {
        if (!Resolve(ent, ref ent.Comp, false) || !Resolve(target, ref target.Comp, false))
            return;

        if (!_combat.InRange(ent, target, ent.Comp.Range, session))
            return;

        if (_pull.GetPulling(ent) is {} pulled &&
                pulled != target.Owner)
            FreeFromGrab(pulled, ent.AsNullable());

        if (_pull.GetPuller(target) is {} other &&
                other != ent.Owner &&
                TryComp<GrabberComponent>(other, out var otherGrabber))
        {
            if (TryForceDecraceGrabStage(ent, target, (other, otherGrabber)))
            {
                _color.RaiseEffect(Color.Yellow, new List<EntityUid> { target.Owner }, Filter.Pvs(ent.Owner, entityManager: EntityManager));
                DoLungeAnimation(ent, ent, Angle.Zero, _transform.ToMapCoordinates(Transform(target).Coordinates), 1.5f, ent.Comp.GrabAnimation);
            }
        }
        else
        {
            if (TryIncraceGrabStage(ent, target))
            {
                _color.RaiseEffect(Color.Yellow, new List<EntityUid> { target.Owner }, Filter.Pvs(ent.Owner, entityManager: EntityManager));
                DoLungeAnimation(ent, ent, Angle.Zero, _transform.ToMapCoordinates(Transform(target).Coordinates), 1.5f, ent.Comp.GrabAnimation);
            }
        }

        _adminLogger.Add(LogType.DisarmedAction, $"{ToPrettyString(ent):ent} used grab on {ToPrettyString(target):ent}");
    }

    private bool TryForceDecraceGrabStage(
            Entity<GrabberComponent?> ent,
            Entity<GrabbableComponent?> target,
            Entity<GrabberComponent?> otherGrabber)
    {
        if (!Resolve(ent, ref ent.Comp) || !Resolve(target, ref target.Comp) || !Resolve(otherGrabber, ref otherGrabber.Comp))
            return false;

        var newStage = otherGrabber.Comp.GrabStage - 1;

        if (ent.Comp.GrabStagesCooldowns.TryGetValue(otherGrabber.Comp.GrabStage, out var cooldown) &&
                ent.Comp.LastGrab + cooldown > _timing.CurTime)
        {
            var failureLoc = newStage == GrabStage.Passive ? "grab-stage-cooldown-failure-first" : "grab-stage-cooldown-failure-stage-up";
            _popup.PopupEntity(Loc.GetString(failureLoc, ("target", target)), ent, ent, PopupType.SmallCaution);

            return false;
        }

        UpdateGrabTimer(ent);

        TryMakeGrabStage(otherGrabber, target, newStage);

        if (newStage is GrabStage.None)
            TryMakeGrabStage(ent, target, newStage + 1);

        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.GrabSuccessSound, target, AudioParams.Default.WithVariation(0.025f).WithVolume(5f));

        return true;
    }

    private bool TryIncraceGrabStage(Entity<GrabberComponent?> ent, Entity<GrabbableComponent?> target)
    {
        if (!Resolve(ent, ref ent.Comp) || !Resolve(target, ref target.Comp))
            return false;

        var newStage = ent.Comp.GrabStage + 1;

        var stageIncraced = true;

        if (!GrabStage.IsDefined(newStage))
        {
            newStage = ent.Comp.GrabStage;
            stageIncraced = false;
        }

        if (ent.Comp.GrabStagesCooldowns.TryGetValue(newStage, out var cooldown) &&
                ent.Comp.LastGrab + cooldown > _timing.CurTime)
        {
            var failureLoc = newStage == GrabStage.Passive ? "grab-stage-cooldown-failure-first" : "grab-stage-cooldown-failure-stage-up";
            _popup.PopupEntity(Loc.GetString(failureLoc, ("target", target)), ent, ent, PopupType.SmallCaution);

            return false;
        }

        if (!stageIncraced)
        {
            DoMaxGrabAttack(ent, target);
            return true;
        }

        if (!TryMakeGrabStage(ent, target, newStage))
            return false;

        var locId = "";
        var type = PopupType.Small;

        switch (newStage)
        {
            case GrabStage.Passive:
                locId = "grab-stage-passive-success";
                type = PopupType.Small;
                break;

            case GrabStage.Active:
                locId = "grab-stage-active-success";
                type = PopupType.Medium;
                break;

            case GrabStage.Hard:
                locId = "grab-stage-hard-success";
                type = PopupType.MediumCaution;
                break;
        }

        if (newStage is not GrabStage.None)
            UpdateGrabTimer(ent);

        MakeSpecializedPopup(ent, target, locId, type);

        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.GrabSuccessSound, target, AudioParams.Default.WithVariation(0.025f).WithVolume(5f));

        return true;
    }

    private void UpdateGrabTimer(Entity<GrabberComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.LastGrab = _timing.CurTime;

        Dirty(ent, ent.Comp);
    }

    private bool TryMakeGrabStage(Entity<GrabberComponent?> ent, Entity<GrabbableComponent?> target, GrabStage stage)
    {
        if (!Resolve(ent, ref ent.Comp) || !Resolve(target, ref target.Comp))
            return false;

        if (ent.Comp.GrabHandsRequired.TryGetValue(stage, out var handsReq))
        {
            var virtualHands = 0;
            foreach (var held in _handsSystem.EnumerateHeld(ent.Owner))
            {
                if (!TryComp<VirtualItemComponent>(held, out var virtualEnumed) || virtualEnumed.BlockingEntity != target.Owner)
                    continue;

                virtualHands++;
            }

            if (virtualHands > handsReq)
                FreeFromGrab(target);
            else
                handsReq -= virtualHands;
        }

        switch (stage)
        {
            case GrabStage.None:
                FreeFromGrab(target.AsNullable());
                break;

            case GrabStage.Passive:
                if (!_pull.TryStartPull(ent, target))
                    return false;
                _alerts.ShowAlert(ent.Owner, ent.Comp.GrabAlert, 0);
                break;

            case GrabStage.Active:
                if (!_pull.TryStartPull(ent, target))
                    return false;
                _alerts.ShowAlert(ent.Owner, ent.Comp.GrabAlert, 1);
                _alerts.ShowAlert(target.Owner, target.Comp.GrabbedAlert, 0);
                break;

            case GrabStage.Hard:
                if (!_pull.TryStartPull(ent, target))
                    return false;
                _alerts.ShowAlert(ent.Owner, ent.Comp.GrabAlert, 2);
                _alerts.ShowAlert(target.Owner, target.Comp.GrabbedAlert, 1);
                break;
        }


        for (; handsReq > 0; handsReq--)
        {
            if (!_timing.IsFirstTimePredicted)
                break;

            if (!_virtual.TrySpawnVirtualItemInHand(target.Owner, ent))
            {
                _popup.PopupCursor(Loc.GetString("grab-hands"), ent, PopupType.SmallCaution);
                FreeFromGrab(target.AsNullable());
                return false;
            }
        }

        ent.Comp.GrabStage = stage;
        target.Comp.GrabbedStage = stage;

        if (ent.Comp.GrabMaxDistances.TryGetValue(stage, out var maxDistance) &&
                TryComp<PullableComponent>(target, out var pullable) &&
                TryComp<JointComponent>(target, out var jointComp) &&
                pullable.PullJointId is {} jointId &&
                jointComp.GetJoints.TryGetValue(jointId, out var joint) &&
                joint is DistanceJoint distanceJoint)
        {
            distanceJoint.MaxLength = Math.Min(distanceJoint.MaxLength, maxDistance);

            Dirty(target, jointComp);
        }

        if (ent.Comp.GrabRespiratonRatios.TryGetValue(stage, out var respRatio))
            target.Comp.RespiratorRatio = respRatio;
        else
            target.Comp.RespiratorRatio = 1f;

        foreach (var (key, effect) in ent.Comp.GrabStatusEffects)
        {
            if (key == stage)
                _statusEffects.TrySetStatusEffectDuration(target, effect);
            else
                _statusEffects.TryRemoveStatusEffect(target, effect);
        }

        _actionBlocker.UpdateCanMove(target);

        Dirty(ent, ent.Comp);
        Dirty(target, target.Comp);

        return true;
    }

    private void FreeFromGrab(Entity<GrabbableComponent?> grabbed, Entity<GrabberComponent?>? combatGrabber = null)
    {
        combatGrabber = _pull.GetPuller(grabbed) ?? combatGrabber;

        if (combatGrabber is {} grabber &&
                Resolve(grabber, ref grabber.Comp, false))
        {
            grabber.Comp.GrabStage = GrabStage.None;

            foreach (var held in _handsSystem.EnumerateHeld(grabber.Owner))
            {
                if (!TryComp<VirtualItemComponent>(held, out var virtualEnumed) || virtualEnumed.BlockingEntity != grabbed.Owner)
                    continue;

                _handsSystem.TryDrop(grabber.Owner, held);
            }

            foreach (var (_, effect) in grabber.Comp.GrabStatusEffects)
            {
                _statusEffects.TryRemoveStatusEffect(grabbed, effect);
            }

            _alerts.ClearAlert(grabber.Owner, grabber.Comp.GrabAlert);

            Dirty(grabber, grabber.Comp);
        }

        if (TryComp<PullableComponent>(grabbed, out var pullable))
            _pull.TryStopPull(grabbed, pullable);

        if (!Resolve(grabbed, ref grabbed.Comp, false))
            return;

        _alerts.ClearAlert(grabbed.Owner, grabbed.Comp.GrabbedAlert);

        _actionBlocker.UpdateCanMove(grabbed);

        grabbed.Comp.RespiratorRatio = 1f;
        grabbed.Comp.GrabbedStage = GrabStage.None;

        Dirty(grabbed, grabbed.Comp);
    }

    private void TryUngrab(Entity<GrabbableComponent?> ent, Entity<GrabberComponent?> grabber)
    {
        if (!Resolve(ent, ref ent.Comp) || !Resolve(grabber, ref grabber.Comp))
            return;

        if (!grabber.Comp.UngrabDurations.TryGetValue(grabber.Comp.GrabStage, out var duration))
            return;

        if (!_actionBlocker.CanInteract(ent, ent))
            return;

        if (duration <= TimeSpan.Zero)
        {
            _audio.PlayPredicted(ent.Comp.UngrabSuccessSound, ent, ent);
            FreeFromGrab(ent, grabber);
        }

        var doAfterEventArgs = new DoAfterArgs(EntityManager, ent, duration, new UngrabDoAfterEvent(), ent)
        {
            BreakOnMove = false,
            BreakOnWeightlessMove = false,
            BreakOnDamage = false,
            NeedHand = false,
            RequireCanInteract = true
        };

        if (!_doAfter.TryStartDoAfter(doAfterEventArgs))
            return;

        _adminLogger.Add(LogType.Action, LogImpact.High, $"{ToPrettyString(ent):player} is trying to ungrab himself");

        MakeSpecializedPopup(grabber, ent, "grab-stage-self-decreace-start", PopupType.MediumCaution);

        _audio.PlayPredicted(ent.Comp.UngrabStartSound, ent, ent);
    }

    private void DoMaxGrabAttack(Entity<GrabberComponent?> ent, Entity<GrabbableComponent?> target)
    {
        if (!Resolve(ent, ref ent.Comp) || !Resolve(target, ref target.Comp))
            return;

        _stamina.TakeStaminaDamage(target, ent.Comp.MaxGrabStaminaDamage, source: ent);
        _damageable.ChangeDamage(target.Owner, ent.Comp.MaxGrabDamage, origin: ent);

        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.GrabSuccessSound, target, AudioParams.Default.WithVariation(0.025f).WithVolume(5f));

        UpdateGrabTimer(ent);
    }

    private void DoLungeAnimation(EntityUid user, EntityUid weapon, Angle angle, MapCoordinates coordinates, float length, string? animation)
    {
        var userXform = Transform(user);

        var invMatrix = _transform.GetInvWorldMatrix(userXform);
        var localPos = Vector2.Transform(coordinates.Position, invMatrix);

        if (localPos.LengthSquared() <= 0f)
            return;

        localPos = userXform.LocalRotation.RotateVec(localPos);

        const float bufferLength = 0.2f;
        var visualLength = length - bufferLength;

        if (localPos.Length() > visualLength)
            localPos = localPos.Normalized() * visualLength;

        _melee.DoLunge(user, weapon, angle, localPos, animation);
    }

    private void MakeSpecializedPopup(
            EntityUid performer,
            EntityUid target,
            string locId,
            PopupType type)
    {
        if (!_net.IsServer)
            return;

        var filterOther = Filter.PvsExcept(performer, entityManager: EntityManager).RemoveWhereAttachedEntity(e => e == target);

        _popup.PopupEntity(Loc.GetString(locId, ("target", target)), target, performer, type);
        _popup.PopupEntity(Loc.GetString(locId + "-target", ("source", performer)), target, target, type);
        _popup.PopupEntity(Loc.GetString(locId + "-other", ("target", target), ("source", performer)), target, filterOther, true, type);
    }
}
