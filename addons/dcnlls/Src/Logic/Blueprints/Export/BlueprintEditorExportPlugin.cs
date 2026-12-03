#if TOOLS
using System;
using System.Diagnostics;
using System.Linq;
using DCNLLS.Collections;
using DCNLLS.Editor;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Transient;
using DCNLLS.Logic.Blueprints.Interface;
using Godot;

namespace DCNLLS.Logic.Blueprints.Export;

[Tool]
public partial class BlueprintEditorExportPlugin : EditorExportPlugin
{
    private string[] _features;
    
    public override string _GetName()
    {
        return "A Blueprint Export Pipeline";
    }

    public override ulong _GetCustomizationConfigurationHash()
    {
        return GD.Randi(); // TODO: This makes us regenerate our stuff every time. We should find a better way to do this
    }

    public override void _ExportBegin(string[] features, bool isDebug, string path, uint flags)
    {
        _features = features;
    }

    public override void _ExportEnd()
    {
    }

    public override bool _BeginCustomizeResources(EditorExportPlatform platform, string[] features)
    {
        return true;
    }

    public override Resource? _CustomizeResource(Resource resource, string path)
    {
        if (resource is Blueprint blueprint)
        {
            bool flag = false;
            foreach (BaseEntity entity in blueprint.Objects)
            {
                if (entity is RedirectEntity)
                {
                    flag = true;
                    break;
                }
            }

            if (!flag)
                return blueprint;

            blueprint = (Blueprint)blueprint.DuplicateDeep(Resource.DeepDuplicateMode.All);
            blueprint.TransientData = null;
            blueprint.Comments = null;
            foreach (BaseEntity entity in blueprint.Objects)
            {
                if (entity is RedirectEntity redirect)
                {
                    HandleRedirect(redirect, blueprint);
                    Debug.Assert(blueprint.GetConnectionsFor(redirect.Identifier).Count == 0, "blueprint.GetConnectionsFor(source.Identifier).Count == 0");
                }

                entity.TransientData = null;
            }
            
            blueprint.InterfaceEntity.TransientData = null;
            foreach (InterfaceItem interfaceItem in blueprint.InterfaceEntity.GetAllItems())
            {
                interfaceItem.TransientData = null;
                interfaceItem.ExpectedRealm = 0;
            }

            blueprint.Objects = blueprint.Objects.Where(o => o is not RedirectEntity).ToArray();

            return blueprint;
        }
        
        return null;
    }

    private void HandleRedirect(RedirectEntity redirect, Blueprint blueprint)
    {
        RedirectEntity? sibling = blueprint.GetEditorEntity(redirect.Sibling) as RedirectEntity;
        Debug.Assert(sibling != null, "sibling != null", $"Every redirect must have a sibling. A redirect in {blueprint.ResourcePath} lacks one.");

        RedirectEntity source;
        RedirectEntity target;
        if (redirect.RedirectDirection == PortDirection.In)
        {
            source = redirect;
            target = sibling;
        }
        else
        {
            source = sibling;
            target = redirect;
        }
        
        switch (redirect.ConnectionKind)
        {
            case ConnectionKind.Property:
            {
                foreach (PropertyConnection sourceC in blueprint.GetPropConnectionsTo(source.Identifier))
                {
                    foreach (PropertyConnection targetC in blueprint.GetPropConnectionsFrom(target.Identifier))
                    {
                        targetC.SourceId = sourceC.SourceId;
                        targetC.SourceName = sourceC.SourceName;
                    }
                    
                    blueprint.PropertyConnections = blueprint.PropertyConnections.Where(c => c.SourceId != target.Identifier && c.TargetId != source.Identifier).ToArray();
                }
            } break;
            case ConnectionKind.Event:
            {
                NativeList<EventConnection> newConnections = new NativeList<EventConnection>();
                foreach (EventConnection sourceC in blueprint.GetEventConnectionsTo(source.Identifier))
                {
                    foreach (EventConnection targetC in blueprint.GetEventConnectionsFrom(target.Identifier))
                    {
                        EventConnection newConnection = new EventConnection();
                        newConnection.SourceId = sourceC.SourceId;
                        newConnection.TargetId = targetC.TargetId;
                        newConnection.SourceName = sourceC.SourceName;
                        newConnection.TargetName = targetC.TargetName;
                        newConnections.Add(newConnection);
                    }
                }
                
                blueprint.EventConnections = blueprint.EventConnections.Where(c => c.SourceId != target.Identifier && c.TargetId != source.Identifier).ToArray();
                blueprint.EventConnections = blueprint.EventConnections.Concat(newConnections).ToArray();
            } break;
            
            case ConnectionKind.None:
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
}
#endif