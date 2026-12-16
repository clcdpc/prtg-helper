# Clc.Prtg

Build PRTG custom sensor XML from .NET applications. The `Clc.Prtg` package
targets .NET Standard 2.0 and has no runtime package dependencies. It retains
the existing `Clc.Prtg` namespace and `prtg-helper.dll` assembly name.

## Install from a local package

After building the example beta package below, run this in a consumer project.
Replace the path with the full path to the local package folder.

```powershell
dotnet add package Clc.Prtg --version 0.1.0-beta.1 --source "C:\path\to\prtg-helper\artifacts\packages"
```

Use one reference to the library per project. Remove the old DLL or project
reference when switching to a package reference.

## Build and test

Use Windows with Visual Studio MSBuild, the .NET 10 SDK specified in
`global.json`, and the .NET Framework 4.8 targeting pack. The test command
runs both `net48` and `net10.0`.

```powershell
msbuild src\prtg-helper.sln /restore /t:Rebuild /p:Configuration=Release
dotnet test src\Prtg.Tests --no-build -c Release
```

## Build and verify packages locally

From the repository root in PowerShell 7.4 or later, use a Git checkout with
the GitHub origin so the SDK can generate Source Link metadata. The example
version is for local testing. These commands do not publish anything.

```powershell
$version = '0.1.0-beta.1'
dotnet restore src/prtg-helper.sln --locked-mode "-p:Version=$version"
dotnet pack src/prtg-helper/prtg-helper.csproj -c Release --no-restore "-p:Version=$version" -p:ContinuousIntegrationBuild=true -o artifacts/packages
./scripts/Test-Package.ps1 -PackageVersion $version
```

The verifier checks package metadata, IntelliSense XML, the license and this
README. It restores the exact version into a fresh cache from a local-only feed,
then builds and runs two isolated consumers covering the fluent and legacy APIs.
The .NET 10 consumer also checks the portable PDB in the `.snupkg` against the
packaged DLL and compares each library source checksum to the raw Git blob
at the Source Link commit. C# files use LF on all platforms. If an older
checkout still has CRLF files, check `git ls-files --eol src/prtg-helper`
and use a fresh checkout or convert those files to LF before repacking.

The default local build version is `0.0.0-local`. Use `-p:Version=...` to
version the package, symbols, file and informational metadata together.
The assembly identity stays at `prtg-helper, Version=1.0.0.0` so callers
compiled against earlier DLLs can load the packaged library. See the
[release guide](https://github.com/clcdpc/prtg-helper/blob/master/docs/releasing.md)
for the GitHub Actions workflow.

## Release output

The Release build writes the library to
`src\prtg-helper\bin\Release\netstandard2.0\prtg-helper.dll` relative to the repository root.
Use this path for manual copies and deployment scripts. An older .NET Framework
DLL may still exist directly under `bin\Release`. Project references resolve the
new path automatically.

## Return measurements

```csharp
using Clc.Prtg;

var scan = new SensorResult();
scan.AddChannel("Response time", 120, PrtgUnit.TimeResponse);
scan.AddChannel("Availability", 99.95, PrtgUnit.Percent)
    .WithWarningLimit(min: 99.9, message: "Below target")
    .WithErrorLimit(min: 99.0, message: "Availability too low");

Console.WriteLine(scan.ToXml());
```

A sensor accepts up to 50 channels with distinct, nonblank names. A duplicate or oversized
scan returns a sensor error so measurements are never silently dropped. Decimal, float
and double values automatically enable PRTG floating-point mode. Prefer numeric values
over strings. Numeric strings use a period as the decimal separator.
A missing, nonnumeric or non-finite measurement makes the entire scan return a
sensor error identifying the channel. Serializing that channel on its own with
`ToXElement()` or `ToString()` throws `InvalidOperationException`.

## Channel options

`AddChannel` returns the channel it added. Use the returned object to set
options. Leave optional settings unset to omit their XML elements.

```csharp
var requests = scan.AddChannel("Requests", 4050, PrtgUnit.Count);
requests.Mode = PrtgMode.Difference;
requests.ShowChart = false;
requests.ShowTable = true;
requests.Warning = true;
```

`PrtgMode.Difference` tells PRTG to calculate the change in a counter.
Use `PrtgMode.Absolute` for a direct reading. A channel with `Warning = true`
sets the sensor to Warning for this scan and retains all measurements.
Use `SensorResult.Failure` when the scan cannot supply usable measurements.

PRTG applies visibility, decimal places, lookups, limit messages and thresholds
when it creates a channel. Change existing channels in PRTG.

`WithWarningLimit` and `WithErrorLimit` accept finite `double` bounds.
For absolute readings, a fractional limit enables floating-point output even
when the current reading is a whole number. For `Difference` counters, supply
limits as rates per second. A fractional rate preserves the raw counter type.

At serialization the supplied bounds must follow this order, skipping any
omitted bounds. Equal values are allowed.

```text
minimum error <= minimum warning <= maximum warning <= maximum error
```

Conflicting limits fail the entire scan. Standalone channel serialization
throws `InvalidOperationException` for the same configuration.

Supply `min`, `max`, or both. Repeated calls preserve
unspecified bounds and messages. These helpers enable limits unless a mode
is already set. Use `WithLimitMode(PrtgLimitMode.Disabled)` to store inactive
thresholds. Use `WithDecimalMode(PrtgDecimalMode.All)` to show all decimal places.

## Compatibility

`SensorResult.ToString()` and `SensorResult.ToXml()` return the same XML.
The original integer properties (such as `LimitMinWarning`) share storage with
the fractional properties (such as `MinimumWarning`). Reading an integer
property returns null when the bound is absent or cannot be represented
exactly as an `Int32`. Setting either property to null clears that bound.
Clearing the last bound also removes automatic limit activation. An explicit
limit mode survives clearing all bounds, whether set through the constructor,
`LimitMode` or `WithLimitMode`. Setting bounds directly does not enable limits.

The optional `decimalMode` argument keeps its integer API. Pass `0` for `Auto` or
`1` for `All`. Omitting it uses the PRTG default. Other values are rejected.

Set `limitMode` to 1 to enable configured limits when PRTG first creates the channel.
Omit it or use 0 to leave limits disabled. Other values fail the scan.
The original `List<Result>.ToXml()` API still works. See the test app for an example.
The third positional argument to `Result` is the lookup name. For `Channel` it is the custom unit.

## Report a failed scan

```csharp
Console.WriteLine(Clc.Prtg.SensorResult.Failure("Search timed out").ToXml());
```

Messages are limited to 2,000 characters. The helper replaces number signs with spaces
because PRTG stops displaying text at the first number sign.
The helper replaces characters that XML cannot represent with spaces in all text
fields. It checks for blank and duplicate channel names after this replacement.
Duplicate checks ignore case and surrounding whitespace and treat CR, LF and
CRLF as the same line break, so names remain distinct when the XML is read.

An error response omits all measurements. An empty scan also produces an error.
See the [PRTG custom sensor format](https://www.paessler.com/manuals/prtg/custom_sensors).
