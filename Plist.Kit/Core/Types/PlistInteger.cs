// Part of Plist.Kit
// yeaicc 2025

using System.Globalization;

namespace Plist.Kit.Core.Types;

public sealed class PlistInteger : PlistValue
{
    public long Value { get; set; }
    public PlistInteger(long v) => Value = v;
    public override object ToNative() => Value;
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}