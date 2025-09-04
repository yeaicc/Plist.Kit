// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using Plist.Kit.Core;
using Plist.Kit.Core.Types;

namespace Plist.Kit.Parsers;

internal static class AsciiPlistParser
{
    public static PlistValue Read(Stream s)
    {
        using var sr = new StreamReader(s, DetectEncodingFromBomOrDefault(s) ?? Encoding.UTF8, true, leaveOpen: true);
        string text = sr.ReadToEnd();
        var tk = new Tokenizer(text);
        var val = ParseValue(tk);
        tk.SkipWs();
        if (!tk.Eof) throw new PlistException("Trailing characters after ASCII plist");
        return val;
    }

    private static Encoding? DetectEncodingFromBomOrDefault(Stream s)
    {
        if (!s.CanSeek) return null;
        long pos = s.Position;
        Span<byte> bom = stackalloc byte[3];
        int r = s.Read(bom);
        s.Position = pos;
        if (r >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF) return new UTF8Encoding(true);
        return Encoding.UTF8;
    }

    private static PlistValue ParseValue(Tokenizer tk)
    {
        tk.SkipWs();
        if (tk.Eof) throw new PlistException("Unexpected end of ASCII plist");
        char c = tk.Peek();
        return c switch
        {
            '{' => ParseDict(tk),
            '(' => ParseArray(tk),
            '"' => new PlistString(ParseQuoted(tk)),
            '<' => new PlistData(ParseData(tk)),
            _   => ParseAtom(tk)
        };
    }

    private static PlistDictionary ParseDict(Tokenizer tk)
    {
        tk.Expect('{');
        var d = new PlistDictionary();
        tk.SkipWs();
        while (!tk.TryExpect('}'))
        {
            string key = tk.Peek() == '"' ? ParseQuoted(tk) : ParseIdentifier(tk);
            tk.SkipWs(); tk.Expect('='); tk.SkipWs();
            var val = ParseValue(tk);
            d[key] = val;
            tk.SkipWs();
            if (tk.TryExpect(';')) { tk.SkipWs(); continue; }
            tk.Expect('}'); break;
        }
        return d;
    }

    private static PlistArray ParseArray(Tokenizer tk)
    {
        tk.Expect('(');
        var a = new PlistArray();
        tk.SkipWs();
        while (!tk.TryExpect(')'))
        {
            a.Add(ParseValue(tk));
            tk.SkipWs();
            if (tk.TryExpect(',')) { tk.SkipWs(); continue; }
            tk.Expect(')'); break;
        }
        return a;
    }

    private static string ParseQuoted(Tokenizer tk)
    {
        tk.Expect('"');
        var sb = new StringBuilder();
        while (!tk.Eof)
        {
            char c = tk.Next();
            if (c == '"') break;
            if (c == '\\')
            {
                if (tk.Eof) throw new PlistException("Invalid escape");
                char e = tk.Next();
                sb.Append(e switch
                {
                    '"' => '"',
                    '\\' => '\\',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    _ => e
                });
            }
            else sb.Append(c);
        }
        return sb.ToString();
    }

    private static byte[] ParseData(Tokenizer tk)
    {
        tk.Expect('<');
        var sb = new StringBuilder();
        while (!tk.Eof)
        {
            char c = tk.Next();
            if (c == '>') break;
            if (!char.IsWhiteSpace(c)) sb.Append(c);
        }
        string hex = sb.ToString();
        if (hex.Length % 2 != 0) throw new PlistException("Odd-length hex data");
        return Convert.FromHexString(hex);
    }

    private static PlistValue ParseAtom(Tokenizer tk)
    {
        string id = ParseIdentifier(tk);
        
        // Check for boolean values first
        if (string.Equals(id, "true", StringComparison.OrdinalIgnoreCase)) return new PlistBoolean(true);
        if (string.Equals(id, "false", StringComparison.OrdinalIgnoreCase)) return new PlistBoolean(false);
        
        // Try parsing as number
        if (long.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l)) 
            return new PlistInteger(l);
        if (double.TryParse(id, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) 
            return new PlistReal(d);
            
        // Maybe it's a date? (ISO-8601)
        if (DateTime.TryParse(id, null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var dt))
            return new PlistDate(dt.ToUniversalTime());
            
        // Default to string
        return new PlistString(id);
    }

    private static string ParseIdentifier(Tokenizer tk)
    {
        var sb = new StringBuilder();
        while (!tk.Eof)
        {
            char c = tk.Peek();
            if (char.IsWhiteSpace(c) || c is ';' or ',' or ')' or '}' or '=' ) break;
            sb.Append(tk.Next());
        }
        if (sb.Length == 0) throw new PlistException("Expected identifier");
        return sb.ToString();
    }

    public static void Write(Stream s, PlistValue root)
    {
        using var sw = new StreamWriter(s, new UTF8Encoding(false), leaveOpen: true);
        WriteNode(sw, root, 0);
        sw.Flush();
    }

    private static void WriteNode(StreamWriter sw, PlistValue v, int indent)
    {
        switch (v)
        {
            case PlistDictionary d:
                sw.WriteLine("{");
                foreach (var (k, val) in d)
                {
                    Indent(sw, indent + 2); sw.Write(k); sw.Write(" = ");
                    WriteNode(sw, val, indent + 2); sw.WriteLine(";");
                }
                Indent(sw, indent); sw.Write('}');
                break;
            case PlistArray a:
                sw.WriteLine("(");
                for (int i = 0; i < a.Count; i++)
                { 
                    Indent(sw, indent + 2); 
                    WriteNode(sw, a[i], indent + 2); 
                    if (i < a.Count - 1) sw.Write(','); 
                    sw.WriteLine(); 
                }
                Indent(sw, indent); sw.Write(')');
                break;
            case PlistString s:
                if (s.Value.All(ch => !char.IsWhiteSpace(ch) && ch is not '"' and not ';' and not ',' and not ')' and not '}' and not '=' and not '(' and not '{'))
                    sw.Write(s.Value);
                else
                    sw.Write('"' + s.Value.Replace("\\", "\\\\").Replace("\"", "\\\"") + '"');
                break;
            case PlistInteger i: sw.Write(i.Value.ToString(CultureInfo.InvariantCulture)); break;
            case PlistReal r: sw.Write(r.Value.ToString(CultureInfo.InvariantCulture)); break;
            case PlistBoolean b: sw.Write(b.Value ? "true" : "false"); break;
            case PlistDate dt: sw.Write(dt.Value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")); break;
            case PlistData data: sw.Write('<'); sw.Write(Convert.ToHexString(data.Value)); sw.Write('>'); break;
            default: throw new PlistException($"Unsupported node for ASCII writer: {v.GetType().Name}");
        }
    }

    private static void Indent(StreamWriter sw, int n) { for (int i=0;i<n;i++) sw.Write(' '); }

    // ----------- 简易分词器 -----------
    private sealed class Tokenizer
    {
        private readonly string _s; private int _i;
        public Tokenizer(string s){_s=s; _i=0;}
        public bool Eof => _i >= _s.Length;
        public char Peek() => _s[_i];
        public char Next() => _s[_i++];
        public void SkipWs(){ while(!Eof){ char c=_s[_i]; if(char.IsWhiteSpace(c)) { _i++; continue; } if (c=='/' && _i+1<_s.Length && _s[_i+1]=='*') { // /* comment */
                _i+=2; while(_i+1<_s.Length && !(_s[_i]=='*' && _s[_i+1]=='/')) _i++; if(_i+1<_s.Length) _i+=2; continue; }
            if (c=='/' && _i+1<_s.Length && _s[_i+1]=='/') { // // comment
                _i+=2; while(_i<_s.Length && _s[_i]!='\n') _i++; continue; } break; } }
        public void Expect(char c){ SkipWs(); if (Eof || _s[_i]!=c) throw new PlistException($"Expected '{c}'"); _i++; }
        public bool TryExpect(char c){ SkipWs(); if (!Eof && _s[_i]==c) { _i++; return true; } return false; }
    }
}