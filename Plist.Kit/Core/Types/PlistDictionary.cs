// Plist.Kit — A .net 8+ library for parsing and writing macOS Info.plist in
// Cocoa XML, Binary (v0), and OpenStep/GNUstep ASCII formats.
//
// Copyright (c) 2025, Plist.Kit Authors
// SPDX-License-Identifier: MIT

using System.Collections;

namespace Plist.Kit.Core.Types;

public sealed class PlistDictionary : PlistValue, IDictionary<string, PlistValue>
{
    private readonly Dictionary<string, PlistValue> _inner = new(StringComparer.Ordinal);
    public PlistValue this[string key] { get => _inner[key]; set => _inner[key] = value; }
    public ICollection<string> Keys => _inner.Keys;
    public ICollection<PlistValue> Values => _inner.Values;
    public int Count => _inner.Count;
    public bool IsReadOnly => false;
    public void Add(string key, PlistValue value) => _inner.Add(key, value);
    public void Add(KeyValuePair<string, PlistValue> item) => _inner.Add(item.Key, item.Value);
    public void Clear() => _inner.Clear();
    public bool Contains(KeyValuePair<string, PlistValue> item) => _inner.Contains(item);
    public bool ContainsKey(string key) => _inner.ContainsKey(key);
    public void CopyTo(KeyValuePair<string, PlistValue>[] array, int arrayIndex) => ((IDictionary<string, PlistValue>)_inner).CopyTo(array, arrayIndex);
    public IEnumerator<KeyValuePair<string, PlistValue>> GetEnumerator() => _inner.GetEnumerator();
    public bool Remove(string key) => _inner.Remove(key);
    public bool Remove(KeyValuePair<string, PlistValue> item) => _inner.Remove(item.Key);
    public bool TryGetValue(string key, out PlistValue value) => _inner.TryGetValue(key, out value!);
    IEnumerator IEnumerable.GetEnumerator() => _inner.GetEnumerator();
    public override object ToNative() => _inner.ToDictionary(kv => kv.Key, kv => kv.Value.ToNative());
    public override string ToString() => PrettyPrint();
}