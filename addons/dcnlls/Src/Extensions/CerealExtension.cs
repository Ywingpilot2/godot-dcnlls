using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using DCNLLS.IO;
using DCNLLS.IO.Attributes;
using DCNLLS.Networking;
using Godot;
using Godot.Collections;

namespace DCNLLS.Extensions;

public static class CerealExtension
{
    public static void Save(this IConfigSerializable cerealRoot, BinaryConfig config)
    {
        cerealRoot._Save(config);
        
        Type type = cerealRoot.GetType();
        if (cerealRoot is not GodotObject obj)
        {
            throw new InvalidCastException("Cannot cast object to GodotObject");
        }

        foreach (FieldInfo field in type.GetRuntimeFields())
        {
            if (field.GetCustomAttribute<SerializedAttribute>() != null)
            {
                // If the cfg already has the value we skip to avoid overwriting any special setup _Save might have
                if (config.HasValue(field.Name))
                    continue;
                
                if (field.FieldType.GetInterface(nameof(IConfigSerializable)) != null)
                {
                    IConfigSerializable? cereal = obj.Get(field.Name).AsGodotObject() as IConfigSerializable;
                    Debug.Assert(cereal != null, "cereal != null");
                    
                    cereal.Save(config.AddConfig(field.Name));
                }
                else
                    config.AddValue(field.Name, obj.Get(field.Name));
            }
        }
    }

    public static void Load(this IConfigSerializable cerealRoot, BinaryConfig config)
    {
        cerealRoot._Load(config);

        if (cerealRoot is not GodotObject obj)
        {
            throw new InvalidCastException("Cannot cast object to GodotObject");
        }

        foreach (BinaryConfigValue configValue in config.GetValues())
        {
            if (obj.Get(configValue.Name).VariantType == Variant.Type.Nil)
                continue;

            if (obj.Get(configValue.Name).VariantType == Variant.Type.Object)
            {
                GD.PrintErr($"Values must not be stored as objects: {cerealRoot.GetType().Name}/{configValue.Name}");
            }
            
            obj.Set(configValue.Name, configValue.Value);
        }

        foreach (BinaryConfig cerealFig in config.GetConfigs())
        {
            if (cerealFig.Name == "SaveComponent")
            {
                
            }
            else
            {
                IConfigSerializable? cereal = obj.Get(cerealFig.Name).AsGodotObject() as IConfigSerializable;
                if (cereal == null)
                {
                    GD.PrintErr($"{cerealFig.Name} does not inherit from IConfigSerializable or does not exist in {cerealRoot.GetType().Name}");
                    continue;
                }
            
                cereal.Load(cerealFig);
            }
        }
    }

    public static Dictionary Serialize(this INetSerializable serializable, INetSerializable? deltaBase = null)
    {
        Dictionary dictionary = serializable.NetworkSerialize();
        if (serializable is not GodotObject obj)
        {
            return dictionary;
        }
        
        Type type = serializable.GetType();

        foreach (FieldInfo field in GetSerializedFields(serializable))
        {
            // If the cfg already has the value we skip to avoid overwriting any special setup _Save might have
            if (dictionary.ContainsKey(field.Name))
                continue;
                
            if (field.FieldType.GetInterface(nameof(IConfigSerializable)) != null)
            {
                GD.PushWarning("Cannot serialize nested fields");
            }
            else
            {
                Variant value = obj.Get(field.Name);

                // checks to see if this is just the previous value
                if (deltaBase is GodotObject deltaGobject)
                {
                    if (Equals(value.Obj, deltaGobject.Get(field.Name).Obj))
                        continue;
                }
                    
                dictionary.Add(GD.Hash(field.Name), value);
            }
        }
        
        return dictionary;
    }

    public static void Deserialize(this INetSerializable serializable, Dictionary dictionary)
    {
        if (serializable is not GodotObject obj)
        {
            serializable.NetworkDeserialize(dictionary);
            return;
        }

        foreach (FieldInfo field in GetSerializedFields(serializable))
        {
            if (!dictionary.ContainsKey(GD.Hash(field.Name)))
                continue;
            
            obj.Set(field.Name, dictionary[GD.Hash(field.Name)]);
        }
        
        serializable.NetworkDeserialize(dictionary);
    }

    private static IEnumerable<FieldInfo> GetSerializedFields(object obj)
    {
        foreach (FieldInfo field in obj.GetType().GetFields())
        {
            if (field.GetCustomAttribute<SerializedAttribute>() != null)
                yield return field;
        }
    }

    public static byte[] Serialize(this IBinarySerializable serializable)
    {
        using MemoryStream stream = new MemoryStream();
        using BinaryWriter writer = new BinaryWriter(stream);
        serializable.Serialize(writer);

        foreach (FieldInfo fieldInfo in GetSerializedFields(serializable))
        {
            object? value = fieldInfo.GetValue(serializable);
            
            writer.Write(value != null);
            if (value != null)
            {
                writer.WriteObject(value);
            }
        }

        return stream.ToArray();
    }

    public static void Deserialize(this IBinarySerializable serializable, byte[] cereal)
    {
        using MemoryStream stream = new MemoryStream(cereal);
        using BinaryReader reader = new BinaryReader(stream);
        Deserialize(serializable, reader);
    }

    public static void Deserialize(this IBinarySerializable serializable, BinaryReader reader)
    {
        serializable.Deserialize(reader);

        foreach (FieldInfo fieldInfo in GetSerializedFields(serializable))
        {
            bool hasValue = reader.ReadBoolean();
            if (!hasValue)
                continue;

            Type type = fieldInfo.FieldType;

            object? value = type.Name switch
            {
                "String" => reader.ReadString(),
                "Char" => reader.ReadChar(),
                "Boolean" => reader.ReadBoolean(),
                "Byte" => reader.ReadByte(),
                "Int16" => reader.ReadInt16(),
                "Int32" => reader.ReadInt32(),
                "Int64" => reader.ReadInt64(),
                "SByte" => reader.ReadSByte(),
                "UInt16" => reader.ReadUInt16(),
                "UInt32" => reader.ReadUInt32(),
                "UInt64" => reader.ReadUInt64(),
                "Half" => reader.ReadHalf(),
                "Single" => reader.ReadSingle(),
                "Double" => reader.ReadDouble(),
                _ => null
            };

            fieldInfo.SetValue(serializable, value);
        }
    }
}