using Content.Shared._WL.Weapons.Melee.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Damage.Components;
using Content.Shared.Database;
using Content.Shared.Examine;
using Content.Shared.Interaction.Events;
using Content.Shared.Item;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Components;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Shared._WL.Weapons.Melee.Systems;

public sealed partial class MeleeWeaponModesSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _accessReaderSystem = default!;
    [Dependency] private ClothingSystem _clothing = default!;
    [Dependency] private MeleeBatteryHitsLeftSystem _meleeBattery = default!;
    [Dependency] private ItemToggleSystem _itemToggle = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedAppearanceSystem _appearanceSystem = default!;
    [Dependency] private SharedPopupSystem _popupSystem = default!;
    [Dependency] private SharedBatterySystem _battery = default!;
    [Dependency] private SharedItemSystem _item = default!;

    [SubscribeLocalEvent]
    private void OnInit(Entity<MeleeWeaponModesComponent> ent, ref ComponentInit args) =>
        TrySetMode(ent, -1);

    [SubscribeLocalEvent]
    private void OnExamined(Entity<MeleeWeaponModesComponent> ent, ref ExaminedEvent args)
    {
        if (!_itemToggle.IsActivated(ent.Owner))
            return;

        var mode = GetCurrentMode(ent);
        var name = Loc.GetString(mode.Name);

        if (string.IsNullOrEmpty(name))
            return;

        args.PushMarkup(Loc.GetString("melee-mode-examine", ("mode", name)));
    }

    [SubscribeLocalEvent]
    private void OnGetVerb(Entity<MeleeWeaponModesComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract)
            return;

        if (ent.Comp.Modes.Count < 2)
            return;

        if (!_accessReaderSystem.IsAllowed(args.User, ent))
            return;

        var user = args.User;

        for (var i = 0; i < ent.Comp.Modes.Count; i++)
        {
            var mode = ent.Comp.Modes[i];
            var index = i;

            var v = new Verb
            {
                Priority = 1,
                Category = VerbCategory.SelectType,
                Text = Loc.GetString(mode.Name),
                Disabled = i == ent.Comp.CurrentMode,
                Impact = LogImpact.Medium,
                DoContactInteraction = true,
                Act = () =>
                {
                    TrySetMode(ent, index, user);
                }
            };

            args.Verbs.Add(v);
        }
    }

    [SubscribeLocalEvent]
    private void OnGetPowerCost(Entity<MeleeWeaponModesComponent> ent, ref ModifyHitPowerCostEvent args)
    {
        args.Cost = GetCurrentMode(ent).HitCost;
    }

    [SubscribeLocalEvent]
    private void OnMeleeHit(Entity<MeleeWeaponModesComponent> ent, ref MeleeHitEvent args)
    {
        if (args.IsHit)
            _battery.TryUseCharge(ent.Owner, GetCurrentMode(ent).HitCost);
    }

    [SubscribeLocalEvent]
    private void OnGetMeleeDamage(Entity<MeleeWeaponModesComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (GetCurrentMode(ent).Damage is {} damage)
            args.Damage = damage;
    }

    [SubscribeLocalEvent]
    private void OnToggle(Entity<MeleeWeaponModesComponent> ent, ref ItemToggledEvent args)
    {
        var index = args.Activated ? ent.Comp.CurrentMode : -1;

        TrySetMode(ent, index, args.User, args.Activated);
    }

    [SubscribeLocalEvent]
    private void OnRefreshChargeRate(Entity<MeleeWeaponModesComponent> ent, ref RefreshChargeRateEvent args)
    {
        if (_itemToggle.IsActivated(ent.Owner))
            args.NewChargeRate -= GetCurrentMode(ent).Wattage;
    }

    [SubscribeLocalEvent]
    private void OnGetAltVerbs(Entity<MeleeWeaponModesComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess ||
            !args.CanInteract)
            return;

        if (ent.Comp.Modes.Count < 2)
            return;

        if (!_itemToggle.IsActivated(ent.Owner))
            return;

        var user = args.User;
        var verb = new AlternativeVerb
        {
            Text = Loc.GetString("melee-mode-cycle"),
            Act = () => TryCycleMode(ent, user)
        };

        args.Verbs.Add(verb);
    }

    public void TryCycleMode(Entity<MeleeWeaponModesComponent> ent, EntityUid? user = null)
    {
        if (ent.Comp.Modes.Count < 2)
            return;

        if (!_itemToggle.IsActivated(ent.Owner))
            return;

        var index = (ent.Comp.CurrentMode + 1) % ent.Comp.Modes.Count;
        TrySetMode(ent, index, user);
    }

    public bool TrySetMode(Entity<MeleeWeaponModesComponent> ent, int index, EntityUid? user = null, bool fromDisabled = false)
    {
        if (index < -1 || index >= ent.Comp.Modes.Count)
            return false;

        if (user is {} changer && !_accessReaderSystem.IsAllowed(changer, ent))
            return false;

        SetMode(ent, index, user, fromDisabled);

        return true;
    }

    private void SetMode(Entity<MeleeWeaponModesComponent> ent, int index, EntityUid? user = null, bool fromDisabled = false)
    {
        var previosMode = fromDisabled ? ent.Comp.DisabledMode : GetCurrentMode(ent, true);
        var mode = index == -1 ? ent.Comp.DisabledMode : ent.Comp.Modes[index];

        if (index > -1)
            ent.Comp.CurrentMode = index;

        if (TryComp<AppearanceComponent>(ent, out var appearance))
            _appearanceSystem.SetData(ent, MeleeWeaponModeVisuals.State, mode.ID, appearance);

        _item.SetHeldPrefix(ent, mode.ID);
        _clothing.SetEquippedPrefix(ent, mode.ID);

        if (user is {} popupUser)
            _popupSystem.PopupEntity(Loc.GetString("melee-mode-popup", ("mode", Loc.GetString(mode.Name))), ent, popupUser);

        if (TryComp<StaminaDamageOnHitComponent>(ent, out var stamina))
            stamina.Damage = mode.StaminaDamage;

        if (TryComp<MeleeWeaponComponent>(ent, out var meleeWeapon))
        {

            if (mode.SoundOnHit is {} hitSound)
            {
                meleeWeapon.HitSound = hitSound;
                DirtyField(ent, meleeWeapon, nameof(MeleeWeaponComponent.HitSound));
            }

            if (mode.SoundOnHitNoDamage is {} soundNoDamage)
            {
                meleeWeapon.NoDamageSound = soundNoDamage;
                DirtyField(ent, meleeWeapon, nameof(MeleeWeaponComponent.NoDamageSound));
            }

            if (mode.SoundOnSwing is {} soundOnSwing)
            {
                meleeWeapon.SwingSound = soundOnSwing;
                DirtyField(ent, meleeWeapon, nameof(MeleeWeaponComponent.SwingSound));
            }
        }

        EntityManager.RemoveComponents(ent, previosMode.Components);
        EntityManager.AddComponents(ent, mode.Components);

        _meleeBattery.UpdateHitPowerCost(ent.Owner);
        _battery.RefreshChargeRate(ent.Owner);

        if (ent.Comp.ModeChangeSound is {} changeSound &&
                index != -1 &&
                !fromDisabled)
            _audio.PlayPredicted(changeSound, ent.Owner, null);

        Dirty(ent, ent.Comp);
    }

    private MeleeWeaponMode GetCurrentMode(Entity<MeleeWeaponModesComponent> ent, bool ignoreDisabled = false)
    {
        if (!ignoreDisabled && !_itemToggle.IsActivated(ent.Owner))
            return ent.Comp.DisabledMode;

        return ent.Comp.Modes[ent.Comp.CurrentMode];
    }
}
