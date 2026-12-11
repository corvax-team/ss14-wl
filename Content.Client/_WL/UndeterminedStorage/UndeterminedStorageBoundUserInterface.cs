using Content.Shared._WL.UndeterminedStorage;
using JetBrains.Annotations;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._WL.UndeterminedStorage;

[UsedImplicitly]
public sealed class UndeterminedBoundUserInterface : BoundUserInterface
{
    private UndeterminedStorageMenu? _window;

    public UndeterminedBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey) { }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<UndeterminedStorageMenu>();
        _window.OnApprove += SendApprove;
        _window.OnSetChange += SendChangeSelected;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not UndeterminedStorageBoundUserInterfaceState current)
            return;

        _window?.UpdateState(current);
    }

    public void SendChangeSelected(ProtoId<UndeterminedSetPrototype> setNumber)
    {
        SendMessage(new UndeterminedStorageChangeSetMessage(setNumber));
    }

    public void SendApprove()
    {
        SendMessage(new UndeterminedStorageApproveMessage());
    }
}
