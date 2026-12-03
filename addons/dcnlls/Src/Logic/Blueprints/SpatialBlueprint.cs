using System.Diagnostics;
using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Spatial;
using Godot;

namespace DCNLLS.Logic.Blueprints;

[GlobalClass]
[Tool]
public partial class SpatialBlueprint : Blueprint
{
    /// <summary>
    /// If true, this blueprints attached node does not influence its transform
    /// </summary>
    [Export] public bool TopLevel { get; set; }

    public Node3D? AttachedNode3D
    {
        get
        {
            if (field == null)
                return AttachedNode as Node3D;
            
            return field;
        }
        set;
    }

    public Transform3D AttachedTransform3D { get; private set; }

    private Transform3D _transform = Transform3D.Identity;
    public Transform3D Transform
    {
        get => _transform;
        set
        {
            _transform = value;
            UpdateGlobalTransform();
        }
    }
    public Vector3 Position
    {
        get => Transform.Origin;
        set => Transform = Transform with { Origin = value };
    }
    public Basis Basis
    {
        get => Transform.Basis;
        set => Transform = Transform with { Basis = value };
    }

    public Transform3D GlobalTransform
    {
        get;
        set
        {
            field = value;
            if (TopLevel)
            {
                _transform = value;
                return;
            }
            
            _transform = AttachedTransform3D.AffineInverse() * value;
        }
    } = Transform3D.Identity;
    public Vector3 GlobalPosition
    {
        get => GlobalTransform.Origin;
        set => GlobalTransform = Transform with { Origin = value };
    }
    public Basis GlobalBasis
    {
        get => GlobalTransform.Basis;
        set => GlobalTransform = Transform with { Basis = value };
    }

    public World3D World3D { get; private set; }

    protected override void _Setup()
    {
        if (AttachedNode3D != null)
        {
            World3D = AttachedNode3D.GetWorld3D();
            AttachedTransform3D = AttachedNode3D.GlobalTransform;
        }
        else
        {
            World3D = AttachedNode.GetViewport().World3D;
            AttachedTransform3D = Transform3D.Identity;
        }
        
        UpdateGlobalTransform();
        if (!RenderingServer.Singleton.IsConnected(RenderingServer.SignalName.FramePostDraw, Callable.From(RenderingServerOnFramePostDraw)))
            RenderingServer.FramePostDraw += RenderingServerOnFramePostDraw;
    }

    private bool _hasDestroyed;
    private void RenderingServerOnFramePostDraw()
    {
        Debug.Assert(IsInstanceValid(this));
        Debug.Assert(IsInstanceValid(AttachedNode));
        Debug.Assert(!_hasDestroyed);
        
        if (AttachedNode3D != null && AttachedTransform3D != AttachedNode3D.GlobalTransform)
        {
            AttachedTransform3D = AttachedNode3D.GlobalTransform;
            UpdateGlobalTransform();
        }
    }

    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == Node3D.NotificationTransformChanged)
        {
            UpdateGlobalTransform();
        }
    }

    private void UpdateGlobalTransform()
    {
        if (TopLevel)
        {
            GlobalTransform = Transform;
        }
        else
        {
            GlobalTransform = AttachedTransform3D * Transform;
        }

        foreach (BaseEntity entity in Objects)
        {
            if (entity is not BaseSpatialEntity spatialEntity)
                continue;
            
            spatialEntity.UpdateGlobalTransform();
        }
    }
}