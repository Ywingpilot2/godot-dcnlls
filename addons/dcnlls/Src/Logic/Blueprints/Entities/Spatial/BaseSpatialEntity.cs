using System;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;

namespace DCNLLS.Logic.Blueprints.Entities.Spatial;

[GlobalClass]
[Tool]
public abstract partial class BaseSpatialEntity : BaseEntity
{
    private record struct LocalTransformProperties()
    {
        public bool GlobalTransformChanged = false;
        public Transform3D GlobalTransform = Transform3D.Identity;
        
        public bool TransformChanged = false;
        public Transform3D Transform = Transform3D.Identity;
        
        public bool PositionChanged = false;
        public Vector3 Position = Vector3.Zero;
        
        public bool RotationChanged = false;
        public Vector3 Rotation = Vector3.Zero;
        
        public bool ScaleChanged = false;
        public Vector3 Scale = Vector3.One;

        public Transform3D ConstructTransform3D()
        {
            Basis basis = Basis.FromEuler(Rotation) *  Basis.FromScale(Scale);
            return new Transform3D(basis, Position);
        }
    }
    
    [Export] public bool TopLevel { get; set; }
    public SpatialBlueprint? SpaceBlueprint => Blueprint as SpatialBlueprint;

    public World3D World
    {
        get
        {
            if (SpaceBlueprint != null)
                return SpaceBlueprint.World3D;

            return AttachedNode.GetViewport().World3D;
        }
    }

    public Transform3D ParentTransform
    {
        get
        {
            if (TopLevel)
                return Transform3D.Identity;

            if (SpaceBlueprint != null)
                return SpaceBlueprint.GlobalTransform;
            else
                return Transform3D.Identity;
        }
    }
    
    private LocalTransformProperties _localTransform = new LocalTransformProperties();
    
    private Transform3D _transform = Transform3D.Identity;
    public Transform3D Transform
    {
        get => _transform;
        set
        {
            _localTransform.TransformChanged = true;
            _localTransform.Transform = value;
            ConstructTransform();
        }
    }

    private Vector3 _position;

    [Export]
    public Vector3 Position
    {
        get => _localTransform.Position;
        set
        {
            _localTransform.PositionChanged = true;
            _localTransform.Position = value;
            ConstructTransform();
        }
    }

    [Export]
    public Vector3 Scale
    {
        get => _localTransform.Scale;
        set
        {
            _localTransform.ScaleChanged = true;
            _localTransform.Scale = value.Max(0.001f);
            ConstructTransform();
        }
    }

    [Export(PropertyHint.Range, "-360,360,0.1,or_less,or_greater,radians_as_degrees")]
    public Vector3 Rotation
    {
        get => _localTransform.Rotation;
        set
        {
            _localTransform.RotationChanged = true;
            _localTransform.Rotation = value;
            ConstructTransform();
        }
    }

    private Transform3D _globalTransform = Transform3D.Identity;
    [InputProperty]
    [OutputProperty]
    public Transform3D GlobalTransform
    {
        get => _globalTransform;
        set
        {
            _localTransform.GlobalTransformChanged = true;
            _localTransform.GlobalTransform = value;
            ConstructTransform();
            
            if (!IsCalledFromConnection() && ValidPushContext())
                PushPropertyUpdate(PropertyName.GlobalTransform, value);
        }
    }

    public Vector3 GlobalPosition
    {
        get => _globalTransform.Origin;
        set
        {
            if (TopLevel)
                Position = value;
            else
                Position = ParentTransform.AffineInverse() * value;
        }
    }

    public Basis GlobalBasis
    {
        get => _globalTransform.Basis;
        set => GlobalTransform = GlobalTransform with { Basis = value };
    }

    private void ConstructTransform()
    {
        bool updateGlobal = true;
        
        if (_localTransform.GlobalTransformChanged)
        {
            _globalTransform = _localTransform.GlobalTransform;
            if (TopLevel)
                _transform = _localTransform.GlobalTransform;
            else
                _transform = ParentTransform.AffineInverse() * _localTransform.GlobalTransform;
            
            _localTransform.Position = _transform.Origin;
            _localTransform.Rotation = _transform.Basis.GetEuler();
            _localTransform.Scale = _transform.Basis.Scale;
            updateGlobal = false;
        }
        if (_localTransform.TransformChanged)
        {
            _transform = _localTransform.Transform;
            _localTransform.Position = _transform.Origin;
            _localTransform.Rotation = _transform.Basis.GetEuler();
            _localTransform.Scale = _transform.Basis.Scale;
        }
        else
        {
            _transform = _localTransform.ConstructTransform3D();
        }
        
        _localTransform.GlobalTransformChanged = false;
        _localTransform.TransformChanged = false;
        _localTransform.PositionChanged = false;
        _localTransform.RotationChanged = false;
        _localTransform.ScaleChanged = false;
        
        if (updateGlobal)
            UpdateGlobalTransform();
        else
            _TransformChanged();
    }

    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == Node3D.NotificationTransformChanged)
        {
            UpdateGlobalTransform();
        }
    }

    internal void UpdateGlobalTransform()
    {
        if (TopLevel)
        {
            _globalTransform = Transform;
        }
        else
        {
            _globalTransform = ParentTransform * Transform;
        }
        
        if (ValidPushContext())
            PushPropertyUpdate(PropertyName.GlobalTransform, _globalTransform);
        
        _TransformChanged();
    }

    protected virtual void _TransformChanged()
    {
    }
    
    protected void ThrowIfNotSpatial()
    {
        if (Blueprint is not SpatialBlueprint)
            throw new InvalidCastException($"{ResourceName} is not a spatial blueprint, despite {ToString()} being a SpatialEntity");
    }

    public Vector3 ToGlobal(Vector3 position)
    {
        return GlobalTransform * position;
    }
    
    public Vector3 ToLocal(Vector3 position)
    {
        return position * GlobalTransform;
    }

    public override bool _PropertyCanRevert(StringName property)
    {
        if (property == PropertyName.Scale)
            return true;
        
        return base._PropertyCanRevert(property);
    }

    public override Variant _PropertyGetRevert(StringName property)
    {
        if (property == PropertyName.Scale)
        {
            return Vector3.One;
        }
        
        return base._PropertyGetRevert(property);
    }
}