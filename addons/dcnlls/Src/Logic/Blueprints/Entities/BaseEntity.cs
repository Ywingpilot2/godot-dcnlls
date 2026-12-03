using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using DCNLLS.Collections;
using DCNLLS.Logic.Blueprints.Connections;
using DCNLLS.Logic.Blueprints.Transient;
using DCNLLS.Networking;
using DCNLLS.Networking.LobbyManagement;
using DCNLLS.Networking.Registry;
using DCNLLS.TypeDB;
using Godot;
using Godot.Collections;

namespace DCNLLS.Logic.Blueprints.Entities;

/// <summary>
/// The base implementation for an entity which lives inside a <see cref="Blueprint"/>.
/// Think of entities as components of a Blueprint, which can push and receive updates between other entities and the blueprint itself.
/// </summary>
[GlobalClass]
[Tool]
public partial class BaseEntity : NetworkedResource
{
    private Realm _realm;

    /// <summary>
    /// Where this entity lives in the network
    /// </summary>
    [Export]
    public virtual Realm Realm
    {
        get => _realm;
        set
        {
            _realm = value;
            EmitChanged();
        }
    }

    /// <summary>
    /// Flags set by the Editor for what kinds of pushes this entity can receive.
    /// </summary>
    [Export] public EntityFlags Flags { get; set; }
    
    /// <summary>
    /// The blueprint which this entity lives in 
    /// </summary>
    public Blueprint? Blueprint { get; internal set; }
    /// <summary>
    /// The node this entity's <see cref="Blueprint"/> is attached to
    /// </summary>
    public Node AttachedNode => Blueprint.AttachedNode;
#if TOOLS
    [Export] public TransientNodeData TransientData { get; set; }
#endif
    
    /// <summary>
    /// Whether this entity's internal setup functions have finished
    /// </summary>
    public bool IsSetup { get; private set; }
    
    /// <summary>
    /// Whether this entity has had <see cref="Enter"/> called by the blueprint. It is only after an entity has entered that it can call <see cref="PushEvent"/> or <see cref="PushPropertyUpdate"/>
    /// </summary>
    public bool HasEntered { get; private set; }
    
    /// <summary>
    /// Whether this entity has had <see cref="Ready"/> called by the blueprint.
    /// </summary>
    public bool IsReady { get; private set; }
    
    [ThreadStatic] private static bool _calledFromConnection;
    [ThreadStatic] private static EventPushInfo _eventPushInfo;

    /// <summary>
    /// If true, this property setter or method is being called from a <see cref="OnPropertyUpdate"/>.
    /// This can be used to define custom behavior for when something is set directly through code or by a property/event connection.
    ///
    /// <example>
    /// <code>
    /// public float Rotation
    /// {
    ///     get;
    ///     set
    ///     {
    ///         if (<see cref="IsCalledFromConnection"/>())
    ///         {
    ///             field = value // The value is from a connection, meaning it is in Radians
    ///         }
    ///         else
    ///         {
    ///             field = Mathf.DegToRad(value) // The value used was probably from the editor, meaning it is in Degrees
    ///         }
    ///     }
    /// }
    /// </code>
    /// </example>
    /// </summary>
    protected static bool IsCalledFromConnection() => _calledFromConnection;
    
    /// <summary>
    /// Gets the <see cref="EventPushInfo"/> that was last received on the current thread
    /// </summary>
    /// <returns>The <see cref="EventPushInfo"/> that was most recently received on the current thread. If this is a function that is an event input, this will be the <see cref="EventPushInfo"/> for the associated input.</returns>
    protected static EventPushInfo GetPushInfo() => _eventPushInfo;
    
    // We store a bool alongside the delegate to indicate whether the input needs the EventPushInfo to be provided
    private readonly NativeDictionary<string, (Delegate, bool)> _cachedEventInputDelegates = new NativeDictionary<string, (Delegate, bool)>();
    private readonly DatabaseType _databaseType;

    public BaseEntity()
    {
#if TOOLS
        TransientData = new TransientNodeData();
#endif
        
        _databaseType = TypeDatabase.DatabaseTypeFromSystem(GetType());
        foreach (DatabaseMethod method in _databaseType.GetAllMethods())
        {
            if (method.GetAttribute<EventInputAttribute>() == null)
                continue;
            
            _cachedEventInputDelegates[method.Name] = (method.CreateDelegate(this), method.ParameterTypes.Length == 1);
        }
    }

    internal void Setup(Blueprint blueprint)
    {
        Blueprint = blueprint;
        if (Blueprint.Flags.HasFlag(BlueprintFlags.Networked))
        {
            NetReg = AttachedNode.GetNodeOrNull<NetworkRegistry>("%NetworkRegistry");
            NetReg?.RegisterAsset(this);
        }

        IsSetup = true;
    }

    internal void Enter()
    {
        try
        {
            _Enter();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        
        HasEntered = true;
    }

    /// <summary>
    /// This is called before <see cref="Ready"/> and before events and properties are allowed to be pushed, but after the blueprint has been setup.
    /// </summary>
    public virtual void _Enter()
    {
        
    }

    internal void Ready()
    {
        try
        {
            _Ready();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        
        IsReady = true;
    }

    /// <summary>
    /// This is called after the blueprint is set up and when events and properties are ready to be pushed.
    /// </summary>
    public virtual void _Ready()
    {
    }
    
    internal void Process(double delta)
    {
        _Process(delta);
    }

    /// <summary>
    /// Frame process
    /// </summary>
    protected virtual void _Process(double delta)
    {
    }

    internal void PhysicsProcess(double delta)
    {
        _PhysicsProcess(delta);
    }

    /// <summary>
    /// Fixed process
    /// </summary>
    protected virtual void _PhysicsProcess(double delta)
    {
    }

    internal void LogicProcess(double delta)
    {
        _LogicProcess(delta);   
    }

    /// <summary>
    /// Blueprint thread process
    /// </summary>
    protected virtual void _LogicProcess(double delta)
    {
    }

    public virtual void _Input(InputEvent inputEvent)
    {
    }

    public virtual void _UnhandledInput(InputEvent inputEvent)
    {
    }

    internal void Destroy()
    {
        try
        {
            _Destroy();
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
        }
        
        Dispose();
    }

    /// <summary>
    /// Called when the <see cref="Blueprint"/> is no longer in use, before <see cref="GodotObject.Dispose"/>. Used to clean up any references to or from this entity.
    /// </summary>
    protected virtual void _Destroy()
    {
    }

    protected void ThrowIfNotEntered()
    {
        if (!HasEntered)
            throw new InvalidOperationException("Cannot push if the entity has not entered");
    }

    /// <summary>
    /// Sets a property and pushes its new value
    /// </summary>
    protected void SetPropertyWithUpdate(StringName property, Variant value)
    {
        ThrowIfNotEntered();
        
        Set(property, value);
        Blueprint.PushPropertyUpdate(Identifier, property, value);
    }

    /// <summary>
    /// Sends a push from the specified property output
    /// </summary>
    protected void PushPropertyUpdate(StringName property)
    {
        ThrowIfNotEntered();
        
        if (!IsInstanceValid(this))
            return;
        
        Blueprint.PushPropertyUpdate(Identifier, property);
    }

    /// <summary>
    /// Sends a push from the specified property output
    /// </summary>
    protected void PushPropertyUpdate(StringName property, Variant value)
    {
        ThrowIfNotEntered();
        
        Blueprint.PushPropertyUpdate(Identifier, property, value);
    }

    /// <summary>
    /// Pushes the requested property outputs
    /// </summary>
    protected void PushPropertyUpdates(StringName[] updates)
    {
        ThrowIfNotEntered();
        
        foreach (StringName update in updates)
        {
            PushPropertyUpdate(update);
        }
    }

    /// <summary>
    /// Sends a push from the specified property output if its value has changed
    /// </summary>
    protected void PushIfChanged(StringName property, Variant value)
    {
        ThrowIfNotEntered();
        
        if (!IsInstanceValid(this))
            return;
        
        if (Equals(value.Obj, Get(property).Obj))
            return;
        
        Set(property, value);
        PushPropertyUpdate(property, value);
    }

    /// <summary>
    /// Pushes all property outputs
    /// </summary>
    protected void PushAllUpdates()
    {
        ThrowIfNotEntered();
        
        if (!IsInstanceValid(this))
            return;
        
        foreach (StringName output in GetPropertyOutputs())
        {
            PushPropertyUpdate(output);
        }
    }

    /// <summary>
    /// Pushes an event
    /// </summary>
    /// <param name="eventName">The name of the event to output</param>
    /// <param name="pushInfo">If left untouched, uses the last received <see cref="EventPushInfo"/>. If the event you are about to push is not associated with an input, you should create a new <see cref="EventPushInfo"/>.</param>
    protected void PushEvent(string eventName, EventPushInfo? pushInfo = null)
    {
        ThrowIfNotEntered();
        
        if (!IsInstanceValid(this))
            return;

        Debug.Assert(Blueprint != null, nameof(Blueprint) + " != null");

        EventPushInfo info = _eventPushInfo;
        if (pushInfo.HasValue)
            info = pushInfo.Value;
        
        Blueprint.PushEvent(Identifier, eventName, info);
    }

    /// <summary>
    /// This helps determine if it is valid for this entity to call <see cref="PushEvent"/> or <see cref="PushPropertyUpdate"/>
    /// </summary>
    /// <returns>True if you can push generic(tied to entity's Realm) events and properties, false if you can't</returns>
    protected bool ValidPushContext()
    {
        if (!HasEntered)
            return false;
        
        return Multiplayer == null || Realm.IsClient() || Multiplayer.IsServer();
    }
    
    /// <returns>True if you are not currently in the main thread</returns>
    protected static bool IsInSubthread()
    {
        return OS.GetMainThreadId() != OS.GetThreadCallerId();
    }

    /// <summary>
    /// A safe way to check if an entity is on the server without needing network flags or to be on the main thread
    /// </summary>
    /// <returns>True if this is on the server, false if this is not on the server</returns>
    protected bool IsServer()
    {
        return Lobby.LocalPlayerInfo.IsHost;
    }

#if TOOLS
    public virtual string GetSubHeader() => "";
    
    public virtual Realm GetPropInputRealm(StringName name) => Realm;
    public virtual Realm GetPropOutputRealm(StringName name) => Realm;
    public virtual Realm GetEventInputRealm(StringName name) => Realm;
    public virtual Realm GetEventOutputRealm(StringName name) => Realm;
#endif

    /// <summary>
    /// Returns an array of property inputs this entity has
    /// </summary>
    public virtual Array<StringName> GetPropertyInputs()
    {
        Array<StringName> inputNames = new Array<StringName>();

        foreach (DatabaseValue value in _databaseType.GetAllValues())
        {
            if (value.GetAttribute<InputPropertyAttribute>() != null)
                inputNames.Add(value.Name);
        }
        
        return inputNames;
    }

    /// <summary>
    /// Returns an array of property outputs this entity has
    /// </summary>
    public virtual Array<StringName> GetPropertyOutputs()
    {
        Array<StringName> outputNames = new Array<StringName>();
        
        foreach (DatabaseValue value in _databaseType.GetAllValues())
        {
            if (value.GetAttribute<OutputPropertyAttribute>() != null)
                outputNames.Add(value.Name);
        }
        
        return outputNames;
    }

    /// <summary>
    /// Returns the current output of a property
    /// </summary>
    /// <param name="property"></param>
    [Obsolete("We should make it to where you are always required to specify a value when pushing a property update")]
    public virtual Variant GetPropertyOutput(StringName property)
    {
        // TODO: Use TypeDB
        // Using the TypeDB would allow use to use non variant types
        return Get(property);
    }

    /// <summary>
    /// Gets the assembly qualified name of the type of the output for the editor to display, optional.
    /// </summary>
    public virtual string GetPropertyOutputType(StringName property)
    {
        // TODO: Use TypeDB
        // Using the TypeDB would allow use to use non variant types
        foreach (FieldInfo field in GetType().GetFields().Where(info => info.GetCustomAttribute<OutputPropertyAttribute>() != null))
        {
            if (field.Name == property)
            {
                if (field.FieldType.AssemblyQualifiedName.Contains("Godot.Variant"))
                {
                    return "";
                }
                else
                {
                    return field.FieldType.AssemblyQualifiedName!;
                }
            }
        }
        
        return "";
    }
    
    /// <summary>
    /// Gets the assembly qualified name of the type of the input for the editor to display, optional.
    /// </summary>
    public virtual string GetPropertyInputType(StringName property)
    {
        // TODO: Use TypeDB
        // Using the TypeDB would allow use to use non variant types
        foreach (FieldInfo field in GetType().GetFields().Where(info => info.GetCustomAttribute<InputPropertyAttribute>() != null))
        {
            if (field.Name == property)
            {
                if (field.FieldType.AssemblyQualifiedName.Contains("Godot.Variant"))
                {
                    return "";
                }
                else
                {
                    return field.FieldType.AssemblyQualifiedName!;
                }
            }
        }
        
        return "";
    }

    /// <summary>
    /// Gets an array of this entities input events for the editor
    /// </summary>
    public virtual Array<StringName> GetInputEvents()
    {
        Array<StringName> inputEvents = new Array<StringName>();
        foreach (string key in _cachedEventInputDelegates.Keys)
        {
            inputEvents.Add(key);
        }
        
        return inputEvents;
    }

    /// <summary>
    /// Gets an array of this entities output events for the editor
    /// </summary>
    public virtual Array<StringName> GetOutputEvents()
    {
        return new Array<StringName>();
    }

    public void OnPropertyUpdate(string property, Variant value)
    {
        _OnPropertyUpdate(property, value);
    }

    /// <summary>
    /// Called when a property update has been pushed to this entity. 
    /// </summary>
    /// <param name="property">The name of the input being pushed to</param>
    /// <param name="value">The value associated with the push</param>
    protected virtual void _OnPropertyUpdate(string property, Variant value)
    {
        DatabaseValue? dbValue = _databaseType.GetInheritedValue(property);
        
        _calledFromConnection = true;
        try
        {
            Set(property, value);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        _calledFromConnection = false;
        
        if (dbValue?.GetAttribute<OutputPropertyAttribute>() != null)
            PushPropertyUpdate(property);
    }

    public void OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        _eventPushInfo = pushInfo;
        _OnEventPushed(eventName, pushInfo);
    }

    /// <summary>
    /// Called when an event has been pushed to this entity.
    /// </summary>
    /// <param name="eventName">The name of the input the event is being pushed to.</param>
    /// <param name="pushInfo">Info about the event push</param>
    public virtual void _OnEventPushed(string eventName, EventPushInfo pushInfo)
    {
        if (_cachedEventInputDelegates.TryGetValue(eventName, out (Delegate, bool) deleType))
        {
            _calledFromConnection = true;
            if (deleType.Item2)
                deleType.Item1.DynamicInvoke(pushInfo);
            else
                deleType.Item1.DynamicInvoke();
            
            _calledFromConnection = false;
        }
    }

    public override void _SetupLocalToScene()
    {
        // We handle the registering of these assets in BaseEntity.Setup()
    }

    public override string ToString()
    {
        return $"{GetType().Name} ({Identifier})";
    }
}