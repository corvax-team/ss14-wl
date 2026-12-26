using System.Numerics;
using Content.Shared._WL.Body.Events;
using Content.Shared._WL.Combat.Components;
using Content.Shared._WL.Combat.Events;
using Content.Shared._WL.CombatIndicator;
using Content.Shared._WL.Resist;
using Content.Shared.Administration.Logs;
using Content.Shared.Alert;
using Content.Shared.CombatMode;
using Content.Shared.Database;
using Content.Shared.Damage.Systems;
using Content.Shared.Input;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Gravity;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Input.Binding;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics.Joints;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Network;

namespace Content.Shared._WL.Combat.Systems;

public abstract partial class SharedAdvancedCombatSystem : EntitySystem
{
    [Dependency] protected SharedInteractionSystem Interaction = default!;

    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedCombatModeSystem _combatMode = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedHandsSystem _handsSystem = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private SharedGravitySystem _gravity = default!;
    [Dependency] private SharedGrabSystem _grab = default!;

    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private PullingSystem _pull = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    [Dependency] private ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private INetManager _net = default!;

    [SubscribeLocalEvent]
    private void OnCombatIndicatorChanged(Entity<AdvancedCombatComponent> ent, ref CombatIndicatorChangedEvent args)
    {
        if (!ent.Comp.EnableByIndicator)
            return;

        ent.Comp.InCombat = args.Enabled;
        Dirty(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnCollideEvent(Entity<AdvancedCombatComponent> ent, ref AttemptMobCollideEvent args)
    {
        if (!ent.Comp.InCombat)
            return;

        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnModifierCollideEvent(Entity<AdvancedCombatComponent> ent, ref MobModifierCollideEvent args)
    {
        if (!ent.Comp.InCombat || _gravity.IsWeightless(ent.Owner))
            return;

        args.Modifier = ent.Comp.CombatCollideModifier;
    }

    [SubscribeLocalEvent]
    private void OnCombatAction(Entity<AdvancedCombatComponent> ent, ref CombatActionEvent args)
    {
        if (_mobState.IsIncapacitated(ent) ||
                Deleted(args.Target) ||
                !_combatMode.IsInCombatMode(ent))
            return;

        if (args.Target is not {} target)
            return;

        if (!TryComp<AdvancedCombatComponent>(target, out var advTarget))
            return;

        _player.TryGetSessionByEntity(ent, out var session);

        if (target != ent.Owner)
        {
            switch (args.Intent)
            {
                case CombatIntent.Disarm:
                    DoDisarmAttack(ent, (target, advTarget), session);
                    break;
                case CombatIntent.Grab:
                    _grab.DoGrabAttack(ent.Owner, target, session);
                    break;
            }

            var ev = new AfterCombatActionEvent(ent, args.Intent, ent.Comp.AgressiveIntents.Contains(args.Intent));
            RaiseLocalEvent(target, ref ev);
        }

        args.Handle();
    }

    private float GetActionChance(EntityUid uid, CombatAction action, AdvancedCombatComponent? comp = null)
    {
        if (!Resolve(uid, ref comp))
            return 0f;

        if (comp.ActionsChances.TryGetValue(action, out var value))
            return value;

        return 0f;
    }

    private float GetResistChance(EntityUid uid, CombatResist action, AdvancedCombatComponent? comp = null)
    {
        if (!Resolve(uid, ref comp))
            return 0f;

        if (comp.InCombat && comp.CombatResistChances.TryGetValue(action, out var combatValue))
            return combatValue;

        if (comp.BaseResistChances.TryGetValue(action, out var value))
            return value;

        return 0f;
    }

    private float GetSummarizeChance(EntityUid source, EntityUid target, CombatAction action, CombatResist resist)
    {
        return GetActionChance(source, action) * (1 - GetResistChance(target, resist));
    }

    private void DoDisarmAttack(Entity<AdvancedCombatComponent> ent, Entity<AdvancedCombatComponent> target, ICommonSession? session = null)
    {
        if (!_net.IsServer)
            return;

        if (!InRange(ent, target, ent.Comp.DisarmRange, session))
            return;

        var success = false;

        _adminLogger.Add(LogType.DisarmedAction, $"{ToPrettyString(ent):ent} used disarm on {ToPrettyString(target):ent}");

        var pushChance = GetSummarizeChance(ent, target, CombatAction.Push, CombatResist.Push);

        if (TryComp<PhysicsComponent>(target, out var physics) &&
                _random.Prob(GetSummarizeChance(ent, target, CombatAction.Push, CombatResist.Push)))
        {
            success = true;
            var userPos = _transform.GetWorldPosition(ent);
            var targetPos = _transform.GetMapCoordinates(target).Position;

            var direction = targetPos - userPos;

            var impulseVector = direction.Normalized() * ent.Comp.PushSpeed * physics.Mass;
            _physics.ApplyLinearImpulse(target, impulseVector, body: physics);

            if (TryComp<PhysicsComponent>(ent, out var userPhysics))
            {
                var ev = new ThrowerImpulseEvent();
                RaiseLocalEvent(ent, ref ev);

                if (ev.Push)
                    _physics.ApplyLinearImpulse(ent, -impulseVector, body: userPhysics);
            }

            _adminLogger.Add(LogType.DisarmedAction, LogImpact.Medium, $"{ToPrettyString(ent):ent} pushed {ToPrettyString(target):ent}");
        }

        if (TryComp<HandsComponent>(target, out var hands) &&
                _random.Prob(GetSummarizeChance(ent, target, CombatAction.Push, CombatResist.Push)) &&
                !_grab.IsHoldHardGrab(target.Owner))
        {
            var offsetRandomCoordinates = _transform.GetMoverCoordinates(target).Offset(_random.NextVector2(1f, 1.5f));

            if (ThrowHeldItem(target, offsetRandomCoordinates))
            {
                success = true;
                _adminLogger.Add(LogType.DisarmedAction, LogImpact.Medium, $"{ToPrettyString(ent):ent} disarmed {ToPrettyString(target):ent}");
            }
        }

        if (_random.Prob(GetSummarizeChance(ent, target, CombatAction.Knockdown, CombatResist.Knockdown)))
        {
            if (_stun.TryKnockdown(target.Owner, ent.Comp.KnockdownTime, true, true, false, false))
            {
                _adminLogger.Add(LogType.DisarmedKnockdown, LogImpact.Medium, $"{ToPrettyString(ent):ent} knocked down {ToPrettyString(target):ent}");
                success = true;
            }
        }

        if (!success)
            return;

        Interaction.DoContactInteraction(ent, target);

        _stamina.TakeStaminaDamage(target, ent.Comp.DisarmStaminaDamage, source: ent);
        _audio.PlayPvs(ent.Comp.DisarmSuccessSound, target, AudioParams.Default.WithVariation(0.025f).WithVolume(5f));
    }

    public void DoLungeAnimation(EntityUid user, EntityUid weapon, Angle angle, MapCoordinates coordinates, float length, string? animation)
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

    public void MakeSpecializedPopup(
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

    protected abstract bool ThrowHeldItem(EntityUid uid, EntityCoordinates coordinates);

    public abstract bool InRange(EntityUid user, EntityUid target, float range, ICommonSession? session);
}
