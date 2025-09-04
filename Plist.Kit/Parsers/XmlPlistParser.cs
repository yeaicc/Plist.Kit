// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Xml;
using Plist.Kit.Core;
using Plist.Kit.Core.Types;

namespace Plist.Kit.Parsers;

internal static class XmlPlistParser
{
    private const string PlistTag = "plist";
    // private static readonly DateTime AppleEpoch = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static PlistValue Read(Stream s)
    {
        try
        {
            var settings = new XmlReaderSettings
                { IgnoreComments = true, IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Ignore };
            using var xr = XmlReader.Create(s, settings);
            xr.MoveToContent();
            if (!string.Equals(xr.Name, PlistTag, StringComparison.OrdinalIgnoreCase))
                throw new PlistException("Not a plist XML (missing <plist>)");
            xr.ReadStartElement(PlistTag);
            var root = ReadNode(xr);
            xr.ReadEndElement();
            return root;
        }
        catch (XmlException xe)
        {
            throw new PlistException("XML parse error", context: $"Line {xe.LineNumber}, Pos {xe.LinePosition}", xe);
        }
    }

    private static PlistValue ReadNode(XmlReader xr)
    {
        // Skip whitespace and comments
        while (xr.NodeType is XmlNodeType.Whitespace or XmlNodeType.Comment)
            xr.Read();

        if (xr.NodeType != XmlNodeType.Element) throw new PlistException("Expected XML element");

        switch (xr.Name)
        {
            case "dict":
                var dict = new PlistDictionary();
                if (xr.IsEmptyElement)
                {
                    xr.ReadStartElement("dict");
                    return dict;
                }

                xr.ReadStartElement("dict");

                // Skip whitespace
                while (xr.NodeType == XmlNodeType.Whitespace) xr.Read();

                while (xr is { NodeType: XmlNodeType.Element, Name: "key" })
                {
                    var key = xr.ReadElementContentAsString();

                    // Skip whitespace after key
                    while (xr.NodeType == XmlNodeType.Whitespace) xr.Read();

                    var val = ReadNode(xr);
                    dict[key] = val;

                    // Skip whitespace after value
                    while (xr.NodeType == XmlNodeType.Whitespace) xr.Read();
                }

                xr.ReadEndElement();
                return dict;
            case "array":
                var arr = new PlistArray();
                if (xr.IsEmptyElement)
                {
                    xr.ReadStartElement("array");
                    return arr;
                }

                xr.ReadStartElement("array");

                // Skip whitespace
                while (xr.NodeType == XmlNodeType.Whitespace) xr.Read();

                while (xr.NodeType == XmlNodeType.Element)
                {
                    arr.Add(ReadNode(xr));
                    // Skip whitespace after element
                    while (xr.NodeType == XmlNodeType.Whitespace) xr.Read();
                }

                xr.ReadEndElement();
                return arr;
            case "string":
                var s = xr.ReadElementContentAsString();
                return new PlistString(s);
            case "integer":
                var i = xr.ReadElementContentAsLong();
                return new PlistInteger(i);
            case "real":
                var d = xr.ReadElementContentAsDouble();
                return new PlistReal(d);
            case "true":
                if (xr.IsEmptyElement)
                    xr.ReadStartElement("true");
                else
                {
                    xr.ReadStartElement("true");
                    xr.ReadEndElement();
                }

                return new PlistBoolean(true);
            case "false":
                if (xr.IsEmptyElement)
                    xr.ReadStartElement("false");
                else
                {
                    xr.ReadStartElement("false");
                    xr.ReadEndElement();
                }

                return new PlistBoolean(false);
            case "date":
                var iso = xr.ReadElementContentAsString();
                // Apple XML uses ISO-8601 UTC
                return DateTime.TryParse(iso, null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out var dt)
                    ? new PlistDate(dt.ToUniversalTime())
                    : throw new PlistException($"Invalid date: {iso}");
            case "data":
                var b64 = xr.ReadElementContentAsString().Trim();
                var bytes = string.IsNullOrEmpty(b64) ? Array.Empty<byte>() : Convert.FromBase64String(b64);
                return new PlistData(bytes);
            default:
                throw new PlistException($"Unsupported XML node: {xr.Name}");
        }
    }

    public static void Write(Stream s, PlistValue root)
    {
        using var xw = XmlWriter.Create(s, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) });
        xw.WriteStartDocument();
        xw.WriteDocType("plist", "-//Apple//DTD PLIST 1.0//EN", "http://www.apple.com/DTDs/PropertyList-1.0.dtd", null);
        xw.WriteStartElement("plist");
        xw.WriteAttributeString("version", "1.0");
        WriteNode(xw, root);
        xw.WriteEndElement();
        xw.WriteEndDocument();
    }

    private static void WriteNode(XmlWriter xw, PlistValue v)
    {
        switch (v)
        {
            case PlistDictionary d:
                xw.WriteStartElement("dict");
                foreach (var (k, val) in d.OrderBy(k => k.Key, StringComparer.Ordinal))
                {
                    xw.WriteElementString("key", k);
                    WriteNode(xw, val);
                }

                xw.WriteEndElement();
                break;
            case PlistArray a:
                xw.WriteStartElement("array");
                foreach (var item in a) WriteNode(xw, item);
                xw.WriteEndElement();
                break;
            case PlistString s:
                xw.WriteElementString("string", s.Value);
                break;
            case PlistInteger i:
                xw.WriteElementString("integer", i.Value.ToString(CultureInfo.InvariantCulture));
                break;
            case PlistReal r:
                xw.WriteElementString("real", r.Value.ToString(CultureInfo.InvariantCulture));
                break;
            case PlistBoolean b:
                xw.WriteStartElement(b.Value ? "true" : "false");
                xw.WriteEndElement();
                break;
            case PlistDate dt:
                xw.WriteElementString("date", dt.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
                break;
            case PlistData data:
                xw.WriteElementString("data", Convert.ToBase64String(data.Value));
                break;
            default:
                throw new PlistException($"Unsupported node type for XML: {v.GetType().Name}");
        }
    }
}