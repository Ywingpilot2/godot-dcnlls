using System;
using System.IO;
using Godot;

namespace DCNLLS.Extensions;

public static class IoExtensions
{
    public static void WriteObject(this BinaryWriter writer, object value)
    {
        switch (value)
        {
            case string str:
            {
                writer.Write(str);
            } break;
            case char c:
            {
                writer.Write(c);
            } break;
            case bool bo:
            {
                writer.Write(bo);
            } break;
            case byte b:
            {
                writer.Write(b);
            } break;
            case short s:
            {
                writer.Write(s);
            } break;
            case int i:
            {
                writer.Write(i);
            } break;
            case long l:
            {
                writer.Write(l);
            } break;
            case sbyte sb:
            {
                writer.Write(sb);
            } break;
            case ushort us:
            {
                writer.Write(us);
            } break;
            case uint ui:
            {
                writer.Write(ui);
            } break;
            case ulong ul:
            {
                writer.Write(ul);
            } break;
            case Half h:
            {
                writer.Write(h);
            } break;
            case float f:
            {
                writer.Write(f);
            } break;
            case double d:
            {
                writer.Write(d);
            } break;
            default:
            {
                if (value != null)
                    throw new ArgumentException($"param value({value.GetType().Name}) was not a supported type for writing", nameof(value));
                else
                    throw new ArgumentException("param value was null", nameof(value));
            }
        }
    }

    public static void Write(this BinaryWriter writer, Vector3 vector3)
    {
        writer.Write(vector3.X);
        writer.Write(vector3.Y);
        writer.Write(vector3.Z);
    }

    public static void WriteHalf(this BinaryWriter writer, Vector3 vector3)
    {
        writer.Write((Half)vector3.X);
        writer.Write((Half)vector3.Y);
        writer.Write((Half)vector3.Z);
    }

    public static Vector3 ReadVector3(this BinaryReader reader)
    {
        return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }

    public static Vector3 ReadVector3Half(this BinaryReader reader)
    {
        return new Vector3((float)reader.ReadHalf(), (float)reader.ReadHalf(), (float)reader.ReadHalf());
    }
}