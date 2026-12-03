using Godot;

namespace DCNLLS.Physics;

public record struct RaycastResult
{
    public bool Hit;
    public GodotObject Collider;
    public Vector3 Position;
    public Vector3 HitPosition;
    public Vector3 Normal;

    public static RaycastResult From(RayCast3D rayCast3D)
    {
        if (rayCast3D.IsColliding())
        {
            return new RaycastResult
            {
                Hit = true,
                Collider = rayCast3D.GetCollider(),
                Position = rayCast3D.GlobalPosition,
                HitPosition = rayCast3D.GetCollisionPoint(),
                Normal = rayCast3D.GetCollisionNormal(),
            };
        }
        else
        {
            return new RaycastResult
            {
                Position = rayCast3D.GlobalPosition,
                HitPosition = rayCast3D.ToGlobal(rayCast3D.TargetPosition),
            };
        }
    }
}