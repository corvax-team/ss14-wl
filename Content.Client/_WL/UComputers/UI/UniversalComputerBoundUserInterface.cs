using System.Linq;
using Content.Shared._WL.UComputers.Components;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._WL.UComputers.UI;

public sealed partial class UniversalComputerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private IPrototypeManager _prototype = default!;

    private UniversalComputerMenu? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<UniversalComputerMenu>();

        if (EntMan.TryGetComponent<UniversalComputerComponent>(Owner, out var uComputer))
            _menu.UpdateTheme(uComputer.CurrentTheme);

        _menu.OnProgramOpenPressed += id => SendMessage(new ProgramOpenMessage(id));
        _menu.OnThemeSelected += id => SendMessage(new ThemeSelectedMessage(id));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not UniversalComputerBoundInterfaceState castState)
            return;

        _menu?.UpdatePrograms(castState);
    }
}
