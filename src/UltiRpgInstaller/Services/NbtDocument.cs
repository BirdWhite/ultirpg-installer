using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace UltiRpgInstaller.Services;

public enum NbtTagType : byte
{
    End = 0,
    Byte = 1,
    Short = 2,
    Int = 3,
    Long = 4,
    Float = 5,
    Double = 6,
    ByteArray = 7,
    String = 8,
    List = 9,
    Compound = 10,
    IntArray = 11,
    LongArray = 12
}

public abstract class NbtTag
{
    public abstract NbtTagType TagType { get; }
}

public sealed class NbtScalarTag<T>(NbtTagType tagType, T value) : NbtTag
{
    public override NbtTagType TagType => tagType;
    public T Value { get; set; } = value;
}

public sealed class NbtListTag(NbtTagType elementType) : NbtTag
{
    public override NbtTagType TagType => NbtTagType.List;
    public NbtTagType ElementType { get; set; } = elementType;
    public List<NbtTag> Items { get; } = [];
}

public sealed class NbtCompoundTag : NbtTag
{
    public override NbtTagType TagType => NbtTagType.Compound;
    public List<KeyValuePair<string, NbtTag>> Entries { get; } = [];

    public string? GetString(string name)
    {
        foreach (KeyValuePair<string, NbtTag> kvp in Entries)
        {
            if (string.Equals(kvp.Key, name, StringComparison.Ordinal) &&
                kvp.Value is NbtScalarTag<string> strTag)
            {
                return strTag.Value;
            }
        }

        return null;
    }

    public NbtListTag? GetList(string name)
    {
        foreach (KeyValuePair<string, NbtTag> kvp in Entries)
        {
            if (string.Equals(kvp.Key, name, StringComparison.Ordinal) &&
                kvp.Value is NbtListTag listTag)
            {
                return listTag;
            }
        }

        return null;
    }

    public void Set(string name, NbtTag tag)
    {
        for (int i = 0; i < Entries.Count; i++)
        {
            if (string.Equals(Entries[i].Key, name, StringComparison.Ordinal))
            {
                Entries[i] = new KeyValuePair<string, NbtTag>(name, tag);
                return;
            }
        }

        Entries.Add(new KeyValuePair<string, NbtTag>(name, tag));
    }
}

/// <summary>
/// Uncompressed Big-Endian NBT reader/writer for Minecraft Java Edition files such as servers.dat.
/// </summary>
public static class NbtDocument
{
    public static (string RootName, NbtCompoundTag Root) ReadUncompressed(byte[] data)
    {
        using var ms = new MemoryStream(data, writable: false);
        NbtTagType rootType = (NbtTagType)ReadByte(ms);
        if (rootType != NbtTagType.Compound)
        {
            throw new InvalidDataException($"Root NBT tag must be Compound, found {rootType}.");
        }

        string rootName = ReadString(ms);
        NbtCompoundTag root = ReadCompoundPayload(ms);
        return (rootName, root);
    }

    public static byte[] WriteUncompressed(string rootName, NbtCompoundTag root)
    {
        using var ms = new MemoryStream();
        ms.WriteByte((byte)NbtTagType.Compound);
        WriteString(ms, rootName);
        WriteCompoundPayload(ms, root);
        return ms.ToArray();
    }

    private static NbtTag ReadPayload(Stream s, NbtTagType type) => type switch
    {
        NbtTagType.Byte => new NbtScalarTag<sbyte>(type, unchecked((sbyte)ReadByte(s))),
        NbtTagType.Short => new NbtScalarTag<short>(type, ReadInt16(s)),
        NbtTagType.Int => new NbtScalarTag<int>(type, ReadInt32(s)),
        NbtTagType.Long => new NbtScalarTag<long>(type, ReadInt64(s)),
        NbtTagType.Float => new NbtScalarTag<float>(type, ReadSingle(s)),
        NbtTagType.Double => new NbtScalarTag<double>(type, ReadDouble(s)),
        NbtTagType.ByteArray => ReadByteArray(s),
        NbtTagType.String => new NbtScalarTag<string>(type, ReadString(s)),
        NbtTagType.List => ReadListPayload(s),
        NbtTagType.Compound => ReadCompoundPayload(s),
        NbtTagType.IntArray => ReadIntArray(s),
        NbtTagType.LongArray => ReadLongArray(s),
        _ => throw new InvalidDataException($"Unsupported NBT tag type: {type}")
    };

    private static NbtCompoundTag ReadCompoundPayload(Stream s)
    {
        var compound = new NbtCompoundTag();
        while (true)
        {
            NbtTagType tagType = (NbtTagType)ReadByte(s);
            if (tagType == NbtTagType.End)
            {
                break;
            }

            string name = ReadString(s);
            NbtTag payload = ReadPayload(s, tagType);
            compound.Entries.Add(new KeyValuePair<string, NbtTag>(name, payload));
        }

        return compound;
    }

    private static NbtListTag ReadListPayload(Stream s)
    {
        NbtTagType elementType = (NbtTagType)ReadByte(s);
        int length = ReadInt32(s);
        if (length < 0)
        {
            throw new InvalidDataException($"Invalid negative NBT list length: {length}");
        }

        var list = new NbtListTag(elementType);
        for (int i = 0; i < length; i++)
        {
            list.Items.Add(ReadPayload(s, elementType));
        }

        return list;
    }

    private static NbtScalarTag<byte[]> ReadByteArray(Stream s)
    {
        int len = ReadInt32(s);
        byte[] bytes = new byte[len];
        ReadExact(s, bytes);
        return new NbtScalarTag<byte[]>(NbtTagType.ByteArray, bytes);
    }

    private static NbtScalarTag<int[]> ReadIntArray(Stream s)
    {
        int len = ReadInt32(s);
        int[] values = new int[len];
        for (int i = 0; i < len; i++)
        {
            values[i] = ReadInt32(s);
        }

        return new NbtScalarTag<int[]>(NbtTagType.IntArray, values);
    }

    private static NbtScalarTag<long[]> ReadLongArray(Stream s)
    {
        int len = ReadInt32(s);
        long[] values = new long[len];
        for (int i = 0; i < len; i++)
        {
            values[i] = ReadInt64(s);
        }

        return new NbtScalarTag<long[]>(NbtTagType.LongArray, values);
    }

    private static void WritePayload(Stream s, NbtTag tag)
    {
        switch (tag)
        {
            case NbtScalarTag<sbyte> b:
                s.WriteByte(unchecked((byte)b.Value));
                break;
            case NbtScalarTag<short> sh:
                WriteInt16(s, sh.Value);
                break;
            case NbtScalarTag<int> i:
                WriteInt32(s, i.Value);
                break;
            case NbtScalarTag<long> l:
                WriteInt64(s, l.Value);
                break;
            case NbtScalarTag<float> f:
                WriteSingle(s, f.Value);
                break;
            case NbtScalarTag<double> d:
                WriteDouble(s, d.Value);
                break;
            case NbtScalarTag<byte[]> ba:
                WriteInt32(s, ba.Value.Length);
                s.Write(ba.Value);
                break;
            case NbtScalarTag<string> str:
                WriteString(s, str.Value);
                break;
            case NbtListTag list:
                s.WriteByte((byte)list.ElementType);
                WriteInt32(s, list.Items.Count);
                foreach (NbtTag item in list.Items)
                {
                    WritePayload(s, item);
                }
                break;
            case NbtCompoundTag compound:
                WriteCompoundPayload(s, compound);
                break;
            case NbtScalarTag<int[]> ia:
                WriteInt32(s, ia.Value.Length);
                foreach (int v in ia.Value)
                {
                    WriteInt32(s, v);
                }
                break;
            case NbtScalarTag<long[]> la:
                WriteInt32(s, la.Value.Length);
                foreach (long v in la.Value)
                {
                    WriteInt64(s, v);
                }
                break;
            default:
                throw new InvalidOperationException($"Unsupported NBT tag instance: {tag.GetType().Name}");
        }
    }

    private static void WriteCompoundPayload(Stream s, NbtCompoundTag compound)
    {
        foreach (KeyValuePair<string, NbtTag> kvp in compound.Entries)
        {
            s.WriteByte((byte)kvp.Value.TagType);
            WriteString(s, kvp.Key);
            WritePayload(s, kvp.Value);
        }

        s.WriteByte((byte)NbtTagType.End);
    }

    private static byte ReadByte(Stream s)
    {
        int b = s.ReadByte();
        if (b < 0)
        {
            throw new EndOfStreamException("Unexpected end of NBT stream.");
        }

        return (byte)b;
    }

    private static short ReadInt16(Stream s)
    {
        Span<byte> buf = stackalloc byte[2];
        ReadExact(s, buf);
        return BinaryPrimitives.ReadInt16BigEndian(buf);
    }

    private static int ReadInt32(Stream s)
    {
        Span<byte> buf = stackalloc byte[4];
        ReadExact(s, buf);
        return BinaryPrimitives.ReadInt32BigEndian(buf);
    }

    private static long ReadInt64(Stream s)
    {
        Span<byte> buf = stackalloc byte[8];
        ReadExact(s, buf);
        return BinaryPrimitives.ReadInt64BigEndian(buf);
    }

    private static float ReadSingle(Stream s)
    {
        Span<byte> buf = stackalloc byte[4];
        ReadExact(s, buf);
        return BinaryPrimitives.ReadSingleBigEndian(buf);
    }

    private static double ReadDouble(Stream s)
    {
        Span<byte> buf = stackalloc byte[8];
        ReadExact(s, buf);
        return BinaryPrimitives.ReadDoubleBigEndian(buf);
    }

    private static string ReadString(Stream s)
    {
        Span<byte> lenBuf = stackalloc byte[2];
        ReadExact(s, lenBuf);
        ushort len = BinaryPrimitives.ReadUInt16BigEndian(lenBuf);
        if (len == 0)
        {
            return string.Empty;
        }

        byte[] strBytes = new byte[len];
        ReadExact(s, strBytes);
        return Encoding.UTF8.GetString(strBytes);
    }

    private static void WriteInt16(Stream s, short value)
    {
        Span<byte> buf = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(buf, value);
        s.Write(buf);
    }

    private static void WriteInt32(Stream s, int value)
    {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(buf, value);
        s.Write(buf);
    }

    private static void WriteInt64(Stream s, long value)
    {
        Span<byte> buf = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(buf, value);
        s.Write(buf);
    }

    private static void WriteSingle(Stream s, float value)
    {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteSingleBigEndian(buf, value);
        s.Write(buf);
    }

    private static void WriteDouble(Stream s, double value)
    {
        Span<byte> buf = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(buf, value);
        s.Write(buf);
    }

    private static void WriteString(Stream s, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
        if (bytes.Length > ushort.MaxValue)
        {
            throw new InvalidDataException("NBT string exceeds maximum length.");
        }

        Span<byte> lenBuf = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(lenBuf, (ushort)bytes.Length);
        s.Write(lenBuf);
        s.Write(bytes);
    }

    private static void ReadExact(Stream s, Span<byte> buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = s.Read(buffer[offset..]);
            if (read <= 0)
            {
                throw new EndOfStreamException("Unexpected end of NBT stream.");
            }

            offset += read;
        }
    }
}
