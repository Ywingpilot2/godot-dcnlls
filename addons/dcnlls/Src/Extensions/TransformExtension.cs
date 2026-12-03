using Godot;

namespace DCNLLS.Extensions;

public static class TransformExtension
{
    public static Basis RotateToAlign(this Basis basis, Vector3 startDirection, Vector3 endDirection)
    {
        Vector3 axis = startDirection.Cross(endDirection).Normalized();
        if (axis.LengthSquared() != 0)
        {
            float dot = startDirection.Dot(axis);
            dot = Mathf.Clamp(dot, -1, 1);
            float angle = Mathf.Acos(dot);
            basis = new Basis(axis, angle) * basis;
        }

        return basis;
    }
}