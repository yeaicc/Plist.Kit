// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

namespace Plist.Kit.Core.Types;

public sealed class PlistBoolean : PlistValue
{
    public bool Value { get; set; }
    public PlistBoolean(bool v) => Value = v;
    public override object ToNative() => Value;
    public override string ToString() => Value ? "true" : "false";
}