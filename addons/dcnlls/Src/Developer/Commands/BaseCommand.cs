using Godot;
using Godot.Collections;

namespace DCNLLS.Developer.Commands;

/// <summary>
/// Base implementation for a command which is executed by <see cref="DeveloperConsole"/>
/// </summary>
public abstract partial class BaseCommand : GodotObject
{
    /// <summary>
    /// The name of the command, this is what will be typed out by and displayed to the user.
    /// </summary>
    public abstract StringName Name { get; set; }
    
    /// <summary>
    /// The owner of this command. If the owner is disposed, the command is automatically disposed as well.
    /// </summary>
    public GodotObject? Owner { get; set; }
    
    /// <summary>
    /// Called when the user invokes the command. Args are the arguments passed through by the user converted from strings into their literal values.
    /// </summary>
    ///
    /// <seealso cref="GetReturnValue"/>
    /// <seealso cref="GetArgumentTypes"/>
    /// <seealso cref="GetArgumentNames"/>
    /// <seealso cref="GetRequiredArgumentCount"/>
    public abstract void Trigger(Array<Variant> args);
    
    /// <summary>
    /// The value this command returns after it is called.
    /// </summary>
    /// <param name="args">The args used to invoke the command, same as the args passed to <see cref="Trigger"/></param>
    /// <returns>The value the developer console should get from triggering this command.</returns>
    /// <remarks>This is called after <see cref="Trigger"/></remarks>
    ///
    /// <seealso cref="Trigger"/>
    public abstract Variant GetReturnValue(Array<Variant> args);
    
    /// <summary>
    /// This is called by the developer console to determine what to display for the arguments this command has.
    /// </summary>
    /// <returns>An array of the names of the types associated with the <see cref="GetArgumentNames"/>.</returns>
    /// <seealso cref="GetArgumentNames"/>
    public abstract Array<string> GetArgumentTypes();
    
    /// <summary>
    /// This is called by the developer console to determine what to display for the arguments this command has.
    /// </summary>
    /// <returns>An array of the names of the arguments used to invoke this command</returns>
    /// <seealso cref="GetArgumentTypes"/>
    public abstract Array<string> GetArgumentNames();
    
    /// <summary>
    /// Informs the developer console of how many of the arguments in the command are required for the user to specify.
    /// Implementing this allows and is required for arguments past this index to be marked as optional.
    /// </summary>
    public abstract int GetRequiredArgumentCount();

    /// <summary>
    /// Called before the Developer console frees this commands memory.
    /// </summary>
    public virtual void Cleanup()
    {
        Owner = null;
    }

    public override string ToString()
    {
        string name = Name + " ";
        foreach (string argument in GetArgumentTypes())
        {
            name += $"<{argument}> ";
        }
        
        return name;
    }
}