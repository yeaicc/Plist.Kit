// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

namespace Plist.Kit.Core.Types;

public sealed class PlistDate : PlistValue
{
    public DateTime Value { get; set; }
    public PlistDate(DateTime v) => Value = v;
    public override object ToNative() => Value;
    public override string ToString() => Value.ToString("o");
}