using Clc.Prtg;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
#if NET10_0_OR_GREATER
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
#endif

internal static class Program
{
    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidDataException(message);
    }

    private static void Main(string[] args)
    {
        var assembly = typeof(SensorResult).Assembly;
        var version = args[0];
        var commit = args[1];
        Require(assembly.GetName().Name == "prtg-helper", "Assembly name changed.");
        Require(assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion
            == version + "+" + commit, "Unexpected assembly version or source revision.");
        var numeric = version.Split('-')[0] + ".0";
        Require(assembly.GetName().Version == new Version(1, 0, 0, 0), "Legacy assembly identity changed.");
        Require(assembly.GetCustomAttribute<AssemblyFileVersionAttribute>().Version == numeric,
            "File version does not match the package version.");

        var scan = new SensorResult();
        scan.AddChannel("A & B", 100, PrtgUnit.Percent).WithWarningLimit(min: 99.9).WithErrorLimit(min: 99);
        var result = XElement.Parse(scan.ToXml()).Elements("result").Single();
        Require((string)result.Element("channel") == "A & B" && (string)result.Element("unit") == "Percent"
            && (string)result.Element("float") == "1" && (string)result.Element("limitMinWarning") == "99.9",
            "Unexpected sensor XML.");
        var legacy = new List<Result> { new Result("Latency", 12, "lookup", "Custom", "ms") };
        result = XElement.Parse(legacy.ToXml()).Elements("result").Single();
        Require((string)result.Element("valueLookup") == "lookup" && (string)result.Element("customUnit") == "ms"
            && (int)result.Element("value") == 12, "Legacy result XML changed.");
        legacy.Add(new Result("Latency", 15));
        var error = XElement.Parse(legacy.ToXml());
        Require((int)error.Element("error") == 1 && !error.Elements("result").Any(), "Expected a sensor error.");

#if NET10_0_OR_GREATER
        CheckSymbols(assembly.Location, args[2], commit, args[3]);
#endif
        Console.WriteLine("Verified Clc.Prtg " + version + " on " + AppDomain.CurrentDomain.SetupInformation.TargetFrameworkName);
    }

#if NET10_0_OR_GREATER
    private static void CheckSymbols(string dll, string pdb, string commit, string manifest)
    {
        using var image = new PEReader(File.OpenRead(dll));
        using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var reader = symbols.GetMetadataReader();
        var id = new BlobContentId(reader.DebugMetadataHeader.Id);
        var entry = image.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        Require(image.ReadCodeViewDebugDirectoryData(entry).Guid == id.Guid && entry.Stamp == id.Stamp,
            "Symbols do not match the packaged DLL.");

        var sourceLink = reader.CustomDebugInformation.Select(h => reader.GetCustomDebugInformation(h))
            .Single(d => reader.GetGuid(d.Kind) == new Guid("CC110556-A091-4D38-9FEC-25AB9A351A6A"));
        using var json = JsonDocument.Parse(reader.GetBlobBytes(sourceLink.Value));
        var docs = json.RootElement.GetProperty("documents");
        string target = "https://raw.githubusercontent.com/clcdpc/prtg-helper/" + commit + "/*";
        var prefix = docs.EnumerateObject().Single(map => map.Value.GetString() == target &&
            map.Name.EndsWith('*')).Name[..^1];
        var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(manifest));
        Require(expected.ContainsKey("src/prtg-helper/Result.cs"), "Missing library source manifest.");
        int count = expected.Count;
        var sha256 = new Guid("8829d00f-11b8-4213-878b-770e8597ac16");
        foreach (var handle in reader.Documents)
        {
            var document = reader.GetDocument(handle);
            string name = reader.GetString(document.Name);
            Require(name.StartsWith(prefix, StringComparison.Ordinal), "Unmapped source file " + name);
            string path = name[prefix.Length..].Replace('\\', '/');
            if (path.StartsWith("src/prtg-helper/obj/", StringComparison.Ordinal)) continue;
            Require(expected.Remove(path, out string hash), "Unexpected source file " + path);
            Require(reader.GetGuid(document.HashAlgorithm) == sha256 &&
                Convert.ToHexString(reader.GetBlobBytes(document.Hash)) == hash,
                "PDB checksum differs from committed source for " + path);
        }
        Require(expected.Count == 0, "Missing PDB documents for " + string.Join(", ", expected.Keys));
        Console.WriteLine($"Verified portable PDB and {count} Source Link checksums at {commit}");
    }
#endif
}
