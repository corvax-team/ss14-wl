using System.Linq;
using Content.Shared.Emp;
using Content.Shared.Verbs;
using Content.Shared.UserInterface;
using Content.Shared._WL.UComputers.Prototypes;
using Content.Shared._WL.UComputers.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Shared._WL.UComputers.Systems;

public sealed partial class SharedUComputerSystem : EntitySystem
{
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<UniversalComputerComponent>(UCMenuUiKey.Key,
            subs =>
        {
            subs.Event<ProgramOpenMessage>(OnProgramOpenMessage);
            subs.Event<ThemeSelectedMessage>(OnThemeSelectMessage);
        });
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<UniversalComputerComponent> ent, ref MapInitEvent args)
    {
        foreach (var programId in ent.Comp.Programs)
        {
            InitProgram(ent, programId, ent.Comp);
        }

        UpdateComputerInterface(ent, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnBoundUIAttempt(Entity<UniversalComputerComponent> ent, ref BoundUserInterfaceMessageAttempt args)
    {
        if (HasComp<EmpDisabledComponent>(ent))
            args.Cancel();
    }

    private void InitProgram(EntityUid uid, ProtoId<ProgramPrototype> programId, UniversalComputerComponent? computer = null)
    {
        if (!Resolve(uid, ref computer))
            return;

        var program = ProtoMan.Index(programId);

        _ui.SetUi(uid, program.UIKey, program.UIData);

        EntityManager.AddComponents(uid, program.Components);
    }

    private void OnProgramOpenMessage(Entity<UniversalComputerComponent> ent, ref ProgramOpenMessage args)
    {
        if (!ProtoMan.TryIndex<ProgramPrototype>(args.Program, out var program))
            return;

        OpenProgram(ent, program, ent.Comp, args.Actor);
    }

    private void OnThemeSelectMessage(Entity<UniversalComputerComponent> ent, ref ThemeSelectedMessage args)
    {
        if (!ProtoMan.TryIndex<UThemePrototype>(args.Theme, out var theme))
            return;

        if (args.Theme == ent.Comp.CurrentTheme)
            return;

        if (GetAvalibleThemes(ent.Comp).Contains(args.Theme))
        {
            ent.Comp.CurrentTheme = args.Theme;
            Dirty(ent, ent.Comp);
        }

        UpdateComputerInterface(ent, ent.Comp);
    }

    private List<ProtoId<UThemePrototype>> GetAvalibleThemes(UniversalComputerComponent computer)
    {
        return computer.AvalibleThemes;
    }

    /*
    private void OnEmpPulse(Entity<BarSignComponent> ent, ref EmpPulseEvent args)
    {
        if (!ProtoMan.Resolve(ent.Comp.Emped, out var empedPrototype))
            return;

        SetBarSign(ent, empedPrototype);
        args.Affected = true;
        args.Disabled = true;
    }
    */

    public void OpenProgram(EntityUid uid, ProtoId<ProgramPrototype> programId, UniversalComputerComponent? computer = null, EntityUid? actor = null)
    {
        if (!Resolve(uid, ref computer) || HasComp<EmpDisabledComponent>(uid))
            return;

        var program = ProtoMan.Index(programId);

        if (TryComp<UniversalComputerVisualsComponent>(uid, out var _))
            _appearance.SetData(uid, UniversalComputerVisuals.ProgramPrototype, programId);

        computer.CurrentProgram = programId;

        UpdateComputerInterface(uid, computer);
        _ui.OpenUi(uid, program.UIKey, actor);

        Dirty(uid, computer);
    }

    private void UpdateComputerInterface(EntityUid uid, UniversalComputerComponent? computer = null)
    {
        if (!Resolve(uid, ref computer, false))
            return;

        var state = new UniversalComputerBoundInterfaceState(computer.Programs, computer.CurrentTheme, computer.AvalibleThemes);

        _ui.SetUiState(uid, UCMenuUiKey.Key, state);
    }
}
