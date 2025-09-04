# Plist.Kit

[![NuGet Version](https://img.shields.io/nuget/v/Plist.Kit.svg)](https://www.nuget.org/packages/Plist.Kit/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Plist.Kit.svg)](https://www.nuget.org/packages/Plist.Kit/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

A simple .NET library for working with macOS plist files. Supports XML, binary, and ASCII formats.

## Why another plist library?

Most existing plist libraries are either too complex, have heavy dependencies, or don't support all three plist formats. I needed something lightweight that "just works" for my macOS development projects, so I built this.

## What it does

- Reads and writes plist files in XML, binary (v0), and ASCII formats
- Automatically detects file format (no need to specify)
- Supports all standard plist types (strings, numbers, dates, data, arrays, dictionaries)
- Simple dot-notation for nested keys: `doc.GetString("CFBundleIdentifier")`
- No external dependencies

## Installation

Install via NuGet:

```bash
dotnet add package Plist.Kit
```

## Usage

```csharp
using PlistKit;
using PlistKit.Core.Types;

// Parse any plist file
var doc = PlistDocument.Load("Info.plist");

// Read values
string bundleId = doc.GetString("CFBundleIdentifier") ?? "";
string appName = doc.GetString("CFBundleName") ?? "Unknown";

// Modify
doc.Set("CFBundleVersion", new PlistString("1.2.3"));
doc.Set("MyCustom.Setting", new PlistInteger(42));

// Save as different format
doc.Save(File.Create("output.xml"), PlistFormat.Xml);
doc.Save(File.Create("output.binary"), PlistFormat.Binary);

// Or get as Dictionary for JSON serialization etc
var dict = doc.ToDictionary();
```

## More Examples

Reading app info:
```csharp
var doc = PlistDocument.Load("Info.plist");
string appName = doc.GetString("CFBundleDisplayName") ?? "Unknown App";
string version = doc.GetString("CFBundleShortVersionString") ?? "1.0";
Console.WriteLine($"{appName} v{version}");
```

Working with arrays:
```csharp
var doc = PlistDocument.Load("SomeConfig.plist");
if (doc.Get("SupportedLanguages") is PlistArray langs)
{
    langs.Add(new PlistString("zh-CN"));
    doc.Save(File.Create("UpdatedConfig.plist"), PlistFormat.Xml);
}
```

Error handling:
```csharp
try 
{
    var doc = PlistDocument.Load("MightNotExist.plist");
} 
catch (PlistException ex)
{
    Console.WriteLine($"Failed to parse plist: {ex.Message}");
}
```

## Supported Formats

- **XML**: Standard Apple/Xcode format
- **Binary**: Compact v0 format  
- **ASCII**: OpenStep/GNUstep text format

## Implementation Notes

The library handles date conversion automatically (Apple uses 2001-01-01 as epoch). Binary format supports object deduplication. ASCII format includes basic comment parsing.

All parsers are designed to be permissive - they'll try to parse malformed files when possible.

## Contributing

PRs welcome! Please keep changes focused and add tests for new features.

## License

MIT