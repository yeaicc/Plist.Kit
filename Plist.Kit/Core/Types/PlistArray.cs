// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Collections;

namespace Plist.Kit.Core.Types;

public sealed class PlistArray : PlistValue, IList<PlistValue>
{
    private readonly List<PlistValue> _inner = new();
    public PlistValue this[int index] { get => _inner[index]; set => _inner[index] = value; }
    public int Count => _inner.Count;
    public bool IsReadOnly => false;
    public void Add(PlistValue item) => _inner.Add(item);
    public void Clear() => _inner.Clear();
    public bool Contains(PlistValue item) => _inner.Contains(item);
    public void CopyTo(PlistValue[] array, int arrayIndex) => _inner.CopyTo(array, arrayIndex);
    public IEnumerator<PlistValue> GetEnumerator() => _inner.GetEnumerator();
    public int IndexOf(PlistValue item) => _inner.IndexOf(item);
    public void Insert(int index, PlistValue item) => _inner.Insert(index, item);
    public bool Remove(PlistValue item) => _inner.Remove(item);
    public void RemoveAt(int index) => _inner.RemoveAt(index);
    IEnumerator IEnumerable.GetEnumerator() => _inner.GetEnumerator();
    public override object ToNative() => _inner.Select(v => v.ToNative()).ToList();
    public override string ToString() => PrettyPrint();
}