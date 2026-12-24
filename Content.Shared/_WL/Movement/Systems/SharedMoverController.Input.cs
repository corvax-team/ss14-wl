using Robust.Shared.Serialization;

namespace Content.Shared.Movement.Systems;

public abstract partial class SharedMoverController
{
    [Serializable, NetSerializable]
    public sealed class SetInvertWalkEvent(bool enabled) : EntityEventArgs
    {
        public readonly bool Enabled = enabled;
    }
}
