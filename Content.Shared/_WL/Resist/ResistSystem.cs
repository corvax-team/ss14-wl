using Content.Shared.Input;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Player;

namespace Content.Shared._WL.Resist;

public sealed partial class ResistSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        CommandBinds.Builder
            .Bind(ContentKeyFunctions.ResistFunction, InputCmdHandler.FromDelegate(OnResist, handle: false))
            .Register<ResistSystem>();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        CommandBinds.Unregister<ResistSystem>();
    }

    private void OnResist(ICommonSession? session)
    {
        if (session?.AttachedEntity is not { Valid: true } player)
            return;

        var ev = new ResistMessage();
        RaiseLocalEvent(player, ev);
    }
}

public sealed class ResistMessage : EntityEventArgs;
