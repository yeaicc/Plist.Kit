// Part of Plist.Kit - simple macOS plist parser
// yeaicc 2025

namespace Plist.Kit.Core.Types;

public sealed class PlistString : PlistValue
{
    public string Value { get; set; }
    public PlistString(string v) => Value = v;
    public override object ToNative() => Value;
    public override string ToString() => Value;
}