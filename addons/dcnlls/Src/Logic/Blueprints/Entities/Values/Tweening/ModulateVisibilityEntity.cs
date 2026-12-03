using DCNLLS.Developer;
using DCNLLS.Logic.Blueprints.Connections;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities.Values.Tweening;

[GlobalClass]
[Tool]
public partial class ModulateVisibilityEntity : BaseEntity
{
    [Export] public bool AllowSelf { get; set; } = true;
    [Export] [InputProperty] public bool Visible = true;
    [Export] public Color VisibleModulateColor { get; set; } = Colors.White;
    [Export] public Color HiddenModulateColor { get; set; } = Colors.Transparent;
    
    [ExportGroup("Tweening")]
    [Export] public float Duration { get; set; } = 0.5f;
    [Export] public Tween.EaseType EaseType { get; set; }
    [Export] public Tween.TransitionType TransitionType { get; set; }
    
    [InputProperty] public CanvasItem? CanvasItem;
    private Tween? _currentTween;
    private Color _tweenTargetValue;

    public override Array<StringName> GetOutputEvents()
    {
        return ["FinishedShowing", "FinishedHiding"];
    }

    public override void _Ready()
    {
        CanvasItem? parent = GetItem();
        if (parent == null)
            return;
        
        if (Visible)
        {
            parent.Show();
            parent.Modulate = VisibleModulateColor;
        }
        else
        {
            parent.Hide();
            parent.Modulate = HiddenModulateColor;
        }
        _tweenTargetValue = GetParentProperty();
    }

    private bool _firstSetVisible;

    protected override void _OnPropertyUpdate(string property, Variant value)
    {
        if (property == PropertyName.CanvasItem)
        {
            CanvasItem = value.As<CanvasItem>();
            if (CanvasItem != null)
            {
                if (Visible)
                {
                    CanvasItem.Show();
                    CanvasItem.Modulate = VisibleModulateColor;
                }
                else
                {
                    CanvasItem.Hide();
                    CanvasItem.Modulate = HiddenModulateColor;
                }
                _tweenTargetValue = GetParentProperty();
            }
        }
        else if (property == PropertyName.Visible)
        {
            Visible = value.AsBool();
            if (!_firstSetVisible)
            {
                if (CanvasItem != null)
                {
                    if (Visible)
                    {
                        CanvasItem.Show();
                        CanvasItem.Modulate = VisibleModulateColor;
                    }
                    else
                    {
                        CanvasItem.Hide();
                        CanvasItem.Modulate = HiddenModulateColor;
                    }
                    
                    _tweenTargetValue = GetParentProperty();
                }
                
                _firstSetVisible = true;
            }
        }
        else
        {
            base._OnPropertyUpdate(property, value);
        }
    }

    protected override void _Process(double delta)
    {
        CanvasItem? item = GetItem();
        if (item == null)
            return;
        
        Color result;
        if (Visible)
        {
            result = VisibleModulateColor;
            item.Show();
        }
        else
            result = HiddenModulateColor;
        
        if (!result.IsEqualApprox(_tweenTargetValue) && _currentTween == null)
        {
            Tween tween = item.CreateTween().SetParallel();
            tween = tween.SetEase(EaseType);
            tween = tween.SetTrans(TransitionType);
                
            _currentTween = tween;
            _currentTween.Finished += CurrentTweenOnFinished;
            tween.TweenProperty(item, new NodePath("modulate"), result, Duration);
            _tweenTargetValue = result;
        }
    }

    protected override void _Destroy()
    {
        if (_currentTween != null && IsInstanceValid(_currentTween))
        {
            _currentTween.Finished -= CurrentTweenOnFinished;
            _currentTween.Kill();
        }
    }

    [EventInput]
    public void Show()
    {
        Visible = true;
    }

    [EventInput]
    public void Hide()
    {
        Visible = false;
    }

    private void CurrentTweenOnFinished()
    {
        if (_currentTween != null)
        {
            _currentTween.Finished -= CurrentTweenOnFinished;
            _currentTween.Dispose();
        }

        _currentTween = null;
        CanvasItem? item = GetItem();
        if (item == null)
        {
            DeveloperConsole.PrintError("ModulateVisibilityEntity: Tween finished without a CanvasItem");
            return;
        }
        
        if (item.Modulate.IsEqualApprox(HiddenModulateColor))
        {
            item.Hide();
            PushEvent("FinishedHiding", new EventPushInfo());
        }
        else
        {
            PushEvent("FinishedShowing", new EventPushInfo());
        }
    } 

    private Color GetParentProperty()
    {
        return GetItem()!.Modulate;
    }

    private CanvasItem? GetItem()
    {
        if (CanvasItem == null && AllowSelf)
            return AttachedNode as CanvasItem;
        
        return CanvasItem;
    }
}