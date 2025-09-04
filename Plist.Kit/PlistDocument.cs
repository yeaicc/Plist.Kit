// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json;
using Plist.Kit.Core;
using Plist.Kit.Core.Types;
using Plist.Kit.Parsers;

namespace Plist.Kit;

/// <summary>
/// Plist 文档对象，提供解析、序列化与 CRUD 操作。
/// </summary>
public sealed class PlistDocument
{
    /// <summary>Plist 根节点，通常为 <see cref="PlistDictionary"/> 或 <see cref="PlistArray"/>。</summary>
    public PlistValue Root { get; private set; }

    private PlistDocument(PlistValue root) => Root = root;
    
    /// <summary>创建新的 Plist 文档。</summary>
    public static PlistDocument Create(PlistValue root) => new(root);

    // ----------------------------- 加载/解析 -----------------------------

    /// <summary>从文件路径加载并自动探测格式。</summary>
    public static PlistDocument Load(string path)
    {
        using var fs = File.OpenRead(path);
        return Parse(fs);
    }

    /// <summary>从字节数组解析并自动探测格式。</summary>
    public static PlistDocument Parse(byte[] data)
    {
        using var ms = new MemoryStream(data, writable: false);
        return Parse(ms);
    }

    /// <summary>从流解析并自动探测格式。</summary>
    public static PlistDocument Parse(Stream stream)
    {
        if (!stream.CanSeek)
            stream = new MemoryStream(ReadAll(stream));

        Span<byte> header = stackalloc byte[8];
        long pos = stream.Position;
        int read = stream.Read(header);
        stream.Position = pos;

        if (read >= 6 && Encoding.ASCII.GetString(header[..6]) == "bplist")
            return new PlistDocument(BinaryPlistParser.Read(stream));

        // XML: look for '<' and plist root
        if (read >= 5 && header[0] == (byte)'<' )
            return new PlistDocument(XmlPlistParser.Read(stream));

        // Fallback to ASCII/OpenStep
        return new PlistDocument(AsciiPlistParser.Read(stream));
    }

    private static byte[] ReadAll(Stream s)
    {
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    // ----------------------------- 保存/序列化 -----------------------------

    /// <summary>保存为指定格式到流。</summary>
    public void Save(Stream stream, PlistFormat format)
    {
        switch (format)
        {
            case PlistFormat.Xml: XmlPlistParser.Write(stream, Root); break;
            case PlistFormat.Binary: BinaryPlistParser.Write(stream, Root); break;
            case PlistFormat.Ascii: AsciiPlistParser.Write(stream, Root); break;
            default: throw new ArgumentOutOfRangeException(nameof(format));
        }
    }

    /// <summary>保存为指定格式并返回字节数组。</summary>
    public byte[] SaveToBytes(PlistFormat format)
    {
        using var ms = new MemoryStream();
        Save(ms, format);
        return ms.ToArray();
    }

    // ----------------------------- CRUD & 查询 -----------------------------

    /// <summary>
    /// 读取字符串值，支持点分路径。如："CFBundleIdentifier" 或 "Parent.Child.Key"。
    /// </summary>
    public string? GetString(string path) => Get(path) is PlistString s ? s.Value : Get(path)?.ToNative()?.ToString();

    public PlistValue? Get(string path)
    {
        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);
        PlistValue cur = Root;
        foreach (var p in parts)
        {
            if (cur is PlistDictionary d)
            {
                if (!d.TryGetValue(p, out var next)) return null;
                cur = next;
            }
            else return null;
        }
        return cur;
    }

    /// <summary>设置值，支持点分路径。会自动创建中间字典。</summary>
    public void Set(string path, PlistValue value)
    {
        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) throw new ArgumentException("path is empty");
        if (Root is not PlistDictionary rd)
        {
            // Not a dict root? Wrap it. This is a bit hacky but works.
            rd = new PlistDictionary();
            rd.Add("_Root", Root);
            Root = rd;
        }
        var cur = (PlistDictionary)Root;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            var key = parts[i];
            if (!cur.TryGetValue(key, out var next) || next is not PlistDictionary nd)
            {
                nd = new PlistDictionary();
                cur[key] = nd;
            }
            cur = nd;
        }
        cur[parts[^1]] = value;
    }

    /// <summary>删除指定路径的值。</summary>
    public bool Remove(string path)
    {
        var parts = path.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (Root is not PlistDictionary d || parts.Length == 0) return false;
        PlistDictionary cur = d;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!cur.TryGetValue(parts[i], out var next) || next is not PlistDictionary nd) return false;
            cur = nd;
        }
        return cur.Remove(parts[^1]);
    }

    // ----------------------------- 转换 -----------------------------

    /// <summary>转换为 .NET Dictionary 对象。</summary>
    public Dictionary<string, object?> ToDictionary()
    {
        if (Root is PlistDictionary d)
            return (Dictionary<string, object?>)d.ToNative();
        // Wrap non-dict roots
        return new Dictionary<string, object?> { ["Root"] = Root.ToNative() };
    }

    /// <summary>
    /// 转换为强类型对象（通过 JSON 序列化）。
    /// </summary>
    public T ToObject<T>()
    {
        // This is a bit inefficient but works well enough for now
        var json = JsonSerializer.Serialize(ToDictionary());
        return JsonSerializer.Deserialize<T>(json)!;
    }
}