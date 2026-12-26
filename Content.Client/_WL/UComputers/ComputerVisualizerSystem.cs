using Content.Shared._WL.UComputers.Components;
using Content.Shared._WL.UComputers.Prototypes;
using Content.Shared.Power;
using Robust.Client.GameObjects;

namespace Content.Client._WL.UComputers;

public sealed partial class ComputerVisualizerSystem : VisualizerSystem<UniversalComputerVisualsComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, UniversalComputerVisualsComponent component, ref AppearanceChangeEvent args)
    {
        // AppearanceSystem.TryGetData<bool>(uid, PowerDeviceVisuals.Powered, out var powered, args.Component);
        AppearanceSystem.TryGetData<string>(uid, UniversalComputerVisuals.ProgramPrototype, out var currentProgram, args.Component);
        if (!SpriteSystem.LayerMapTryGet((uid, args.Sprite), UniversalComputerVisuals.ProgramPrototype, out var programLayer, false))
            return;

        if (true && // powered
            currentProgram is {} program &&
            ProtoMan.Resolve<ProgramPrototype>(program, out var proto))
        {
            SpriteSystem.LayerSetSprite((uid, args.Sprite), programLayer, proto.Icon);
            args.Sprite?.LayerSetShader(programLayer, "unshaded");
        }
        else
        {
            SpriteSystem.LayerSetRsiState((uid, args.Sprite), programLayer, "error");
            args.Sprite?.LayerSetShader(programLayer, null, null);
        }
    }
}
