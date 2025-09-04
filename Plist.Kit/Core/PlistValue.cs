// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using Plist.Kit.Utils;

namespace Plist.Kit.Core;

/// <summary>
/// Plist 值抽象基类。
/// </summary>
public abstract class PlistValue
{
    /// <summary>将该节点转换为易读字符串（用于调试）。</summary>
    public string PrettyPrint(int indent = 0) => PrettyPrinter.Format(this, indent);

    /// <summary>将该节点转换为 .NET 原生对象。</summary>
    public abstract object? ToNative();
}