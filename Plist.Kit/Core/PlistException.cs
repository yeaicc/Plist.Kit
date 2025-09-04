// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

namespace Plist.Kit.Core;

/// <summary>
/// Plist 通用异常，包含上下文信息。
/// </summary>
public sealed class PlistException : Exception
{
    public string? Context { get; }
    public PlistException(string message, string? context = null, Exception? inner = null)
        : base(context is null ? message : $"{message} (at {context})", inner)
    {
        Context = context;
    }
}