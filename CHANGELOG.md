# Changelog

## [1.0.0] - 2025-09-04

Initial release. 

### Features
- Parse and write XML, binary, and ASCII plist formats
- Auto-detects format when reading files
- Dot notation for accessing nested values (`doc.GetString("Info.Version")`)
- Convert to/from .NET objects
- No dependencies

### Supported Types
- Dictionaries, arrays, strings, integers, floats, booleans, dates, binary data

### Formats
- XML (standard Apple format)
- Binary v0 (compact format)
- ASCII (OpenStep/GNUstep text format)

## [Unreleased]

- Better support for malformed files
- Performance improvements