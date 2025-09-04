// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Text;
using Plist.Kit.Core;
using Plist.Kit.Core.Types;

namespace Plist.Kit.Utils;

internal static class PrettyPrinter
{
    public static string Format(PlistValue v, int indent = 0)
    {
        var sb = new StringBuilder();
        Write(v, sb, indent);
        return sb.ToString();
    }

    private static void Write(PlistValue v, StringBuilder sb, int indent)
    {
        switch (v)
        {
            case PlistDictionary d:
                sb.AppendLine("{");
                foreach (var (k,val) in d)
                {
                    Indent(sb, indent + 2).Append(k).Append(" = ");
                    Write(val, sb, indent + 2);
                    sb.AppendLine(";");
                }
                Indent(sb, indent).Append('}');
                break;
            case PlistArray a:
                sb.AppendLine("(");
                for (int i = 0; i < a.Count; i++)
                {
                    Indent(sb, indent + 2);
                    Write(a[i], sb, indent + 2);
                    if (i < a.Count - 1) sb.Append(',');
                    sb.AppendLine();
                }
                Indent(sb, indent).Append(')');
                break;
            case PlistString s:
                sb.Append('"').Append(Escape(s.Value)).Append('"');
                break;
            case PlistInteger i:
                sb.Append(i.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                break;
            case PlistReal r:
                sb.Append(r.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                break;
            case PlistBoolean b:
                sb.Append(b.Value ? "true" : "false");
                break;
            case PlistDate dt:
                sb.Append('"').Append(dt.Value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")).Append('"');
                break;
            case PlistData data:
                sb.Append('<').Append(Convert.ToHexString(data.Value)).Append('>');
                break;
            default:
                sb.Append(v.ToNative()?.ToString());
                break;
        }
    }

    private static StringBuilder Indent(StringBuilder sb, int n)
    { for (int i=0;i<n;i++) sb.Append(' '); return sb; }
    private static string Escape(string s) => s.Replace("\\","\\\\").Replace("\"","\\\"");
}