// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Buffers.Binary;
using System.Text;
using Plist.Kit.Core;
using Plist.Kit.Core.Types;

namespace Plist.Kit.Parsers;

internal static class BinaryPlistParser
{
    private static readonly DateTime AppleEpoch = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private struct Trailer
    {
        public byte OffsetSize;       // size of each offset in bytes
        public byte ObjectRefSize;    // size of an object ref in bytes
        public ulong NumObjects;      // number of objects
        public ulong TopObject;       // the object ref of the top object
        public ulong OffsetTableOffset;// byte offset into file of first offset
    }

    public static PlistValue Read(Stream s)
    {
        using var br = new BinaryReader(s, Encoding.ASCII, leaveOpen: true);
        var header = br.ReadBytes(8);
        if (Encoding.ASCII.GetString(header) != "bplist00")
            throw new PlistException("Invalid binary plist header");

        // Read trailer (last 32 bytes)
        s.Seek(-32, SeekOrigin.End);
        var trailerBytes = br.ReadBytes(32);
        var t = ParseTrailer(trailerBytes);

        // Read offset table
        s.Seek((long)t.OffsetTableOffset, SeekOrigin.Begin);
        var offsets = new ulong[t.NumObjects];
        for (ulong i = 0; i < t.NumObjects; i++)
            offsets[i] = ReadSizedInteger(br, t.OffsetSize);

        // Parse the objects starting from root
        var cache = new Dictionary<ulong, PlistValue>(); // TODO: might not need this cache
        return ReadObject((long)offsets[t.TopObject], br, t, offsets, cache);
    }

    private static Trailer ParseTrailer(byte[] tr)
    {
        return new Trailer
        {
            OffsetSize = tr[6],
            ObjectRefSize = tr[7],
            NumObjects = BinaryPrimitives.ReadUInt64BigEndian(tr.AsSpan(8)),
            TopObject = BinaryPrimitives.ReadUInt64BigEndian(tr.AsSpan(16)),
            OffsetTableOffset = BinaryPrimitives.ReadUInt64BigEndian(tr.AsSpan(24))
        };
    }

    private static ulong ReadSizedInteger(BinaryReader br, byte size)
    {
        Span<byte> buf = stackalloc byte[8];
        buf.Clear();
        var tmp = br.ReadBytes(size);
        tmp.CopyTo(buf[(8 - size)..]);
        return BinaryPrimitives.ReadUInt64BigEndian(buf);
    }

    private static PlistValue ReadObject(long offset, BinaryReader br, Trailer t, ulong[] offsets, Dictionary<ulong, PlistValue> cache)
    {
        br.BaseStream.Seek(offset, SeekOrigin.Begin);
        int marker = br.ReadByte();
        int kind = (marker & 0xF0) >> 4;
        int info = marker & 0x0F;

        switch (kind)
        {
            case 0x0: // simple
                return info switch
                {
                    0x0 => new PlistString(string.Empty), // null -> as empty string to avoid nulls
                    0x8 => new PlistBoolean(false),
                    0x9 => new PlistBoolean(true),
                    0xC => new PlistString("fill"),
                    _ => throw new PlistException($"Unsupported simple type: 0x{info:X}")
                };

            case 0x1: // integer
                {
                    int size = 1 << info; // 2^info
                    var val = (long)ReadSizedInteger(br, (byte)size);
                    return new PlistInteger(val);
                }
            case 0x2: // real
                {
                    int size = 1 << info; // 4 or 8
                    if (size == 4) return new PlistReal(BitConverter.Int32BitsToSingle((int)ReadSizedInteger(br, 4)));
                    if (size == 8)
                    {
                        var u = ReadSizedInteger(br, 8);
                        var bytes = BitConverter.GetBytes(u);
                        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
                        return new PlistReal(BitConverter.ToDouble(bytes, 0));
                    }
                    throw new PlistException($"Unsupported real size: {size}");
                }
            case 0x3: // date
                {
                    if (info != 3) throw new PlistException("Unsupported date marker");
                    var u = ReadSizedInteger(br, 8);
                    var bytes = BitConverter.GetBytes(u);
                    if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
                    double seconds = BitConverter.ToDouble(bytes, 0);
                    var dt = AppleEpoch.AddSeconds(seconds);
                    return new PlistDate(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
                }
            case 0x4: // data
                {
                    int len = ReadLength(info, br, t, offsets, cache);
                    var data = br.ReadBytes(len);
                    return new PlistData(data);
                }
            case 0x5: // ASCII string
                {
                    int len = ReadLength(info, br, t, offsets, cache);
                    var bytes = br.ReadBytes(len);
                    return new PlistString(Encoding.ASCII.GetString(bytes));
                }
            case 0x6: // UTF-16BE string
                {
                    int len = ReadLength(info, br, t, offsets, cache);
                    var bytes = br.ReadBytes(len * 2);
                    if (BitConverter.IsLittleEndian)
                    {
                        for (int i = 0; i < bytes.Length; i += 2)
                            (bytes[i], bytes[i + 1]) = (bytes[i + 1], bytes[i]);
                    }
                    return new PlistString(Encoding.Unicode.GetString(bytes));
                }
            case 0x8: // UID (treat as integer)
                {
                    int size = info + 1;
                    var u = ReadSizedInteger(br, (byte)size);
                    return new PlistInteger((long)u);
                }
            case 0xA: // array
                {
                    int count = ReadLength(info, br, t, offsets, cache);
                    var arr = new PlistArray();
                    var refs = ReadObjectRefs(br, count, t.ObjectRefSize);
                    foreach (var r in refs)
                        arr.Add(ReadObject((long)offsets[r], br, t, offsets, cache));
                    return arr;
                }
            case 0xD: // dict
                {
                    int count = ReadLength(info, br, t, offsets, cache);
                    var keys = ReadObjectRefs(br, count, t.ObjectRefSize);
                    var vals = ReadObjectRefs(br, count, t.ObjectRefSize);
                    var dict = new PlistDictionary();
                    for (int i = 0; i < count; i++)
                    {
                        var k = ReadObject((long)offsets[keys[i]], br, t, offsets, cache) as PlistString
                                ?? throw new PlistException("Dictionary key is not string");
                        var v = ReadObject((long)offsets[vals[i]], br, t, offsets, cache);
                        dict[k.Value] = v;
                    }
                    return dict;
                }
            default:
                throw new PlistException($"Unsupported marker: 0x{marker:X2}");
        }
    }

    private static int ReadLength(int info, BinaryReader br, Trailer t, ulong[] offsets, Dictionary<ulong, PlistValue> cache)
    {
        if (info != 0xF) return info;
        // Next object is an integer that specifies the length
        int marker = br.ReadByte();
        int kind = (marker & 0xF0) >> 4;
        int inf = marker & 0x0F;
        if (kind != 0x1) throw new PlistException("Length marker not integer");
        int size = 1 << inf;
        return (int)ReadSizedInteger(br, (byte)size);
    }

    private static ulong[] ReadObjectRefs(BinaryReader br, int count, byte objRefSize)
    {
        var refs = new ulong[count];
        for (int i = 0; i < count; i++) refs[i] = ReadSizedInteger(br, objRefSize);
        return refs;
    }

    public static void Write(Stream s, PlistValue root)
    {
        using var bw = new BinaryWriter(s, Encoding.ASCII, leaveOpen: true);
        bw.Write(Encoding.ASCII.GetBytes("bplist00"));

        // Flatten graph & dedupe
        var objects = new List<PlistValue>();
        var index = new Dictionary<PlistValue, int>(ReferenceEqualityComparer.Instance);
        int Add(PlistValue v)
        {
            if (index.TryGetValue(v, out int idx)) return idx;
            idx = objects.Count; index[v] = idx; objects.Add(v);
            switch (v)
            {
                case PlistDictionary d:
                    foreach (var (k, val) in d)
                    { Add(new PlistString(k)); Add(val); }
                    break;
                case PlistArray a:
                    foreach (var it in a) Add(it);
                    break;
            }
            return idx;
        }
        Add(root);

        // choose sizes
        int objRefSize = ComputeIntBytes(objects.Count);
        var offsets = new List<long>(objects.Count);

        // write objects
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(s.Position);
            WriteObject(bw, objects[i], objRefSize, index);
        }

        // write offset table
        long offsetTablePos = s.Position;
        int offsetSize = ComputeIntBytes((int)(offsetTablePos + objects.Count * 8));
        foreach (var off in offsets)
            WriteSizedInteger(bw, (ulong)off, offsetSize);

        // trailer
        Span<byte> trailer = stackalloc byte[32];
        trailer.Clear();
        trailer[6] = (byte)offsetSize;
        trailer[7] = (byte)objRefSize;
        BinaryPrimitives.WriteUInt64BigEndian(trailer[8..], (ulong)objects.Count);
        BinaryPrimitives.WriteUInt64BigEndian(trailer[16..], 0); // top object index is 0 (we wrote root first)
        BinaryPrimitives.WriteUInt64BigEndian(trailer[24..], (ulong)offsetTablePos);
        bw.Write(trailer);
    }

    private static int ComputeIntBytes(int v)
    {
        if (v <= 0xFF) return 1;
        if (v <= 0xFFFF) return 2;
        if (v <= 0xFFFFFF) return 3; // will be rounded up to 4 per writer
        return v <= int.MaxValue ? 4 : 8;
    }

    private static void WriteSizedInteger(BinaryWriter bw, ulong value, int size)
    {
        Span<byte> buf = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(buf, value);
        bw.Write(buf[(8 - size)..].ToArray());
    }

    private static void WriteMarkerLen(BinaryWriter bw, int baseMarker, int len)
    {
        if (len < 15)
        {
            bw.Write((byte)(baseMarker | len));
        }
        else
        {
            bw.Write((byte)(baseMarker | 0xF));
            // length object as integer (we'll default to 4 bytes)
            bw.Write((byte)0x12); // integer, 4 bytes (2^2)
            WriteSizedInteger(bw, (ulong)len, 4);
        }
    }

    private static void WriteObject(BinaryWriter bw, PlistValue v, int objRefSize, Dictionary<PlistValue, int> index)
    {
        switch (v)
        {
            case PlistDictionary d:
                {
                    int count = d.Count;
                    WriteMarkerLen(bw, 0xD0, count);
                    // keys then values as object refs  
                    foreach (var (k, _) in d)
                    {
                        var keyString = new PlistString(k);
                        if (!index.ContainsKey(keyString))
                        {
                            // Find existing key string in index or create if not found
                            var existingKey = index.Keys.OfType<PlistString>().FirstOrDefault(ps => ps.Value == k);
                            if (existingKey != null) keyString = existingKey;
                        }
                        WriteSizedInteger(bw, (ulong)index[keyString], objRefSize);
                    }
                    foreach (var (_, val) in d)
                        WriteSizedInteger(bw, (ulong)index[val], objRefSize);
                    break;
                }
            case PlistArray a:
                {
                    WriteMarkerLen(bw, 0xA0, a.Count);
                    foreach (var it in a)
                        WriteSizedInteger(bw, (ulong)index[it], objRefSize);
                    break;
                }
            case PlistString s:
                {
                    // Use ASCII encoding when possible (more efficient)
                    if (s.Value.All(c => c <= 0x7F))
                    {
                        var bytes = Encoding.ASCII.GetBytes(s.Value);
                        WriteMarkerLen(bw, 0x50, bytes.Length);
                        bw.Write(bytes);
                    }
                    else
                    {
                        var bytes = Encoding.BigEndianUnicode.GetBytes(s.Value);
                        WriteMarkerLen(bw, 0x60, bytes.Length / 2);
                        bw.Write(bytes);
                    }
                    break;
                }
            case PlistInteger i:
                {
                    // Pick smallest possible encoding
                    ulong u = unchecked((ulong)i.Value);
                    int size = i.Value >= sbyte.MinValue && i.Value <= sbyte.MaxValue ? 1 :
                               i.Value >= short.MinValue && i.Value <= short.MaxValue ? 2 :
                               i.Value >= int.MinValue && i.Value <= int.MaxValue ? 4 : 8;
                    byte info = size switch { 1 => (byte)0x10, 2 => (byte)0x11, 4 => (byte)0x12, 8 => (byte)0x13, _ => (byte)0x13 };
                    bw.Write((byte)info);
                    WriteSizedInteger(bw, u, size);
                    break;
                }
            case PlistReal r:
                {
                    bw.Write((byte)0x23); // 8-byte float
                    var bytesr = BitConverter.GetBytes(r.Value);
                    if (BitConverter.IsLittleEndian) Array.Reverse(bytesr);
                    bw.Write(bytesr);
                    break;
                }
            case PlistBoolean b:
                bw.Write((byte)(b.Value ? 0x09 : 0x08));
                break;
            case PlistDate dt:
                bw.Write((byte)0x33);
                double seconds = (dt.Value.ToUniversalTime() - AppleEpoch).TotalSeconds;
                var bytesdt = BitConverter.GetBytes(seconds);
                if (BitConverter.IsLittleEndian) Array.Reverse(bytesdt);
                bw.Write(bytesdt);
                break;
            case PlistData data:
                WriteMarkerLen(bw, 0x40, data.Value.Length);
                bw.Write(data.Value);
                break;
            default:
                throw new PlistException($"Unsupported node for binary writer: {v.GetType().Name}");
        }
    }

    /// <summary>Reference equality comparer for graph indexing.</summary>
    private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}