using Content.Shared._WL.Research.Prototypes;
using Content.Shared._WL.Research.Components;
using Content.Shared.Examine;
using Content.Shared.Emp;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Tools;
using Content.Shared.Tools.Components;
using Content.Shared.Tools.Systems;
using Content.Shared.Verbs;
using Content.Shared.Wires;
using Content.Shared.UserInterface;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Timing;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Content.Shared._WL.Research.Systems;

public sealed partial class ResearchModulesSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private IGameTiming _timing = default!;

    [SubscribeLocalEvent]
    private void OnStartup(Entity<ModulesContainerComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.ModulesContainer = _container.EnsureContainer<Container>(ent, ModulesContainerComponent.ContainerName);
    }

    [SubscribeLocalEvent]
    private void OnInserted(Entity<ModulesContainerComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != ModulesContainerComponent.ContainerName ||
                !TryComp<ResearchModuleComponent>(args.Entity, out var moduleComp))
            return;

        EntityManager.AddComponents(ent, moduleComp.Components);

        var ev = new ModuleInsertedEvent(args.Entity);
        RaiseLocalEvent(ent, ref ev);

        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnRemoved(Entity<ModulesContainerComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != ModulesContainerComponent.ContainerName ||
                !TryComp<ResearchModuleComponent>(args.Entity, out var moduleComp))
            return;

        if (args.Entity == ent.Comp.CurrentModule)
            DisableModule(ent, ent.Comp);

        EntityManager.RemoveComponents(ent, moduleComp.Components);

        var ev = new ModuleRemovedEvent(args.Entity);
        RaiseLocalEvent(ent, ref ev);

        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void GetVerb(Entity<ModulesContainerComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !ent.Comp.CanActivateModules)
            return;

        var user = args.User;

        var index = 0;

        foreach (var module in ent.Comp.ModulesContainer.ContainedEntities)
        {
        if (!TryComp<ResearchModuleComponent>(module, out var moduleComp) ||
                moduleComp.Status == ModuleStatus.Passive)
            continue;

            var moduleName = Loc.GetString(moduleComp.Name);

            var verb = new Verb
            {
                Priority = index,
                Category = VerbCategory.Programs,
                Disabled = ent.Comp.CurrentModule == module || moduleComp.Status != ModuleStatus.Disabled,
                Act = () =>
                {
                    EnableModule(ent, module, ent.Comp, moduleComp);

                    _popup.PopupEntity(Loc.GetString("module-container-timer-popup", ("module", moduleName)), ent);
                },
                Text = moduleName,
            };

            args.Verbs.Add(verb);

            index++;
        }

        var idleVerb = new Verb
        {
            Priority = -1,
            Category = VerbCategory.Programs,
            Disabled = ent.Comp.StartState == ColdStartState.Idle,
            Act = () =>
            {
                DisableModule(ent, ent.Comp);

                _popup.PopupEntity(Loc.GetString("module-container-disabled-popup"), ent);
            },
            Text = Loc.GetString("module-container-verb-idle"),
        };

        args.Verbs.Add(idleVerb);

        index = 0;

        if (TryGetHeldTool(user, ent.Comp.ExtractTool, out var tool))
        {
            foreach (var module in ent.Comp.ModulesContainer.ContainedEntities)
            {
            if (!TryComp<ResearchModuleComponent>(module, out var moduleComp) ||
                    !moduleComp.Extractable)
                continue;

                var moduleName = Loc.GetString(moduleComp.Name);

                var verb = new Verb
                {
                    Priority = index,
                    Category = VerbCategory.Extract,
                    Disabled = false,
                    Act = () =>
                    {
                        if (!TryAccessModules(ent, user, ent.Comp))
                            return;

                        _tool.UseTool(
                                tool.Value,
                                user,
                                ent,
                                ent.Comp.ExtractDelay,
                                tool.Value.Comp.Qualities,
                                new TryExtractModuleEvent(GetNetEntity(module))
                            );
                    },
                    Text = moduleName,
                };

                args.Verbs.Add(verb);

                index++;
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnUtilityVerb(Entity<ResearchModuleComponent> ent, ref GetVerbsEvent<UtilityVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess || args.Target is not { Valid: true } target)
            return;

        if (!HasComp<ModulesContainerComponent>(target))
            return;

        var user = args.User;

        var verb = new UtilityVerb()
        {
            Act = () => InsertModuleContainer(ent, target, user),
            IconEntity = GetNetEntity(ent),
            Text = Loc.GetString("glue-verb-text"),
            Message = Loc.GetString("glue-verb-message"),
        };

        args.Verbs.Add(verb);
    }

    private bool InsertModuleContainer(
            EntityUid uid,
            EntityUid container,
            EntityUid user,
            ModulesContainerComponent? containerComp = null,
            ResearchModuleComponent? moduleComp = null)
    {
        if (!Resolve(container, ref containerComp) || !Resolve(uid, ref moduleComp))
            return false;

        if (!TryAccessModules(container, user, containerComp) ||
                !TryInsertModule(container, uid, containerComp, moduleComp))
            return false;

        _popup.PopupEntity(Loc.GetString("module-container-successfully-installed"), container, user);
        _audio.PlayPredicted(containerComp.InsertionSound, container, user);

        return true;
    }

    [SubscribeLocalEvent]
    private void OnInteractUsing(Entity<ModulesContainerComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (!TryComp<ResearchModuleComponent>(args.Used, out var module))
            return;

        if (!InsertModuleContainer(args.Used, ent, args.User, ent.Comp, module))
            return;

        args.Handled = true;
    }

    private bool TryAccessModules(
            EntityUid uid,
            EntityUid user,
            ModulesContainerComponent? container = null)
    {
        if (!Resolve(uid, ref container))
            return false;

        if (!container.ModulesUnlocked)
        {
            _popup.PopupEntity(Loc.GetString("encryption-keys-are-locked"), uid, user);
            return false;
        }

        if (TryComp<WiresPanelComponent>(uid, out var panel) && !panel.Open)
        {
            _popup.PopupEntity(Loc.GetString("encryption-keys-panel-locked"), uid, user);
            return false;
        }

        return true;
    }

    private void TryExtractModule(
            EntityUid uid,
            EntityUid module,
            EntityUid user,
            ModulesContainerComponent? container = null,
            ResearchModuleComponent? moduleComp = null)
    {
        if (!Resolve(uid, ref container) || !Resolve(module, ref moduleComp))
            return;

        if (!_container.TryRemoveFromContainer(module, false, out var inContainer) ||
                !inContainer)
            _audio.PlayPredicted(container.ExtractionSound, uid, user);
    }

    private bool TryInsertModule(
            EntityUid uid,
            EntityUid module,
            ModulesContainerComponent? container = null,
            ResearchModuleComponent? moduleComp = null)
    {
        if (!Resolve(uid, ref container) || !Resolve(module, ref moduleComp))
            return false;

        if (container.ModuleSlots <= container.ModulesContainer.ContainedEntities.Count)
            return false;

        if (!_container.Insert(module, container.ModulesContainer))
            return false;

        return true;
    }

    [SubscribeLocalEvent]
    private void OnExtractingComplete(Entity<ModulesContainerComponent> ent, ref TryExtractModuleEvent args)
    {
        if (args.Cancelled)
            return;

        var module = GetEntity(args.Module);

        if (!TryAccessModules(ent, args.User, ent.Comp))
            return;

        TryExtractModule(ent, module, args.User, ent.Comp);

        _hands.PickupOrDrop(args.User, module, dropNear: true);

        _popup.PopupEntity(Loc.GetString("module-container-extracted"), ent, args.User);
    }

    private void StartColdStart(EntityUid uid, ModulesContainerComponent? component = null, TimeSpan? timerOverride = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.StartState = ColdStartState.Starting;
        component.ColdStartTime = _timing.CurTime;
        component.CurrentColdStartCooldown = timerOverride ?? component.BaseColdStartCooldown;

        Dirty(uid, component);
    }

    private void EnableModule(
            EntityUid ent,
            EntityUid module,
            ModulesContainerComponent? containerComp = null,
            ResearchModuleComponent? moduleComp = null)
    {
        if (!Resolve(ent, ref containerComp) || !Resolve(module, ref moduleComp))
            return;

        if (moduleComp.Status != ModuleStatus.Disabled || !containerComp.CanActivateModules)
            return;

        moduleComp.Status = ModuleStatus.Active;
        containerComp.CurrentModule = module;
        StartColdStart(ent, containerComp, moduleComp.ColdStartTimeOverride);

        Dirty(ent, containerComp);
        Dirty(module, moduleComp);
    }

    private void DisableModule(EntityUid uid, ModulesContainerComponent? modules = null)
    {
        if (!Resolve(uid, ref modules))
            return;

        modules.CurrentModule = null;
        modules.StartState = ColdStartState.Idle;

        Dirty(uid, modules);
    }

    [SubscribeLocalEvent]
    private void OnExamine(Entity<ModulesContainerComponent> ent, ref ExaminedEvent args)
    {
        var moduleName = Loc.GetString("module-container-unknown-module");

        if (ent.Comp.CurrentModule is {} module &&
                TryComp<ResearchModuleComponent>(module, out var moduleComp))
            moduleName = Loc.GetString(moduleComp.Name);

        switch (ent.Comp.StartState)
        {
            case ColdStartState.Starting:
                args.PushText(
                    Loc.GetString(
                        "module-container-starting-module-message",
                        ("module", moduleName)
                    )
                );
                break;

            case ColdStartState.Ready:
                args.PushText(
                    Loc.GetString(
                        "module-container-active-module-message",
                        ("module", moduleName)
                    )
                );
                break;

            case ColdStartState.Invalid:
                args.PushText(Loc.GetString("module-container-invalid-examine-message"));
                break;
        }
    }

    private bool TryGetHeldTool(
            EntityUid user,
            ProtoId<ToolQualityPrototype> toolQuality,
            [NotNullWhen(true)] out Entity<ToolComponent>? heldTool)
    {
        heldTool = null;

        foreach (var heldItem in _hands.EnumerateHeld(user))
        {
            if (TryComp<ToolComponent>(heldItem, out var tool) &&
                _tool.HasQuality(heldItem, toolQuality, tool))
            {
                heldTool = new Entity<ToolComponent>(heldItem, tool);
                return true;
            }
        }

        return false;
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<ModulesContainerComponent>();

        while (query.MoveNext(out var uid, out var container))
        {
            if (container.StartState != ColdStartState.Starting ||
                    _timing.CurTime - container.ColdStartTime < container.CurrentColdStartCooldown)
                continue;

            container.StartState = ColdStartState.Ready;
            _popup.PopupEntity(Loc.GetString("module-container-program-start-popup"), uid);
        }
    }
}
