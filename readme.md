# PRTG helper

The library targets .NET Standard 2.0. The same `prtg-helper.dll` is used by the
.NET Framework 4.8 sample and by the test suite on both `net48` and `net10.0`.

Build and run the full suite on Windows with Visual Studio MSBuild, the .NET 10 SDK
and the .NET Framework 4.8 targeting pack. The test command runs both targets.

```powershell
msbuild src\prtg-helper.sln /restore /t:Rebuild /p:Configuration=Release
dotnet test src\Prtg.Tests --no-build -c Release
```

## Release output

The Release build writes the library to
`src\prtg-helper\bin\Release\netstandard2.0\prtg-helper.dll` relative to the repository root.
Use this path for manual copies and deployment scripts. An older .NET Framework
DLL may still exist directly under `bin\Release`. Project references resolve the
new path automatically.

## Return measurements

```csharp
var scan = new Clc.Prtg.SensorResult();
scan.Channels.Add(new Clc.Prtg.Channel("First", 120, "ms", limitMaxError: 500, limitMode: 1));
scan.Channels.Add(new Clc.Prtg.Channel("Second", 25, "ms"));
Console.WriteLine(scan.ToString());
```

A sensor accepts up to 50 channels with distinct, nonblank names. A duplicate or oversized
scan returns a sensor error so measurements are never silently dropped. Decimal, float
and double values automatically enable PRTG floating-point mode. Prefer numeric values
over strings. Numeric strings use a period as the decimal separator.
A missing, nonnumeric or non-finite measurement makes the entire scan return a
sensor error identifying the channel. Serializing that channel on its own with
`ToXElement()` or `ToString()` throws `InvalidOperationException`.

The optional `decimalMode` argument keeps its integer API. Pass `0` for `Auto` or
`1` for `All`. Omitting it uses the PRTG default. Other values are rejected.

Set `limitMode` to 1 to enable configured limits when PRTG first creates the channel.
Omit it or use 0 to leave limits disabled. Other values fail the scan.
The original `List<Result>.ToXml()` API still works. See the test app for an example.
The third positional argument to `Result` is the lookup name. For `Channel` it is the custom unit.

## Report a failed scan

```csharp
var failure = new Clc.Prtg.SensorResult { Error = true, Text = "Search timed out" };
Console.WriteLine(failure.ToString());
```

Messages are limited to 2,000 characters. The helper replaces number signs with spaces
because PRTG stops displaying text at the first number sign.
The helper replaces characters that XML cannot represent with spaces in all text
fields. It checks for blank and duplicate channel names after this replacement.

An error response omits all measurements. An empty scan also produces an error.
See the [PRTG custom sensor format](https://www.paessler.com/manuals/prtg/custom_sensors).
