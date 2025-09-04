using Plist.Kit;
using Plist.Kit.Core.Types;

namespace Demo;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("=== Plist.Kit Demo ===\n");

        // Example 1: Load and read existing plist files
        Console.WriteLine("1. Reading Microsoft Excel Info.plist:");
        var excelDoc = PlistDocument.Load("./examples/Microsoft Excel Info.plist");
        var displayName = excelDoc.GetString("CFBundleDisplayName");
        var version = excelDoc.GetString("CFBundleShortVersionString");
        var bundleId = excelDoc.GetString("CFBundleIdentifier");
        Console.WriteLine($"   App: {displayName}");
        Console.WriteLine($"   Version: {version}");
        Console.WriteLine($"   Bundle ID: {bundleId}");

        Console.WriteLine("\n   Reading Visual Studio Code Info.plist:");
        var vscodeDoc = PlistDocument.Load("./examples/Visual Studio Code Info.plist");
        var vscodeDisplayName = vscodeDoc.GetString("CFBundleDisplayName");
        var vscodeVersion = vscodeDoc.GetString("CFBundleShortVersionString");
        var vscodeBundleId = vscodeDoc.GetString("CFBundleIdentifier");
        Console.WriteLine($"   App: {vscodeDisplayName}");
        Console.WriteLine($"   Version: {vscodeVersion}");
        Console.WriteLine($"   Bundle ID: {vscodeBundleId}\n");

        // Example 2: Create a new plist from scratch
        Console.WriteLine("2. Creating a new plist document:");
        var newDoc = PlistDocument.Create(new PlistDictionary());
        newDoc.Set("AppName", new PlistString("My Demo App"));
        newDoc.Set("Version", new PlistString("1.0.0"));
        newDoc.Set("IsEnabled", new PlistBoolean(true));
        newDoc.Set("MaxRetries", new PlistInteger(5));
        newDoc.Set("Timeout", new PlistReal(30.5));
        newDoc.Set("CreatedAt", new PlistDate(DateTime.Now));

        // Nested data
        newDoc.Set("Features.Authentication", new PlistBoolean(true));
        newDoc.Set("Features.Logging", new PlistBoolean(false));

        Console.WriteLine("   Created new plist with settings:");
        Console.WriteLine($"   App Name: {newDoc.GetString("AppName")}");
        Console.WriteLine($"   Enabled: {newDoc.Get("IsEnabled")}");
        Console.WriteLine($"   Max Retries: {newDoc.Get("MaxRetries")}");
        Console.WriteLine($"   Auth Feature: {newDoc.Get("Features.Authentication")}\n");

        // Example 3: Save in different formats
        Console.WriteLine("3. Saving in different formats:");

        // Create output directory
        Directory.CreateDirectory("examples/output");

        // Save as XML
        var xmlBytes = newDoc.SaveToBytes(PlistFormat.Xml);
        File.WriteAllBytes("examples/output/demo-output.xml", xmlBytes);
        Console.WriteLine($"   Saved XML format: {xmlBytes.Length} bytes");

        // Save as binary
        var binaryBytes = newDoc.SaveToBytes(PlistFormat.Binary);
        File.WriteAllBytes("examples/output/demo-output.bplist", binaryBytes);
        Console.WriteLine($"   Saved Binary format: {binaryBytes.Length} bytes");

        // Save as ASCII
        var asciiBytes = newDoc.SaveToBytes(PlistFormat.Ascii);
        File.WriteAllBytes("examples/output/demo-output.ascii", asciiBytes);
        Console.WriteLine($"   Saved ASCII format: {asciiBytes.Length} bytes\n");

        // Example 4: Convert to .NET objects
        Console.WriteLine("4. Converting to .NET Dictionary:");
        var dict = newDoc.ToDictionary();
        foreach (var kvp in dict)
        {
            Console.WriteLine($"   {kvp.Key}: {kvp.Value} ({kvp.Value?.GetType().Name})");
        }

        Console.WriteLine();

        // Example 5: Working with arrays
        Console.WriteLine("5. Working with arrays:");
        var arrayDoc = PlistDocument.Create(new PlistDictionary());
        var colors = new PlistArray();
        colors.Add(new PlistString("Red"));
        colors.Add(new PlistString("Green"));
        colors.Add(new PlistString("Blue"));
        arrayDoc.Set("SupportedColors", colors);

        var numbers = new PlistArray();
        numbers.Add(new PlistInteger(1));
        numbers.Add(new PlistInteger(42));
        numbers.Add(new PlistInteger(100));
        arrayDoc.Set("ImportantNumbers", numbers);

        Console.WriteLine($"   Colors: {arrayDoc.Get("SupportedColors")}");
        Console.WriteLine($"   Numbers: {arrayDoc.Get("ImportantNumbers")}\n");

        // Example 6: Error handling
        Console.WriteLine("6. Error handling example:");
        try
        {
            var nonExistentDoc = PlistDocument.Load("./nonexistent.plist");
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("   Caught FileNotFoundException - file doesn't exist");
        }

        var missingValue = excelDoc.GetString("NonExistentKey");
        Console.WriteLine($"   Missing key result: {missingValue ?? "null"}\n");

        Console.WriteLine("Demo completed! Check the generated files in examples/output/:");
        Console.WriteLine("  - demo-output.xml");
        Console.WriteLine("  - demo-output.bplist");
        Console.WriteLine("  - demo-output.ascii");
    }
}