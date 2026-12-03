using System;
using System.Diagnostics;
using DCNLLS.Collections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Physics;

[Tool]
public partial class RayCaster : Node
{
    public static RayCaster Instance { get; private set; }

#if TOOLS
    public RayCast3D RayCast3D
    {
        get
        {
            if (field == null && Engine.IsEditorHint())
            {
                field = GetNodeOrNull<RayCast3D>("RayCast3D");
                if (field == null)
                {
                    field = new RayCast3D();
                    field.Name = "RayCast3D";
                    field.Enabled = false;
                    field.DebugShapeCustomColor = Colors.Red;
                    AddChild(field);
                }
            }
            
            Debug.Assert(field != null);
            return field;
        }
        private set;
    }

    public ShapeCast3D ShapeCast3D
    {
        get
        {
            if (field == null && Engine.IsEditorHint())
            {
                field = GetNodeOrNull<ShapeCast3D>("ShapeCast3D");
                if (field == null)
                {
                    field = new ShapeCast3D();
                    field.Name = "ShapeCast3D";
                    field.Enabled = false;
                    field.DebugShapeCustomColor = Colors.Red;
                    AddChild(field);
                }
            }
            
            Debug.Assert(field != null);
            return field;
        }
        private set;
    }
#else
    public RayCast3D RayCast3D { get; private set; }
    public ShapeCast3D ShapeCast3D { get; private set; }
#endif

    public PhysicsDirectSpaceState3D DirectSpaceState3D
    {
        get
        {
            if (field == null)
                field = Instance.GetViewport().GetWorld3D().DirectSpaceState;

            return field;
        }
    }

    public override void _EnterTree()
    {
        RayCast3D = new RayCast3D();
        RayCast3D.Name = "RayCast3D";
        RayCast3D.Enabled = false;
        RayCast3D.DebugShapeCustomColor = Colors.Red;
        AddChild(RayCast3D);
        
        ShapeCast3D = new ShapeCast3D();
        ShapeCast3D.Name = "ShapeCast3D";
        ShapeCast3D.Enabled = false;
        AddChild(ShapeCast3D);
        
        Instance = this;
    }

    public static RaycastResult Raycast(Vector3 source, Vector3 target, uint layers, bool collideWithAreas = false, bool collideWithBodies = true, bool hitFromInside = false, CollisionObject3D[]? ignoreBodies = null)
    {
        Instance.RayCast3D.HitFromInside = hitFromInside;
        Instance.RayCast3D.HitBackFaces = false;
        Instance.RayCast3D.Position = source;
        Instance.RayCast3D.TargetPosition = Instance.RayCast3D.ToLocal(target);
        Instance.RayCast3D.CollisionMask = layers;
        Instance.RayCast3D.CollideWithAreas = collideWithAreas;
        Instance.RayCast3D.CollideWithBodies = collideWithBodies;
        Instance.RayCast3D.ClearExceptions();
        if (ignoreBodies != null)
        {
            foreach (CollisionObject3D body in ignoreBodies)
            {
                Instance.RayCast3D.AddException(body);
            }
        }

        Instance.RayCast3D.ForceRaycastUpdate();
        return RaycastResult.From(Instance.RayCast3D);
    }

    public static RaycastResult Raycast(Vector3 source, Vector3 target, uint layers, bool collideWithAreas = false, bool collideWithBodies = true, bool hitFromInside = false, CollisionObject3D? ignoreBody = null)
    {
        Instance.RayCast3D.HitFromInside = hitFromInside;
        Instance.RayCast3D.HitBackFaces = false;
        Instance.RayCast3D.Position = source;
        Instance.RayCast3D.TargetPosition = Instance.RayCast3D.ToLocal(target);
        Instance.RayCast3D.CollisionMask = layers;
        Instance.RayCast3D.CollideWithAreas = collideWithAreas;
        Instance.RayCast3D.CollideWithBodies = collideWithBodies;
        Instance.RayCast3D.ClearExceptions();
        if (ignoreBody != null)
        {
            Instance.RayCast3D.AddException(ignoreBody);
        }

        Instance.RayCast3D.ForceRaycastUpdate();
        return RaycastResult.From(Instance.RayCast3D);
    }
    
    public static RaycastResult Raycast(Vector3 queryPosition, Vector3 target, uint collisionMask)
    {
        return Raycast(queryPosition, target, collisionMask, ignoreBody:null);
    }

    public static RaycastResult PierceCast(Vector3 queryPosition, Vector3 target, uint collisionMask,
        Predicate<GodotObject> predicate, bool collideWithAreas = false, CollisionObject3D[]? ignoreBodies = null, int maxPierces = 8)
    {
        RaycastResult result = Raycast(queryPosition, target, collisionMask, ignoreBodies: ignoreBodies,
            collideWithAreas: collideWithAreas);

        int pierces = 0;
        while (pierces <= maxPierces && result.Hit && predicate.Invoke(result.Collider))
        {
            result = Raycast(queryPosition, target, collisionMask, ignoreBodies: ignoreBodies,
                collideWithAreas: collideWithAreas);
            pierces++;
        }

        return result;
    }
    
    public static ShapecastResult ShapeCast(Vector3 source, Shape3D shape, uint layers, Vector3 target = default, bool collideWithAreas = false, bool collideWithBodies = true, CollisionObject3D[] ignoreBodies = null, int maxResults = 12)
    {
        if (shape == null)
            throw new ArgumentNullException(nameof(shape));

        Instance.ShapeCast3D.Shape = shape;
        Instance.ShapeCast3D.Position = source;
        if (target != Vector3.Zero)
        {
            if (!target.IsEqualApprox(source))
                Instance.ShapeCast3D.LookAt(target);
            else
                Instance.ShapeCast3D.Quaternion = Quaternion.Identity;
        }
        else
        {
            target = source;
            Instance.ShapeCast3D.Quaternion = Quaternion.Identity;
        }

        Instance.ShapeCast3D.TargetPosition = Instance.ShapeCast3D.ToLocal(target);
        Instance.ShapeCast3D.CollisionMask = layers;
        Instance.ShapeCast3D.CollideWithAreas = collideWithAreas;
        Instance.ShapeCast3D.CollideWithBodies = collideWithBodies;
        Instance.ShapeCast3D.MaxResults = maxResults;
        Instance.ShapeCast3D.ClearExceptions();
        if (ignoreBodies != null)
        {
            foreach (CollisionObject3D body in ignoreBodies)
            {
                Instance.ShapeCast3D.AddException(body);
            }
        }

        Instance.ShapeCast3D.ForceShapecastUpdate();
        return ShapecastResult.From(Instance.ShapeCast3D);
    }

    public static ShapecastResult ShapeCast(Vector3 source, Shape3D shape, uint layers, Vector3 target = default, bool collideWithAreas = false, bool collideWithBodies = true, CollisionObject3D? ignoreBody = null, int maxResults = 12)
    {
        if (shape == null)
            throw new ArgumentNullException(nameof(shape));

        Instance.ShapeCast3D.Shape = shape;
        Instance.ShapeCast3D.Position = source;
        if (target != Vector3.Zero)
        {
            if (!target.IsEqualApprox(source))
                Instance.ShapeCast3D.LookAt(target);
            else
                Instance.ShapeCast3D.Quaternion = Quaternion.Identity;
        }
        else
        {
            target = source;
            Instance.ShapeCast3D.Quaternion = Quaternion.Identity;
        }

        Instance.ShapeCast3D.TargetPosition = Instance.ShapeCast3D.ToLocal(target);
        Instance.ShapeCast3D.CollisionMask = layers;
        Instance.ShapeCast3D.CollideWithAreas = collideWithAreas;
        Instance.ShapeCast3D.CollideWithBodies = collideWithBodies;
        Instance.ShapeCast3D.MaxResults = maxResults;
        Instance.ShapeCast3D.ClearExceptions();
        if (ignoreBody != null)
        {
            Instance.ShapeCast3D.AddException(ignoreBody);
        }

        Instance.ShapeCast3D.ForceShapecastUpdate();
        return ShapecastResult.From(Instance.ShapeCast3D);
    }

    public static ShapecastResult ShapeCast(Vector3 queryPosition, Shape3D shape, uint collisionMask)
    {
        return ShapeCast(queryPosition, shape, collisionMask, ignoreBody:null);
    }

    public static RaycastResult RaycastFromCamera(Camera3D cam)
    {
        Vector2 mousePos = cam.GetViewport().GetMousePosition();
        Vector3 projection = cam.ProjectRayOrigin(mousePos);
        projection += cam.ProjectRayNormal(mousePos) * 1000;
        
        RaycastResult result = Raycast(cam.GlobalPosition, projection, 1);
        return result;
    }

    public static RaycastResult PointIntersect(Vector3 position, uint collisionMask, bool collideWithAreas = false, bool collideWithBodies = true, params CollisionObject3D[] ignoreBodies)
    {
        Instance.RayCast3D.HitBackFaces = true;
        Instance.RayCast3D.HitFromInside = true;
        Instance.RayCast3D.Position = position;
        Instance.RayCast3D.TargetPosition = Vector3.Zero;
        Instance.RayCast3D.CollisionMask = collisionMask;
        Instance.RayCast3D.CollideWithAreas = collideWithAreas;
        Instance.RayCast3D.CollideWithBodies = collideWithBodies;
        Instance.RayCast3D.ClearExceptions();
        for (int i = 0; i < ignoreBodies.Length; i++)
        {
            Instance.RayCast3D.AddException(ignoreBodies[i]);
        }

        Instance.RayCast3D.ForceRaycastUpdate();
        return RaycastResult.From(Instance.RayCast3D);
    }

    public static ShapecastResult ShapeIntersect(Transform3D trans, Shape3D shape, uint collisionMask,
        bool collideWithAreas = false, bool collideWithBodies = true, int maxResults = 8, params CollisionObject3D[] ignoreBodies)
    {
        PhysicsShapeQueryParameters3D query = new PhysicsShapeQueryParameters3D()
            {
                Transform = trans,
                ShapeRid = shape.GetRid(),
                CollisionMask = collisionMask,
                CollideWithAreas = collideWithAreas,
                CollideWithBodies = collideWithBodies,
            };
            
            Array<Rid> excludes = new Array<Rid>();
            foreach (CollisionObject3D body in ignoreBodies)
            {
                excludes.Add(body.GetRid());
            }
            
            query.Exclude = excludes;

            NativeList<GodotObject> colliders = new NativeList<GodotObject>();
            PhysicsDirectSpaceState3D space = Instance.DirectSpaceState3D;
            Array<Dictionary> intersection = space.IntersectShape(query, 1);

            int i = 0;
            while (intersection.Count != 0 && i < maxResults)
            {
                Dictionary result = intersection[0];

                excludes.Add(result["rid"].AsRid());
                query.Exclude = excludes;
                colliders.Add(result["collider"].AsGodotObject());
                intersection = space.IntersectShape(query, 1);
                i++;
            }

            ShapecastResult shapecastResult = new ShapecastResult()
            {
                Hit = intersection.Count != 0,
                Colliders = new GodotObject[colliders.Count],
                HitPositions = new Vector3[colliders.Count],
                Normals = new Vector3[colliders.Count],
            };
            
            for (int j = 0; j < colliders.Count; j++)
            {
                shapecastResult.Colliders[j] = colliders[j];
                if (colliders[j] is CollisionObject3D collisionObject)
                {
                    shapecastResult.HitPositions[j] = collisionObject.GlobalPosition;
                    shapecastResult.Normals[j] = Vector3.Zero;
                }
            }
            
            return shapecastResult;
    }
}