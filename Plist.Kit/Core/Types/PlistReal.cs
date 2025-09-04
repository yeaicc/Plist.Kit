// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace Plist.Kit.Core.Types;

public sealed class PlistReal : PlistValue
{
    public double Value { get; set; }
    public PlistReal(double v) => Value = v;
    public override object ToNative() => Value;
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}