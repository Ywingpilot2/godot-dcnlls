using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using DCNLLS.Collections;
using DCNLLS.Editor;
using DCNLLS.Levels;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Entities;
using DCNLLS.Logic.Blueprints.Interface;
using DCNLLS.Logic.Blueprints.Transient;
using DCNLLS.Networking;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.Networking.Registry;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints;

/// <summary>
/// <para>
/// An ECS driven push based logic graph. <see cref="EventConnections"/> define paths for generic event pushes, and <see cref="PropertyConnections"/> define paths for updates to properties to propagate.
///
/// Blueprints themselves are also capable of receiving and sending pushes, via <see cref="PushInputEvent"/> and <see cref="PushInputProperty"/>. Outputs are pushed using <see cref="OnOutputEventPushed"/> and <see cref="OnOutputPropertyPushed"/>. This allows for interaction between blueprints and other parts of the engine, and for blueprints themselves to act as entities inside other blueprints via <see cref="DCNLLS.Logic.Blueprints.Entities.Logic.Reference.BlueprintReferenceEntity"/>
///
/// Blueprints also implement networking features via <see cref="NetworkedResource"/> and <see cref="NetworkRegistry"/>. This allows a server side <see cref="BaseEntity"/> can send a property or event push to clients. This system is only active if <see cref="Flags"/> has the Networked flag.
/// Pushes can also navigate across threads, allowing for complex and long paths for pushes which do not impact performance. 
/// </para>
/// </summary>
[GlobalClass]
[Tool]
public partial class Blueprint : NetworkedResource, ILoopActor
{
    [Signal]
    public delegate void OnOutputEventPushedEventHandler(string eventName);
    
    [Signal]
    public delegate void OnOutputPropertyPushedEventHandler(string propertyName, Variant value);
    
    [Export(PropertyHint.Flags, "Networked")] public BlueprintFlags Flags { get; set; }
    [Export] public PropertyConnection[] PropertyConnections { get; set; } = new PropertyConnection[0];
    [Export] public EventConnection[] EventConnections { get; set; } = new EventConnection[0];
    
    [Export] public InterfaceEntity InterfaceEntity { get; set; }
    [Export] public BaseEntity[] Objects { get; set; } = new BaseEntity[0];
    private readonly NativeDictionary<uint, BaseEntity> _entities = new NativeDictionary<uint, BaseEntity>();
    
    private readonly NativeDictionary<(uint, int), EventConnection[]> _fromEventConnections = new NativeDictionary<(uint, int), EventConnection[]>();
    private readonly NativeDictionary<(uint, int), PropertyConnection[]> _fromPropertyConnections = new NativeDictionary<(uint, int), PropertyConnection[]>();
    
    private readonly record struct PropertyUpdateInfo(uint SourceId, string PropertyName, Variant Value);
    private readonly record struct EventUpdateInfo(uint SourceId, string EventName, EventPushInfo PushInfo);
    
    private ImmutableList<PropertyUpdateInfo> _propertyPushes = ImmutableList<PropertyUpdateInfo>.Empty;
    private ImmutableList<PropertyUpdateInfo> _propertyPulls = ImmutableList<PropertyUpdateInfo>.Empty;
    
    private ImmutableList<EventUpdateInfo> _eventPushes = ImmutableList<EventUpdateInfo>.Empty;
    private ImmutableList<EventUpdateInfo> _eventPulls = ImmutableList<EventUpdateInfo>.Empty;
    
    public Node AttachedNode { get; set; }
    public bool HasSetup { get; private set; }
    
#if TOOLS
    [Export] public TransientNodeData TransientData { get; set; }
    [Export] public Array<CommentNodeTransientData> Comments = new Array<CommentNodeTransientData>();
#endif

    public Blueprint()
    {
        InterfaceEntity = new InterfaceEntity();
        InterfaceEntity.Identifier = GD.Randi();
#if TOOLS
        TransientData = new TransientNodeData();
#endif
    }

    /// <summary>
    /// Gets a blueprint ready and attaches it to a <see cref="Node"/>. This method builds the blueprints internal caches, registers it to the network, and sets up itself and entities for updates and processing.
    /// </summary>
    /// <param name="attachTo"></param>
    public void Setup(Node attachTo)
    {
        AttachedNode = attachTo;
        if (Flags.HasFlag(BlueprintFlags.Networked) && !Engine.IsEditorHint())
        {
            NetReg = null;
            NetReg = AttachedNode.GetNodeOrNull<NetworkRegistry>("%NetworkRegistry");
            NetReg.RegisterAsset(this);
        }
        
        void GenerateConnectionCache(uint id)
        {
            foreach (EventConnection eventConnection in GetEventConnectionsFrom(id))
            {
                if (!_fromEventConnections.TryGetValue((id, eventConnection.SourceHash), out EventConnection[]? eventConnections))
                {
                    _fromEventConnections[(id, eventConnection.SourceHash)] = [eventConnection];
                }
                else
                {
                    _fromEventConnections[(id, eventConnection.SourceHash)] = [.. eventConnections, eventConnection];
                }
            }

            foreach (PropertyConnection propConnection in GetPropConnectionsFrom(id))
            {
                if (!_fromPropertyConnections.TryGetValue((id, propConnection.SourceHash), out PropertyConnection[]? propConnections))
                {
                    _fromPropertyConnections[(id, propConnection.SourceHash)] = [propConnection];
                }
                else
                {
                    _fromPropertyConnections[(id, propConnection.SourceHash)] = [.. propConnections, propConnection];
                }
            }
        }

        InterfaceEntity.Setup(this);
        GenerateConnectionCache(InterfaceEntity.Identifier);
        foreach (BaseEntity entity in Objects)
        {
            entity.Setup(this);
            _entities[entity.Identifier] = entity;
            GenerateConnectionCache(entity.Identifier);
        }
        
        _Setup();

        InterfaceEntity.Enter();
        foreach (BaseEntity entity in Objects)
        {
            try
            {
                entity.Enter();
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        _Enter();
        foreach (InterfaceItem interfaceItem in InterfaceEntity.InterfaceItems)
        {
            if (interfaceItem.Kind != ConnectionKind.Property)
                continue;
            
            if (interfaceItem.DefaultValue.VariantType == Variant.Type.Nil)
                continue;
            
            PushInputProperty(interfaceItem.InterfaceName, interfaceItem.DefaultValue);
        }

        InterfaceEntity.Ready();
        foreach (BaseEntity entity in Objects)
        {
            try
            {
                entity.Ready();
            }
            catch (Exception e)
            {
                GD.PushError(e.ToString());
            }
        }

        _Ready();
        HasSetup = true;
        if (!Engine.IsEditorHint())
            GameRoot.RegisterBlueprint(this);
    }

    /// <summary>
    /// This is called after all of this blueprint's entities have been setup
    /// </summary>
    protected virtual void _Setup()
    {
    }

    /// <summary>
    /// This is called after all of this blueprint's entities have entered
    /// </summary>
    protected virtual void _Enter()
    {
    }

    /// <summary>
    /// This is called after all of this blueprint's entities have been readied
    /// </summary>
    protected virtual void _Ready()
    {
    }

    /// <summary>
    /// Performs a frame update for a blueprint
    /// </summary>
    /// <param name="delta"></param>
    public virtual void Process(double delta)
    {
        InterfaceEntity.Process(delta);
        foreach (BaseEntity entity in Objects)
        {
            entity.Process(delta);
        }
    }

    /// <summary>
    /// Runs the blueprint's threaded logic relating to pushes.
    /// </summary>
    public virtual void LogicLoop(double delta)
    {
        foreach (PropertyUpdateInfo propertyPush in _propertyPushes)
        {
            _PushPropertyUpdate(GetRuntimeEntity(propertyPush.SourceId), propertyPush.PropertyName, propertyPush.Value);
        }

        foreach (PropertyUpdateInfo propertyPull in _propertyPulls)
        {
            GetRuntimeEntity(propertyPull.SourceId).OnPropertyUpdate(propertyPull.PropertyName, propertyPull.Value);
        }

        _propertyPushes = ImmutableList<PropertyUpdateInfo>.Empty;
        _propertyPulls = ImmutableList<PropertyUpdateInfo>.Empty;
        
        foreach (EventUpdateInfo eventPush in _eventPushes)
        {
            _PushEvent(GetRuntimeEntity(eventPush.SourceId), eventPush.EventName, eventPush.PushInfo);
        }

        foreach (EventUpdateInfo eventPull in _eventPulls)
        {
            _PushEvent(GetRuntimeEntity(eventPull.SourceId), eventPull.EventName, eventPull.PushInfo);
        }
        
        _eventPushes = ImmutableList<EventUpdateInfo>.Empty;
        _eventPulls = ImmutableList<EventUpdateInfo>.Empty;
        
        InterfaceEntity.LogicProcess(delta);
        foreach (BaseEntity entity in Objects)
        {
            if (!IsInstanceValid(entity))
                continue;

            try
            {
                entity.LogicProcess(delta);
            }
            catch (Exception e)
            {
                GD.PrintErr(e.ToString());
            }
        }
    }

    /// <summary>
    /// Performs a physics update for the blueprint
    /// </summary>
    /// <param name="delta"></param>
    public virtual void PhysicsProcess(double delta)
    {
        InterfaceEntity.PhysicsProcess(delta);
        foreach (BaseEntity entity in Objects)
        {
            entity.PhysicsProcess(delta);
        }
    }

    /// <summary>
    /// Notifies the blueprint of an input event
    /// </summary>
    public void Input(InputEvent inputEvent)
    {
        foreach (BaseEntity entity in Objects)
        {
            entity._Input(inputEvent);
        }
        
        _Input(inputEvent);
    }

    protected virtual void _Input(InputEvent inputEvent)
    {
    }

    /// <summary>
    /// Notifies the blueprint of an input event
    /// </summary>
    public void UnhandledInput(InputEvent inputEvent)
    {
        foreach (BaseEntity entity in Objects)
        {
            entity._UnhandledInput(inputEvent);
        }
        
        _UnhandledInput(inputEvent);
    }

    protected virtual void _UnhandledInput(InputEvent inputEvent)
    {
    }

    protected void SetInputAsHandled()
    {
        AttachedNode.GetViewport().SetInputAsHandled();
    }
    
    /// <summary>
    /// Propagates a notification to all entities in a blueprint
    /// </summary>
    public void PropagateNotification(int notification)
    {
        foreach (BaseEntity entity in _entities.Values)
        {
            entity._Notification(notification);
        }
    }

    /// <summary>
    /// Destroys a blueprint. Should be called after you are done using it(i.e _ExitTree) and before <see cref="GodotObject.Dispose"/>
    /// </summary>
    public virtual void Destroy()
    {
        foreach (BaseEntity entity in Objects.ToArray())
        {
            entity.Destroy();
        }

        if (!Engine.IsEditorHint())
            GameRoot.UnregisterBlueprint(this);
        
        Dispose();
    }

    internal void NetworkAsserts()
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
            return; // TODO: Fix issues accessing multiplayer threaded
        
        Debug.Assert(Multiplayer != null, "Multiplayer != null", "Blueprints with the Networked flag need access to the MultiplayerApi, which involves network registries. See NetworkedResource.");
    }
    
    /// <summary>
    /// A safe way to check if an entity is on the server without needing network flags
    /// </summary>
    /// <returns>True if this is on the server, false if this is not on the server</returns>
    protected bool IsServer()
    {
        return Lobby.LocalPlayerInfo.IsHost;
    }

    internal void PushOutputEvent(string eventName)
    {
        EmitSignalOnOutputEventPushed(eventName);
    }

    internal void PushOutputProperty(string propertyName, Variant value)
    {
        EmitSignalOnOutputPropertyPushed(propertyName, value);
    }

    public void PushInputProperty(string property, Variant value)
    {
        InterfaceEntity.SetInputProperty(property, value);
    }

    public void PushInputPropertyIfChanged(string property, Variant value)
    {
        InterfaceEntity.SetInputPropertyIfChanged(property, value);
    }

    public void PushInputEvent(string eventName)
    {
        PushEvent(InterfaceEntity.Identifier, eventName, new EventPushInfo());
    }

    internal void PushPropertyUpdate(uint identifier, string property)
    {
        BaseEntity source = GetRuntimeEntity(identifier);
        
        Variant value = source.GetPropertyOutput(property);
        PushPropertyUpdate(identifier, property, value);
    }

    internal void PushPropertyUpdate(uint identifier, string property, Variant value)
    {
        BaseEntity source = GetRuntimeEntity(identifier);

        if (source.Flags.HasFlag(EntityFlags.PropertySubthread)
            && OS.GetThreadCallerId() == OS.GetMainThreadId()
            && !Engine.IsEditorHint())
        {
            _propertyPushes = _propertyPushes.Add(new PropertyUpdateInfo(identifier, property, value));
            return;
        }
        
        _PushPropertyUpdate(source, property, value);
    }

    private void _PushPropertyUpdate(BaseEntity source, string property, Variant value)
    {
        if (!_fromPropertyConnections.ContainsKey((source.Identifier, GD.Hash(property))))
            return;
        
        PropertyConnection[] connections = _fromPropertyConnections[(source.Identifier, GD.Hash(property))];
        foreach (PropertyConnection connection in connections)
        {
            BaseEntity target = GetRuntimeEntity(connection.TargetId);
            string profilerMessage = $"{ResourceName}: {source}.{property} -> {target}.{connection.TargetName}";
            
            if (Flags.HasFlag(BlueprintFlags.Networked) && !Engine.IsEditorHint())
            {
                NetworkAsserts();
                Realm realm = connection.Realm;
                if (realm == Realm.ClientAndServer)
                {
                    if (IsServer() && !target.Realm.IsClient())
                        realm = Realm.Server;
                    else
                        realm = Realm.Client;
                }

                switch (realm)
                {
                    case Realm.Client:
                    {
                        PullPropertyUpdate(target, connection.TargetName, value);
                    } break;
                    case Realm.Server:
                    {
                        if (CanNetworkContext(source, target) && target.Flags.HasFlag(EntityFlags.ServerProperty))
                        {
                            Rpc(MethodName.SendPropertyUpdate, target.Identifier, connection.TargetName, value);
                        }
                        else
                        {
                            PullPropertyUpdate(target, connection.TargetName, value);
                        }
                    } break;
                    case Realm.ClientAndServer:
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else
            {
                PullPropertyUpdate(target, connection.TargetName, value);
            }
        }
    }

    private void PullPropertyUpdate(BaseEntity target, string property, Variant value)
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
        {
            if (!target.Flags.HasFlag(EntityFlags.PropertySubthread))
                target.CallDeferred(BaseEntity.MethodName.OnPropertyUpdate, property, value);
            else
                target.OnPropertyUpdate(property, value);
        }
        else
        {
            if (!target.Flags.HasFlag(EntityFlags.PropertySubthread))
                target.OnPropertyUpdate(property, value);
            else
                _propertyPulls = _propertyPulls.Add(new PropertyUpdateInfo(target.Identifier, property, value));
        }
    }

    [Rpc(CallLocal = true)]
    private void SendPropertyUpdate(uint identifier, string property, Variant value)
    {
        BaseEntity target = GetRuntimeEntity(identifier);
        target.OnPropertyUpdate(property, value);
    }

    internal void PushEvent(uint identifier, string eventName, EventPushInfo pushInfo)
    {
        BaseEntity source = GetRuntimeEntity(identifier);
        
        if (source.Flags.HasFlag(EntityFlags.EventSubthread)
            && OS.GetThreadCallerId() == OS.GetMainThreadId()
            && !Engine.IsEditorHint())
        {
            _eventPushes = _eventPushes.Add(new EventUpdateInfo(identifier, eventName, pushInfo));
            return;
        }
        
        _PushEvent(source, eventName, pushInfo);
    }

    private void _PushEvent(BaseEntity source, string eventName, EventPushInfo pushInfo)
    {
        if (!_fromEventConnections.ContainsKey((source.Identifier, GD.Hash(eventName))))
            return;
        
        EventConnection[] connections = _fromEventConnections[(source.Identifier, GD.Hash(eventName))];
        foreach (EventConnection connection in connections)
        {
            BaseEntity target = GetRuntimeEntity(connection.TargetId);
            if (Flags.HasFlag(BlueprintFlags.Networked) && !Engine.IsEditorHint())
            {
                NetworkAsserts();
                Realm realm = connection.Realm;
                if (realm == Realm.ClientAndServer)
                {
                    if (IsServer())
                        realm = Realm.Server;
                    else
                        realm = Realm.Client;
                }
                
                switch (realm)
                {
                    case Realm.Client:
                    {
                        PullEvent(source, eventName, target, connection.TargetName, pushInfo);
                    } break;
                    case Realm.Server when IsServer():
                    {
                        if (CanNetworkContext(source, target) && target.Flags.HasFlag(EntityFlags.ServerEvent))
                        {
                            Rpc(MethodName.SendEvent, target.Identifier, connection.TargetName, pushInfo.Player);
                        }
                        else
                        {
                            PullEvent(source, eventName, target, connection.TargetName, pushInfo);
                        }
                    } break;
                }
            }
            else
            {
                PullEvent(source, eventName, target, connection.TargetName, pushInfo);
            }
        }
    }

    private async void PullEvent(BaseEntity source, string sourceName, BaseEntity target, string eventName, EventPushInfo pushInfo)
    {
        if (OS.GetThreadCallerId() != OS.GetMainThreadId())
        {
            if (!target.Flags.HasFlag(EntityFlags.EventSubthread))
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); // TODO: hacky way of returning us to the main thread
            }
            
            target.OnEventPushed(eventName, EventPushInfo.StackOnto(pushInfo, source, sourceName, target, eventName));
        }
        else
        {
            if (!target.Flags.HasFlag(EntityFlags.EventSubthread))
            {
                target.OnEventPushed(eventName, EventPushInfo.StackOnto(pushInfo, source, sourceName, target, eventName));
            }
            else
            {
                _eventPulls = _eventPulls.Add(new EventUpdateInfo(target.Identifier, eventName, pushInfo));
            }
        }
    }

    [Rpc(CallLocal = true)]
    private void SendEvent(uint identifier, string eventName, uint player)
    {
        BaseEntity target = GetRuntimeEntity(identifier);
        if (target.Flags.HasFlag(EntityFlags.ServerEvent))
            target.OnEventPushed(eventName, new EventPushInfo( [new EventStack("Server.SendEvent", $"{target.GetType().Name}.{eventName}")], player));
    }

    private bool CanNetworkContext(BaseEntity source, BaseEntity target) => Flags.HasFlag(BlueprintFlags.Networked) && source.Realm == Realm.Server && target.Realm == Realm.Client && IsServer();

    internal NativeList<EventConnection> GetEventConnectionsFrom(uint identifier, string? eventName = null)
    {
        NativeList<EventConnection> connections = new NativeList<EventConnection>();
        
        foreach (EventConnection connection in EventConnections)
        {
            if (connection.SourceId == identifier && (eventName == null || connection.SourceName == eventName))
                connections.Add(connection);
        }
        
        return connections;
    }
    
    internal NativeList<EventConnection> GetEventConnectionsTo(uint identifier, string? eventName = null)
    {
        NativeList<EventConnection> connections = new NativeList<EventConnection>();
        
        foreach (EventConnection connection in EventConnections)
        {
            if (connection.TargetId == identifier && (eventName == null || connection.TargetName == eventName))
                connections.Add(connection);
        }
        
        return connections;
    }

    internal NativeList<PropertyConnection> GetPropConnectionsFrom(uint identifier, string? property = null)
    {
        NativeList<PropertyConnection> connections = new NativeList<PropertyConnection>();
        foreach (PropertyConnection connection in PropertyConnections)
        {
            if (connection.SourceId == identifier && (property == null || connection.SourceName == property))
                connections.Add(connection);
        }
        
        return connections;
    }

    public NativeList<PropertyConnection> GetPropConnectionsTo(uint identifier)
    {
        NativeList<PropertyConnection> connections = new NativeList<PropertyConnection>();
        foreach (PropertyConnection connection in PropertyConnections)
        {
            if (connection.TargetId == identifier)
                connections.Add(connection);
        }
        
        return connections;
    }

    public PropertyConnection? GetPropConnectionTo(uint identifier, string property)
    {
        foreach (PropertyConnection connection in PropertyConnections)
        {
            if (connection.TargetId == identifier && connection.TargetName == property)
                return connection;
        }
        
        return null;
    }

    public NativeList<BaseConnection> GetConnectionsFor(uint identifier)
    {
        NativeList<BaseConnection> connections = new NativeList<BaseConnection>();
        connections.AddRange(GetEventConnectionsFrom(identifier));
        connections.AddRange(GetEventConnectionsTo(identifier));
        connections.AddRange(GetPropConnectionsFrom(identifier));
        connections.AddRange(GetPropConnectionsTo(identifier));
        return connections;
    }

    public PropertyConnection? GetPropConnection(uint source, string output, uint target, string input)
    {
        foreach (PropertyConnection connection in PropertyConnections)
        {
            if (connection.SourceId == source && connection.TargetId == target && connection.SourceName == output && connection.TargetName == input)
                return connection;
        }

        return null;
    }
    
    public EventConnection? GetEventConnection(uint source, string output, uint target, string input)
    {
        foreach (EventConnection connection in EventConnections)
        {
            if (connection.SourceId == source && connection.TargetId == target && connection.SourceName == output && connection.TargetName == input)
                return connection;
        }

        return null;
    }
    
    internal BaseEntity GetRuntimeEntity(uint identifier)
    {
        if (InterfaceEntity.Identifier == identifier)
            return InterfaceEntity;
        
        return _entities[identifier];
    }

#if TOOLS
    public BaseEntity GetEditorEntity(uint identifier)
    {
        if (InterfaceEntity.Identifier == identifier)
            return InterfaceEntity;
        
        foreach (BaseEntity entity in Objects)
        {
            if (entity.Identifier == identifier)
                return entity;
        }

        throw new KeyNotFoundException();
    }
#endif

    public override void _SetupLocalToScene()
    {
        AttachedNode = null;
    }
}