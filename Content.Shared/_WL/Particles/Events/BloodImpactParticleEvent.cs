using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared._WL.Particles;

[Serializable, NetSerializable]
public sealed class BloodImpactParticleEvent : EntityEventArgs
{
    public MapCoordinates Coords;
    public Color BloodColor;
    public Vector2 Direction;

    public BloodImpactParticleEvent(MapCoordinates coords, Color bloodColor, Vector2 direction)
    {
        Coords = coords;
        BloodColor = bloodColor;
        Direction = direction;
    }
}
