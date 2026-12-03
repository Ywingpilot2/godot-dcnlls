using Godot;

namespace DCNLLS.Physics;

public record struct ShapecastResult
{
    public bool Hit;
    public GodotObject[] Colliders;
    public Vector3 Position;
    public Vector3 InitialHitPosition;
    public Vector3[] HitPositions;
    public Vector3[] Normals;

    public static ShapecastResult From(ShapeCast3D rayCast3D)
    {
        if (rayCast3D.IsColliding())
        {
            ShapecastResult result = new ShapecastResult();
            result.Hit = true;
            result.Colliders = new GodotObject[rayCast3D.GetCollisionCount()];
            result.HitPositions = new Vector3[rayCast3D.GetCollisionCount()];
            result.Normals = new Vector3[rayCast3D.GetCollisionCount()];
            
            for (int i = 0; i < rayCast3D.GetCollisionCount(); i++)
            {
                result.Colliders[i] = rayCast3D.GetCollider(i);
                result.HitPositions[i] = rayCast3D.GetCollisionPoint(i);
                result.Normals[i] = rayCast3D.GetCollisionNormal(i);
            }

            result.InitialHitPosition = rayCast3D.ToGlobal(rayCast3D.TargetPosition);
            result.Position = rayCast3D.GlobalPosition;
            return result;
        }
        else
        {
            return new ShapecastResult
            {
                Position = rayCast3D.GlobalPosition,
                HitPositions = [],
                Colliders = [],
                Normals = [],
                InitialHitPosition = rayCast3D.ToGlobal(rayCast3D.TargetPosition)
            };
        }
    }
}