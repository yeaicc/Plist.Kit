// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

namespace Plist.Kit;

/// <summary>
/// 支持的 Plist 格式。
/// </summary>
public enum PlistFormat
{
    Xml,
    Binary,
    Ascii
}