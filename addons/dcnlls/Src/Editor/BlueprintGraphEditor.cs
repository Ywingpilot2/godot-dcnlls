#if TOOLS
using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using DCNLLS.Collections;
using DCNLLS.Extensions;
using DCNLLS.Logic.Blueprints;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Entities.Transient;
using DCNLLS.Logic.Blueprints.Interface;
using DCNLLS.Logic.Blueprints.Transient;
using DCNLLS.Networking;
using Godot.Collections;

namespace DCNLLS.Editor;

[Tool]
public partial class BlueprintGraphEditor : GraphEdit
{
    [Export] public PackedScene NodeTemplate;
    [Export] public PackedScene InterfaceTemplate;
    [Export] public PackedScene RedirectTemplate;
    [Export] public PackedScene CommentTemplate;

    public Array<NodePath> Selection = new Array<NodePath>();
    [Export] public Blueprint EditedBlueprint;
    public bool IsEditor;

    #region Logic

    public override void _EnterTree()
    {
        if (EditedBlueprint == null)
            return;
        
        ConnectionRequest += OnConnectionRequest;
        DisconnectionRequest += OnDisconnectionRequest;
        NodeSelected += OnNodeSelected;
        NodeDeselected += OnNodeDeselected;
    }

    public override void _Ready()
    {
        if (EditedBlueprint == null)
            return;

        ScrollOffset = EditedBlueprint.TransientData.Position;
        Zoom = EditedBlueprint.TransientData.Zoom;

        foreach (InterfaceItem interfaceItem in EditedBlueprint.InterfaceEntity.InterfaceItems)
        {
            InterfaceNode node = InterfaceTemplate.Instantiate<InterfaceNode>();
            node.ConnectionKind = interfaceItem.Kind;
            node.TemplateValue = EditedBlueprint.InterfaceEntity;
            node.TemplateSubItem = interfaceItem;
            node.Direction = interfaceItem.Direction.Opposite();
            node.InterfaceName = interfaceItem.InterfaceName;
            node.PositionOffset = interfaceItem.TransientData.Position;
            AddChild(node);
        }
        
        foreach (BaseEntity blueprintObject in EditedBlueprint.Objects)
        {
            if (blueprintObject is RedirectEntity redirectEntity)
            {
                RedirectNode node = RedirectTemplate.Instantiate<RedirectNode>();
                node.TemplateValue = redirectEntity;
                node.PositionOffset = redirectEntity.TransientData.Position;
                AddChild(node);
            }
            else
            {
                EntityNode node = NodeTemplate.Instantiate<EntityNode>();
                node.TemplateValue = blueprintObject;
                node.PositionOffset = blueprintObject.TransientData.Position;
                AddChild(node);
            }
        }

        foreach (EventConnection eventConnection in EditedBlueprint.EventConnections.ToList())
        {
            BaseBlueprintGraphNode? source = GetBlueprintNode(eventConnection.SourceId, eventConnection.SourceName);
            BaseBlueprintGraphNode? target = GetBlueprintNode(eventConnection.TargetId, eventConnection.TargetName);
            if (source == null || target == null)
            {
                EditedBlueprint.EventConnections = [.. EditedBlueprint.EventConnections.Where(c => c != eventConnection)];
                GD.PrintErr($"An event connection was missing between {eventConnection.SourceName} and {eventConnection.TargetName}");
                continue;
            }
            
            if (!source.HasOutput(eventConnection.SourceName) || !target.HasInput(eventConnection.TargetName))
            {
                EditedBlueprint.EventConnections = [.. EditedBlueprint.EventConnections.Where(c => c != eventConnection)];
                GD.PrintErr($"Connection {eventConnection} is no longer valid, removing.");
                continue;
            }
            
            PortInfo output = source.GetOutput(eventConnection.SourceName);
            PortInfo input = target.GetInput(eventConnection.TargetName);
            
            Error error = ConnectNode(source.Name, output.Index, target.Name, input.Index);
            if (error != Error.Ok)
                continue;
            
            output.ConnectToPort(input);
            input.ConnectToPort(output);
        }

        foreach (PropertyConnection propertyConnection in EditedBlueprint.PropertyConnections)
        {
            BaseBlueprintGraphNode? source = GetBlueprintNode(propertyConnection.SourceId, propertyConnection.SourceName);
            BaseBlueprintGraphNode? target = GetBlueprintNode(propertyConnection.TargetId, propertyConnection.TargetName);
            if (source == null || target == null)
            {
                EditedBlueprint.PropertyConnections = [.. EditedBlueprint.PropertyConnections.Where(c => c != propertyConnection)];
                GD.PrintErr($"An event connection was missing between {propertyConnection.SourceName} and {propertyConnection.TargetName}");
                continue;
            }
            
            if (!source.HasOutput(propertyConnection.SourceName) || !target.HasInput(propertyConnection.TargetName))
            {
                EditedBlueprint.PropertyConnections = [.. EditedBlueprint.PropertyConnections.Where(c => c != propertyConnection)];
                GD.PrintErr($"Connection {propertyConnection} is no longer valid, removing.");
                continue;
            }
            
            PortInfo output = source.GetOutput(propertyConnection.SourceName);
            PortInfo input = target.GetInput(propertyConnection.TargetName);
            
            Error error = ConnectNode(source.Name, output.Index, target.Name, input.Index);
            if (error != Error.Ok)
                continue;
            
            output.ConnectToPort(input);
            input.ConnectToPort(output);
        }

        foreach (CommentNodeTransientData transientData in EditedBlueprint.Comments)
        {
            CommentNode commentNode = CommentTemplate.Instantiate<CommentNode>();
            commentNode.TransientData = transientData;
            AddChild(commentNode);
        }
    }

    public override async void _GuiInput(InputEvent inputEvent)
    {
        if (EditedBlueprint == null)
            return;
        
        if (inputEvent is InputEventKey eventKey)
        {
            switch (eventKey.Keycode)
            {
                case Key.Delete:
                {
                    AcceptEvent();
                    if (Selection.Count != 0)
                    {
                        foreach (NodePath nodePath in Selection.Duplicate())
                        {
                            RemoveBlueprintNode(nodePath);
                        }
                    }
                    else if (GetClosestConnectionAtPoint(GetLocalMousePosition()).Count != 0)
                    {
                        Dictionary dictionary = GetClosestConnectionAtPoint(GetLocalMousePosition());
                        OnDisconnectionRequest(dictionary["from_node"].AsStringName(), dictionary["from_port"].AsInt32(), dictionary["to_node"].AsStringName(), dictionary["to_port"].AsInt32());
                    }
                    
                    EditorInterface.Singleton.MarkSceneAsUnsaved();
                } break;
            }
        }
        else if (inputEvent is InputEventMouseButton eventMouseButton)
        {
            switch (eventMouseButton.ButtonIndex)
            {
                case MouseButton.Right when eventMouseButton.IsReleased():
                {
                    Dictionary dictionary = GetClosestConnectionAtPoint(GetLocalMousePosition());
                    BaseConnection? connection = FindConnection(dictionary);
                    
                    AcceptEvent();
                    Array<string> options = ["Add Node", "Add Input", "Add Output", "Add Redirect", "Add Comment"];

                    string result = await PopupUtils.PopupContextMenu(options, this);
                    if (string.IsNullOrEmpty(result))
                        return;

                    switch (result)
                    {
                        case "Add Node":
                        {
                            CreateStateNodeGui(GetLocalMousePosition());
                        } break;
                        case "Add Redirect":
                        {
                            RedirectEntity source = new RedirectEntity();
                            source.RedirectDirection = PortDirection.In;
                                
                            RedirectEntity target = new RedirectEntity();
                            target.RedirectDirection = PortDirection.Out;

                            source.Sibling = target.Identifier;
                            target.Sibling = source.Identifier;
                                
                            SharedRedirectData data = new SharedRedirectData();
                            data.ConnectionKind = ConnectionKind.Event;

                            if (connection != null)
                            {
                                if (connection is EventConnection)
                                {
                                    data.ConnectionKind = ConnectionKind.Event;
                                }
                                else if (connection is PropertyConnection)
                                {
                                    data.ConnectionKind = ConnectionKind.Property;
                                }
                                else
                                {
                                    throw new NotImplementedException();
                                }
                            }
                                
                            source.SharedData = data;
                            target.SharedData = data;
                            AddObject(source);
                            AddObject(target);
                                
                            RedirectNode sourceNode = RedirectTemplate.Instantiate<RedirectNode>();
                            RedirectNode targetNode = RedirectTemplate.Instantiate<RedirectNode>();
                            Vector2 position = GetLocalMousePosition();

                            sourceNode.TemplateValue = source;
                            targetNode.TemplateValue = target;
                                
                            sourceNode.PositionOffset = LocalPositionToGraphPosition(position);
                            position += Vector2.Right * targetNode.Size.X * 2 * Zoom;
                            targetNode.PositionOffset = LocalPositionToGraphPosition(position);
                                
                            AddChild(sourceNode);
                            AddChild(targetNode);
                                
                            SetSelected(sourceNode);

                            if (connection != null)
                            {
                                if (connection is EventConnection eventConnection)
                                {
                                    RemoveEventConnection(eventConnection);
                                }
                                else if (connection is PropertyConnection propertyConnection)
                                {
                                    RemovePropertyConnection(propertyConnection);
                                }
                                
                                BaseBlueprintGraphNode? cSourceNode = GetBlueprintNode(connection.SourceId, connection.SourceName);
                                if (cSourceNode == null)
                                    return;
                                
                                BaseBlueprintGraphNode? cTargetNode = GetBlueprintNode(connection.TargetId, connection.TargetName);
                                if (cTargetNode == null)
                                    return;

                                PortInfo sourcePort = cSourceNode.GetOutput(connection.SourceName);
                                PortInfo targetPort = cTargetNode.GetInput(connection.TargetName);
                                
                                ConnectPort(sourcePort, sourceNode.RedirectPort);
                                ConnectPort(targetNode.RedirectPort, targetPort);
                            }
                        } break;
                        case "Add Comment":
                        {
                            AddComment();
                        } break;
                        case "Add Input":
                        {
                            AddInterface(PortDirection.In);
                        } break;
                        case "Add Output":
                        {
                            AddInterface(PortDirection.Out);
                        } break;
                    }
                } break;
            }
        }
    }

    public void AddInterface(PortDirection portDirection)
    {
        Debug.Assert(EditedBlueprint != null);
        InterfaceItem newInterface = new InterfaceItem();
        newInterface.Direction = portDirection;
        newInterface.InterfaceName = $"Interface{EditedBlueprint.InterfaceEntity.InterfaceItems.Length}";
        newInterface.Kind = ConnectionKind.Property;
        EditedBlueprint.InterfaceEntity.InterfaceItems = EditedBlueprint.InterfaceEntity.InterfaceItems.Append(newInterface).ToArray();
        
        InterfaceNode newNode = InterfaceTemplate.Instantiate<InterfaceNode>();
        newNode.ConnectionKind = newInterface.Kind;
        newNode.TemplateValue = EditedBlueprint.InterfaceEntity;
        newNode.TemplateSubItem = newInterface;
        newNode.Direction = newInterface.Direction.Opposite();
        newNode.InterfaceName = newInterface.InterfaceName;
        AddChild(newNode);
    }

    public void AddComment()
    {
        Debug.Assert(EditedBlueprint != null);
        CommentNode? commentNode = CommentTemplate.Instantiate<CommentNode>();
        CommentNodeTransientData transientData = new CommentNodeTransientData();
        commentNode.TransientData = transientData;
        transientData.Identifier = commentNode.Identifier;
        Vector2 position = GetLocalMousePosition();

        if (Selection.Count == 0)
        {
            transientData.PositionOffset = LocalPositionToGraphPosition(position);
            transientData.Size = new Vector2(250f, 150f);
        }
        else
        {
            foreach (NodePath nodePath in Selection)
            {
                BaseBlueprintGraphNode? graphNode = GetBlueprintNode(nodePath);
                if (graphNode == null)
                    continue;

                if (transientData.PositionOffset != Vector2.Zero)
                    transientData.PositionOffset = transientData.PositionOffset.Min(graphNode.PositionOffset);
                else
                    transientData.PositionOffset = graphNode.PositionOffset;
                                    
                transientData.Size = (transientData.PositionOffset -
                                      transientData.Size.Max(graphNode.PositionOffset +
                                                             graphNode.Size)).Abs();
            }

            Vector2 margin = Vector2.One * 45;
            transientData.PositionOffset -= margin;
            transientData.Size += margin * 2;
        }
                            
        EditedBlueprint.Comments.Add(transientData);
        AddChild(commentNode);
    }

    public void AboutToSave()
    {
        Debug.Assert(EditedBlueprint != null);
        
        foreach (Node child in GetChildren())
        {
            if (child is CommentNode commentNode)
            {
                commentNode.SaveData();
            }
            
            if (child is not BaseBlueprintGraphNode graphNode)
                continue;
            
            graphNode.SaveTransientData();
        }

        EditedBlueprint.TransientData.Position = ScrollOffset;
        EditedBlueprint.TransientData.Zoom = Zoom;
    }

    private void CreateStateNodeGui(Vector2 position)
    {
        Debug.Assert(EditedBlueprint != null);
        
        EditorInterface.Singleton.PopupCreateDialog(Callable.From<StringName>(name =>
        {
            if (string.IsNullOrEmpty(name))
                return;
                    
            // TODO: Reflection crap sucks
            CSharpScript script = GD.Load<CSharpScript>(name);
            Variant variant = script.New();
            if (variant.Obj is not BaseEntity state)
            {
                GD.PrintErr("Failed to find type: " + name);
                return;
            }

            state.Identifier = GD.Randi();
            while (GetEntityNode(state.Identifier) != null)
            {
                state.Identifier = GD.Randi();
            }

            AddObject(state);
            EntityNode node = NodeTemplate.Instantiate<EntityNode>();
            node.Name = state.Identifier.ToString();
            node.TemplateValue = state;
                    
            AddChild(node);
            SetSelected(node);
            node.PositionOffset = LocalPositionToGraphPosition(position);
            EditorInterface.Singleton.MarkSceneAsUnsaved();
        }), "BaseEntity", dialogTitle:"Add Entity", typeBlocklist:["InterfaceEntity","RedirectEntity"]);
    }
    
    public Vector2 LocalPositionToGraphPosition(Vector2 position) => (position + ScrollOffset) / Zoom;

    private void OnNodeSelected(Node node)
    {
        Selection.Add(GetPathTo(node));
        
        switch (node)
        {
            case EntityNode entityNode:
                EditorInterface.Singleton.EditResource(entityNode.TemplateValue);
                break;
            case RedirectNode redirectNode:
                EditorInterface.Singleton.EditResource(redirectNode.TemplateValue);
                break;
            case CommentNode commentNode:
                EditorInterface.Singleton.EditResource(commentNode.TransientData);
                break;
            case InterfaceNode interfaceNode:
                EditorInterface.Singleton.EditResource(interfaceNode.TemplateSubItem);
                break;
        }
    }
    
    private void OnNodeDeselected(Node node)
    {
        Selection.Remove(GetPathTo(node));
    }

    public void RemoveBlueprintNode(NodePath nodePath)
    {
        Debug.Assert(EditedBlueprint != null, "EditedBlueprint != null");
        
        Node? node = GetNodeOrNull(nodePath);
        if (node == null)
            return;
        
        if (node is CommentNode commentNode)
        {
            RemoveChild(commentNode);
            Selection.Remove(nodePath);
            EditedBlueprint.Comments.Remove(commentNode.TransientData!);
            return;
        }

        if (node is not BaseBlueprintGraphNode blueprintNode)
            return;

        blueprintNode.OnPreRemove();
        if (blueprintNode is EntityNode entityNode)
        {
            Debug.Assert(entityNode.TemplateValue != null);
            RemoveConnectionsFrom(blueprintNode.Identifier);
            RemoveConnectionsTo(blueprintNode.Identifier);
            RemoveObject(entityNode.TemplateValue);
            
        }
        else if (blueprintNode is RedirectNode redirectNode)
        {
            Debug.Assert(redirectNode.TemplateValue != null);
            RemoveConnectionsFrom(redirectNode.Identifier);
            RemoveConnectionsTo(redirectNode.Identifier);
            RemoveObject(redirectNode.TemplateValue);
            
            RedirectNode? siblingNode = GetBlueprintNode(redirectNode.TemplateValue.Sibling) as RedirectNode;
            if (siblingNode != null)
            {
                siblingNode.OnPreRemove();
                
                RemoveConnectionsFrom(redirectNode.TemplateValue.Sibling);
                RemoveConnectionsTo(redirectNode.TemplateValue.Sibling);
                RemoveObject(siblingNode.TemplateValue);
                Selection.Remove(siblingNode.GetPath());
                RemoveChild(siblingNode);
            }
        }
        else if (blueprintNode is InterfaceNode interfaceNode)
        {
            if (interfaceNode.Direction == PortDirection.Out)
                RemoveConnectionsFrom(interfaceNode.Identifier, interfaceNode.InterfaceName);
            else
                RemoveConnectionsTo(interfaceNode.Identifier, interfaceNode.InterfaceName);

            EditedBlueprint.InterfaceEntity.InterfaceItems = EditedBlueprint.InterfaceEntity.InterfaceItems
                .Where(i => i != interfaceNode.TemplateSubItem).ToArray();
        }
                            
        RemoveChild(blueprintNode);
        Selection.Remove(nodePath);
    }

    private void OnDisconnectionRequest(StringName fromNode, long fromPort, StringName toNode, long toPort)
    {
        Debug.Assert(EditedBlueprint != null);
        
        BaseBlueprintGraphNode fromRef = GetNode<BaseBlueprintGraphNode>(fromNode.ToString());
        BaseBlueprintGraphNode toRef = GetNode<BaseBlueprintGraphNode>(toNode.ToString());
        PortInfo output = fromRef.GetOutput((int)fromPort);
        PortInfo input = toRef.GetInput((int)toPort);

        if (output.Kind == ConnectionKind.Property)
        {
            foreach (PropertyConnection connection in EditedBlueprint.PropertyConnections.ToArray())
            {
                if (connection.SourceId == fromRef.Identifier && connection.TargetId == toRef.Identifier &&
                    connection.TargetName == input.Name && connection.SourceName == output.Name)
                {
                    RemovePropertyConnection(connection);
                    break;
                }
            }
        }
        else
        {
            foreach (EventConnection connection in EditedBlueprint.EventConnections.ToArray())
            {
                if (connection.SourceId == fromRef.Identifier && connection.TargetId == toRef.Identifier &&
                    connection.TargetName == input.Name && connection.SourceName == output.Name)
                {
                    RemoveEventConnection(connection);
                    break;
                }
            }
        }
        
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    private void OnConnectionRequest(StringName fromNode, long fromPort, StringName toNode, long toPort)
    {
        Debug.Assert(EditedBlueprint != null);
        BaseBlueprintGraphNode fromRef = GetNode<BaseBlueprintGraphNode>(fromNode.ToString());
        BaseBlueprintGraphNode toRef = GetNode<BaseBlueprintGraphNode>(toNode.ToString());
        
        PortInfo output = fromRef.GetOutput((int)fromPort);
        PortInfo input = toRef.GetInput((int)toPort);
        
        Debug.Assert(output.Kind != ConnectionKind.None);
        Debug.Assert(input.Kind != ConnectionKind.None);
        
        if (output.Kind != input.Kind)
            return;

        if (input.Kind == ConnectionKind.Property)
        {
            if (!string.IsNullOrEmpty(input.PortType) && !string.IsNullOrEmpty(output.PortType))
            {
                // TODO: this code is lame
                if (!string.Equals(input.PortType, output.PortType, StringComparison.InvariantCultureIgnoreCase))
                {
                    Type? inType = Type.GetType(input.PortType);
                    Type? outType = Type.GetType(output.PortType);
                    if (inType != null && outType != null)
                    {
                        if (!outType.IsSubclassOf(inType))
                            return;
                    }
                    else
                    {
                        return;
                    }
                }
            }
            
            if (EditedBlueprint.GetPropConnection(fromRef.Identifier, output.Name, toRef.Identifier, input.Name) != null)
                return;

            if (EditedBlueprint.GetPropConnectionTo(toRef.Identifier, input.Name) != null)
            {
                RemovePropertyConnectionsTo(toRef.Identifier, input.Name);
            }
        }
        else if (input.Kind == ConnectionKind.Event && EditedBlueprint.GetEventConnection(fromRef.Identifier, output.Name, toRef.Identifier, input.Name) != null)
            return;
        
        Error error = ConnectNode(fromNode, (int)fromPort, toNode, (int)toPort);
        if (error != Error.Ok)
            return;
        
        output.ConnectToPort(input);
        input.ConnectToPort(output);
        switch (input.Kind)
        {
            case ConnectionKind.Property:
            {
                PropertyConnection connection = new PropertyConnection();
                connection.SourceId = fromRef.Identifier;
                connection.SourceName = output.Name;
                connection.TargetId = toRef.Identifier;
                connection.TargetName = input.Name;
                EditedBlueprint.PropertyConnections = EditedBlueprint.PropertyConnections.Append(connection).ToArray();
                
                DetermineRealmConnection(connection);
            } break;
            case ConnectionKind.Event:
            {
                EventConnection connection = new EventConnection();
                connection.SourceId = fromRef.Identifier;
                connection.SourceName = output.Name;
                connection.TargetId = toRef.Identifier;
                connection.TargetName = input.Name;
                EditedBlueprint.EventConnections = EditedBlueprint.EventConnections.Append(connection).ToArray();
                DetermineRealmConnection(connection);
            } break;
            
            case ConnectionKind.None:
            default:
                throw new ArgumentOutOfRangeException();
        }
        
        fromRef.OnConnectionAddedFrom(output.Name);
        toRef.OnConnectionAddedFrom(input.Name);
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    #endregion

    #region Enumeration

    #region Connections

    public BaseConnection? FindConnection(Dictionary dictionary)
    {
        if (dictionary.Count == 0)
            return null;
        
        return FindConnection(dictionary["from_node"].AsStringName(),
            dictionary["from_port"].AsInt32(), dictionary["to_node"].AsStringName(),
            dictionary["to_port"].AsInt32());
    }

    public BaseConnection? FindConnection(StringName fromNode, long fromPort, StringName toNode, long toPort)
    {
        BaseBlueprintGraphNode fromRef = GetNode<BaseBlueprintGraphNode>(fromNode.ToString());
        BaseBlueprintGraphNode toRef = GetNode<BaseBlueprintGraphNode>(toNode.ToString());
        PortInfo output = fromRef.GetOutput((int)fromPort);
        PortInfo input = toRef.GetInput((int)toPort);
        if (output.Kind == ConnectionKind.Property)
        {
            foreach (PropertyConnection connection in EditedBlueprint.PropertyConnections.ToArray())
            {
                if (connection.SourceId == fromRef.Identifier && connection.TargetId == toRef.Identifier &&
                    connection.TargetName == input.Name && connection.SourceName == output.Name)
                {
                    return connection;
                }
            }
        }
        else
        {
            foreach (EventConnection connection in EditedBlueprint.EventConnections.ToArray())
            {
                if (connection.SourceId == fromRef.Identifier && connection.TargetId == toRef.Identifier &&
                    connection.TargetName == input.Name && connection.SourceName == output.Name)
                {
                    return connection;
                }
            }
        }
        
        return null;
    }

    public Array<BaseConnection> GetConnectionsTo(BaseBlueprintGraphNode toNode)
    {
        Array<BaseConnection> connections = new Array<BaseConnection>();
        
        foreach (PortInfo input in toNode.GetInputs())
        {
            connections.AddRange(GetConnectionsTo(toNode, input.Name));
        }
        
        return connections;
    }

    public Array<BaseConnection> GetConnectionsTo(BaseBlueprintGraphNode toNode, int toPort)
    {
        Debug.Assert(EditedBlueprint != null);
        
        Array<BaseConnection> connections = new Array<BaseConnection>();
        PortInfo portInfo = toNode.GetInput(toPort);
        if (portInfo.Kind == ConnectionKind.Property)
        {
            PropertyConnection? connection = EditedBlueprint.GetPropConnectionTo(toNode.Identifier, portInfo.Name);
            if (connection != null)
                connections.Add(connection);
        }
        else
            connections.AddRange(EditedBlueprint.GetEventConnectionsTo(toNode.Identifier, portInfo.Name));
        
        return connections;
    }

    public Array<BaseConnection> GetConnectionsTo(BaseBlueprintGraphNode toNode, StringName toPort)
    {
        Array<BaseConnection> connections = new Array<BaseConnection>();
        PortInfo portInfo = toNode.GetInput(toPort);
        if (portInfo.Kind == ConnectionKind.Property)
        {
            PropertyConnection? connection = EditedBlueprint.GetPropConnectionTo(toNode.Identifier, toPort);
            if (connection != null)
                connections.Add(connection);
        }
        else
            connections.AddRange(EditedBlueprint.GetEventConnectionsTo(toNode.Identifier, toPort));
        
        return connections;
    }

    public Array<BaseConnection> GetConnectionsFrom(BaseBlueprintGraphNode fromNode)
    {
        Array<BaseConnection> connections = new Array<BaseConnection>();
        
        foreach (PortInfo output in fromNode.GetOutputs())
        {
            connections.AddRange(GetConnectionsFrom(fromNode, output.Name));
        }

        return connections;
    }

    public Array<BaseConnection> GetConnectionsFrom(BaseBlueprintGraphNode fromNode, int fromPort)
    {
        Debug.Assert(EditedBlueprint != null);
        
        Array<BaseConnection> connections = new Array<BaseConnection>();
        PortInfo portInfo = fromNode.GetOutput(fromPort);
        if (portInfo.Kind == ConnectionKind.Property)
        {
            connections.AddRange(EditedBlueprint.GetPropConnectionsFrom(fromNode.Identifier, portInfo.Name));
        }
        else
            connections.AddRange(EditedBlueprint.GetEventConnectionsFrom(fromNode.Identifier, portInfo.Name));
        
        return connections;
    }
    
    public Array<BaseConnection> GetConnectionsFrom(BaseBlueprintGraphNode fromNode, StringName fromPort)
    {
        Debug.Assert(EditedBlueprint != null);
        
        Array<BaseConnection> connections = new Array<BaseConnection>();
        PortInfo portInfo = fromNode.GetOutput(fromPort);
        if (portInfo.Kind == ConnectionKind.Property)
        {
            connections.AddRange(EditedBlueprint.GetPropConnectionsFrom(fromNode.Identifier, portInfo.Name));
        }
        else
            connections.AddRange(EditedBlueprint.GetEventConnectionsFrom(fromNode.Identifier, portInfo.Name));
        
        return connections;
    }

    #endregion

    #region Entities

    public BaseBlueprintGraphNode? GetBlueprintNode(ulong id, StringName? portName = null)
    {
        Debug.Assert(EditedBlueprint != null);
        
        if (id == EditedBlueprint.InterfaceEntity.Identifier && portName == null)
            throw new ArgumentNullException(nameof(portName));

        foreach (Node node in GetChildren())
        {
            if (id != EditedBlueprint.InterfaceEntity.Identifier)
            {
                if (node is EntityNode blueprintNode)
                {
                    if (blueprintNode.Identifier == id)
                        return blueprintNode;
                }
                else if (node is RedirectNode redirectNode)
                {
                    if (redirectNode.Identifier == id)
                        return redirectNode;
                }
            }
            else
            {
                if (node is not InterfaceNode interfaceNode)
                    continue;
                
                if (interfaceNode.InterfaceName == portName)
                    return interfaceNode;
            }
        }
        
        return null;
    }

    public BaseBlueprintGraphNode? GetBlueprintNode(StringName nodeName)
    {
        Debug.Assert(EditedBlueprint != null);
        return GetNodeOrNull<BaseBlueprintGraphNode>(nodeName.ToString());
    }

    public BaseBlueprintGraphNode? GetBlueprintNode(NodePath nodePath)
    {
        Debug.Assert(EditedBlueprint != null);
        return GetNodeOrNull<BaseBlueprintGraphNode>(nodePath);
    }

    public EntityNode? GetEntityNode(ulong id)
    {
        Debug.Assert(EditedBlueprint != null);
        if (id == EditedBlueprint.InterfaceEntity.Identifier)
            throw new InvalidOperationException();
        
        foreach (Node node in GetChildren())
        {
            if (node is not EntityNode blueprintNode)
                continue;
            
            if (blueprintNode.Identifier == id)
                return blueprintNode;
        }
        
        return null;
    }

    #endregion

    #endregion

    #region Editing

    #region Objects

    public void RemoveObject(BaseEntity obj)
    {
        Debug.Assert(EditedBlueprint != null);
        EditedBlueprint.Objects = EditedBlueprint.Objects.Where(o => o != obj).ToArray();
    }

    public void AddObject(BaseEntity obj)
    {
        Debug.Assert(EditedBlueprint != null);
        EditedBlueprint.Objects = EditedBlueprint.Objects.Append(obj).ToArray();
    }

    #endregion

    #region Networking

    public void DetermineRealmConnection(BaseConnection connection)
    {
        BaseBlueprintGraphNode? fromRef = GetBlueprintNode(connection.SourceId, connection.SourceName);
        BaseBlueprintGraphNode? toRef = GetBlueprintNode(connection.TargetId, connection.TargetName);
        
        Debug.Assert(fromRef != null);
        Debug.Assert(toRef != null);
        
        connection.Realm = fromRef.GetOutputRealm(connection.SourceName);
        
        // optimization trick
        // If the source is client and server and the target is exclusively on the server, the server should never need
        // to evaluate this connection
        if (connection.Realm == Realm.ClientAndServer)
        {
            if (toRef.GetInputRealm(connection.TargetName) == Realm.Client)
                connection.Realm = Realm.Client; // This should exclusively execute on the client
            else if (toRef.GetInputRealm(connection.TargetName) == Realm.Server)
                connection.Realm = Realm.Server; // this should exclusively execute on the server
        }
        
        DetermineEntityFlags(toRef);
    }

    public void DetermineEntityFlags(BaseBlueprintGraphNode node)
    {
        EntityFlags flags = (node.GetFlags() & EntityFlags.EventSubthread) | (node.GetFlags() & EntityFlags.PropertySubthread);
        foreach (BaseConnection connection in GetConnectionsTo(node))
        {
            switch (connection)
            {
                case EventConnection:
                {
                    switch (connection.Realm)
                    {
                        case Realm.Client:
                        {
                            flags |= EntityFlags.ClientEvent;
                        } break;
                        case Realm.Server:
                        {
                            flags |= EntityFlags.ServerEvent;
                        } break;
                        case Realm.ClientAndServer:
                        {
                            flags |= EntityFlags.ClientEvent;
                            flags |= EntityFlags.ServerEvent;
                    
                        } break;
                    }
                } break;
                case PropertyConnection:
                {
                    switch (connection.Realm)
                    {
                        case Realm.Client:
                        {
                            flags |= EntityFlags.ClientProperty;
                        } break;
                        case Realm.Server:
                        {
                            flags |= EntityFlags.ServerProperty;
                        } break;
                        case Realm.ClientAndServer:
                        {
                            flags |= EntityFlags.ClientProperty;
                            flags |= EntityFlags.ServerProperty;
                    
                        } break;
                    }
                } break;
            }
        }
        
        node.SetFlags(flags);
    }

    #endregion

    #region Connections

    public void ConnectPort(PortInfo source, PortInfo target)
    {
        BaseBlueprintGraphNode? sourceNode = GetBlueprintNode(source.PortOwner, source.Name);
        BaseBlueprintGraphNode? targetNode = GetBlueprintNode(target.PortOwner, target.Name);
        Debug.Assert(sourceNode != null);
        Debug.Assert(targetNode != null);
        
        if (target.Kind == ConnectionKind.Property && target.IsPortConnected)
        {
            RemovePropertyConnectionsTo(target.PortOwner, target.Name);
        }
        
        OnConnectionRequest(sourceNode.Name, source.Index, targetNode.Name, target.Index);
    }
    
    public void RemapConnections(ulong from, StringName portName, int oldIdx, int newIdx, PortDirection direction)
    {
        BaseBlueprintGraphNode node = GetBlueprintNode(from) ?? throw new NullReferenceException();
        
        if (direction == PortDirection.In)
        {
            foreach (BaseConnection info in GetConnectionsTo(node, portName))
            {
                BaseBlueprintGraphNode? fromNode = GetBlueprintNode(info.SourceId, info.SourceName);
                BaseBlueprintGraphNode? toNode = GetBlueprintNode(info.TargetId, info.TargetName);
                
                Debug.Assert(fromNode != null);
                Debug.Assert(toNode != null);
                
                DisconnectNode(fromNode.Name, fromNode.GetOutputIdx(info.SourceName), toNode.Name, oldIdx);
                ConnectNode(fromNode.Name, fromNode.GetOutputIdx(info.SourceName), toNode.Name, newIdx);
                fromNode.OnConnectionRemappedFrom(info.SourceName);
                toNode.OnConnectionRemappedFrom(info.TargetName);
            }
        }
        else
        {
            foreach (BaseConnection info in GetConnectionsFrom(node, portName))
            {
                BaseBlueprintGraphNode? fromNode = GetBlueprintNode(info.SourceId, info.SourceName);
                BaseBlueprintGraphNode? toNode = GetBlueprintNode(info.TargetId, info.TargetName);
                
                Debug.Assert(fromNode != null);
                Debug.Assert(toNode != null);
                
                DisconnectNode(fromNode.Name, oldIdx, toNode.Name, toNode.GetOutputIdx(info.TargetName));
                ConnectNode(fromNode.Name, newIdx, toNode.Name, toNode.GetOutputIdx(info.TargetName));
                fromNode.OnConnectionRemappedFrom(info.SourceName);
                toNode.OnConnectionRemappedFrom(info.TargetName);
            }
        }
    }

    public void RemoveConnectionsFrom(uint node, StringName? toPort = null)
    {
        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);
        if (blueprintNode == null)
            return;

        if (toPort != null)
        {
            PortInfo portInfo = blueprintNode.GetOutput(toPort);
            switch (portInfo.Kind)
            {
                case ConnectionKind.Property:
                {
                    RemovePropertyConnectionsFrom(node, toPort);
                } break;
                case ConnectionKind.Event:
                {
                    RemoveEventConnectionsFrom(node, toPort);
                } break;
                case ConnectionKind.None:
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        else
        {
            RemoveEventConnectionsFrom(node);
            RemovePropertyConnectionsFrom(node);
        }
    }

    public void RemovePropertyConnectionsFrom(uint node, StringName? toPort = null)
    {
        Debug.Assert(EditedBlueprint != null);
        if (node == EditedBlueprint.InterfaceEntity.Identifier && toPort == null)
            throw new InvalidOperationException();

        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);
        if (blueprintNode == null)
            return;
        
        if (toPort == null)
        {
            foreach (PropertyConnection connection in EditedBlueprint.GetPropConnectionsFrom(node))
            {
                RemovePropertyConnection(connection);
            }
        }
        else
        {
            foreach (PropertyConnection connection in EditedBlueprint.GetPropConnectionsFrom(node, toPort))
            {
                RemovePropertyConnection(connection);
            }
        }
        
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    public void RemoveEventConnectionsFrom(uint node, StringName? toPort = null)
    {
        Debug.Assert(EditedBlueprint != null);
        if (node == EditedBlueprint.InterfaceEntity.Identifier && toPort == null)
            throw new InvalidOperationException();

        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);
        
        if (blueprintNode == null)
            return;
        
        if (toPort == null)
        {
            foreach (EventConnection connection in EditedBlueprint.GetEventConnectionsFrom(node))
            {
                RemoveEventConnection(connection);
            }
        }
        else
        {
            foreach (EventConnection connection in EditedBlueprint.GetEventConnectionsFrom(node, toPort))
            {
                RemoveEventConnection(connection);
            }
        }
        
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    public void RemoveConnectionsTo(uint node, StringName? toPort = null)
    {
        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);
        if (blueprintNode == null)
            return;

        if (toPort != null)
        {
            PortInfo portInfo = blueprintNode.GetInput(toPort);
            switch (portInfo.Kind)
            {
                case ConnectionKind.Property:
                {
                    RemovePropertyConnectionsTo(node, toPort);
                } break;
                case ConnectionKind.Event:
                {
                    RemoveEventConnectionsTo(node, toPort);
                } break;
                case ConnectionKind.None:
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        else
        {
            RemoveEventConnectionsTo(node, toPort);
            RemovePropertyConnectionsTo(node, toPort);
        }
    }

    public void RemoveEventConnectionsTo(uint node, StringName? toPort = null)
    {
        Debug.Assert(EditedBlueprint != null);
        if (node == EditedBlueprint.InterfaceEntity.Identifier && toPort == null)
            throw new InvalidOperationException();

        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);

        if (blueprintNode == null)
            return;

        if (toPort == null)
        {
            foreach (EventConnection connection in EditedBlueprint.GetEventConnectionsTo(node))
            {
                RemoveEventConnection(connection);
            }
        }
        else
        {
            NativeList<EventConnection> connections = EditedBlueprint.GetEventConnectionsTo(node, blueprintNode.GetInput(toPort).Name);
            foreach (EventConnection connection in connections)
            {
                RemoveEventConnection(connection);
            }
        }
        
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    public void RemovePropertyConnectionsTo(uint node, StringName? toPort = null)
    {
        Debug.Assert(EditedBlueprint != null);
        if (node == EditedBlueprint.InterfaceEntity.Identifier && toPort == null)
            throw new InvalidOperationException();

        BaseBlueprintGraphNode? blueprintNode = GetBlueprintNode(node, toPort);
        
        if (blueprintNode == null)
            return;

        if (toPort == null)
        {
            foreach (PropertyConnection connection in EditedBlueprint.GetPropConnectionsTo(node))
            {
                RemovePropertyConnection(connection);
            }
        }
        else
        {
            PropertyConnection? connection = EditedBlueprint.GetPropConnectionTo(node, blueprintNode.GetInput(toPort).Name);
            if (connection == null)
                return;
            
            RemovePropertyConnection(connection);
        }
        
        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    private void RemovePropertyConnection(PropertyConnection connection)
    {
        BaseBlueprintGraphNode? fromNode = GetBlueprintNode(connection.SourceId, connection.SourceName);
        BaseBlueprintGraphNode? toNode = GetBlueprintNode(connection.TargetId, connection.TargetName);
        
        Debug.Assert(fromNode != null);
        Debug.Assert(toNode != null);
        Debug.Assert(EditedBlueprint != null);
        
        DisconnectNode(fromNode.Name, fromNode.GetOutput(connection.SourceName).Index, toNode.Name, toNode.GetInputIdx(connection.TargetName));
        EditedBlueprint.PropertyConnections = EditedBlueprint.PropertyConnections.Where(c => c != connection).ToArray();
        DetermineEntityFlags(toNode);
        
        fromNode.GetOutput(connection.SourceName).DisconnectFromPort();
        toNode.GetInput(connection.TargetName).DisconnectFromPort();
        fromNode.OnConnectionRemovedFrom(connection.SourceName);
        fromNode.OnConnectionRemovedFrom(connection.TargetName);
    }
    
    private void RemoveEventConnection(EventConnection connection)
    {
        BaseBlueprintGraphNode? fromNode = GetBlueprintNode(connection.SourceId, connection.SourceName);
        BaseBlueprintGraphNode? toNode = GetBlueprintNode(connection.TargetId, connection.TargetName);
        
        Debug.Assert(fromNode != null);
        Debug.Assert(toNode != null);
        Debug.Assert(EditedBlueprint != null);
        
        DisconnectNode(fromNode.Name, fromNode.GetOutput(connection.SourceName).Index, toNode.Name, toNode.GetInputIdx(connection.TargetName));
        EditedBlueprint.EventConnections = EditedBlueprint.EventConnections.Where(c => c != connection).ToArray();
        DetermineEntityFlags(toNode);
        
        fromNode.GetOutput(connection.SourceName).DisconnectFromPort();
        toNode.GetInput(connection.TargetName).DisconnectFromPort();
        fromNode.OnConnectionRemappedFrom(connection.SourceName);
        toNode.OnConnectionRemappedFrom(connection.TargetName);
    }

    #endregion

    #endregion
}
#endif