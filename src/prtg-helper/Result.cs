using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public sealed class SensorResult
    {
        public const int MaxChannels = 50;
        private const int MaxTextLength = 2000;

        public bool Error { get; set; }
        public string Text { get; set; }
        public List<Channel> Channels { get; set; } = new List<Channel>();

        /// <summary>Creates a failed scan. PRTG ignores all measurements in an error response.</summary>
        public static SensorResult Failure(string message) => new SensorResult { Error = true, Text = message };

        /// <summary>Adds a measurement and returns the channel for further configuration.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The unit is undefined.</exception>
        public Channel AddChannel(string name, object value, PrtgUnit? unit = null)
        {
            var channel = new Channel(name, value);
            if (unit.HasValue) channel.WithUnit(unit.Value);
            if (Channels == null) Channels = new List<Channel>();
            Channels.Add(channel);
            return channel;
        }

        private string BuildResults(XElement root)
        {
            if (Error)
                return string.IsNullOrWhiteSpace(Text) ? "Sensor check failed." : Text;
            if (Channels == null || Channels.Count == 0)
                return string.IsNullOrWhiteSpace(Text) ? "No channels returned." : Text;
            if (Channels.Count > MaxChannels)
                return $"Scan has {Channels.Count} channels. PRTG supports up to {MaxChannels}. Split the scan across sensors.";

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var channel in Channels)
            {
                if (channel == null)
                    return "Each PRTG channel needs a name.";
                if (!channel.TryToXElement(out var measurement, out var error))
                    return error;

                // Distinct inputs can become identical after XML cleanup.
                string name = (string)measurement.Element("channel");
                if (!names.Add(name.Trim()))
                    return $"Duplicate PRTG channel name: {name}";
                root.Add(measurement);
            }
            return null;
        }

        internal static string SensorText(string text)
        {
            // PRTG stops displaying a message at the first number sign.
            text = text?.Replace('#', ' ');
            if (text == null || text.Length <= MaxTextLength) return text;
            int end = MaxTextLength - 1;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            return text.Substring(0, end) + "\u2026";
        }

        /// <summary>Returns a complete PRTG XML response, replacing invalid scans with a sensor error.</summary>
        public string ToXml()
        {
            var root = new XElement("prtg");
            // PRTG discards all measurements when a sensor reports an error.
            string error = BuildResults(root);
            if (error != null)
                root = new XElement("prtg", new XElement("error", 1));

            root.AddElement("text", SensorText(error ?? Text));
            return root.ToString();
        }

        /// <inheritdoc cref="ToXml"/>
        public override string ToString() => ToXml();
    }

    // Preserve the original single-channel Result API, including positional arguments.
    public class Result : Channel
    {
        public string Channel { get => Name; set => Name = value; }

        public Result() { }

        public Result(string channel, object value, string valueLookupName = null, string unit = null,
            string customUnit = null, int? limitMinWarning = null, int? limitMinError = null,
            int? limitMaxWarning = null, int? limitMaxError = null, int? decimalMode = null, int? limitMode = null)
            : base(channel, value, customUnit, valueLookupName, unit, limitMinWarning, limitMinError,
                limitMaxWarning, limitMaxError, decimalMode, limitMode) { }
    }

    public class Channel
    {
        public string Name { get; set; }
        public object Value { get; set; }
        public string ValueLookupName { get; set; }
        public string Unit { get; set; }
        public string CustomUnit { get; set; }

        /// <summary>Lower warning threshold in the same units as the measurement.</summary>
        public double? MinimumWarning { get; set; }
        /// <summary>Lower error threshold in the same units as the measurement.</summary>
        public double? MinimumError { get; set; }
        /// <summary>Upper warning threshold in the same units as the measurement.</summary>
        public double? MaximumWarning { get; set; }
        /// <summary>Upper error threshold in the same units as the measurement.</summary>
        public double? MaximumError { get; set; }
        /// <summary>Additional sensor text when a warning limit is crossed.</summary>
        public string LimitWarningMessage { get; set; }
        /// <summary>Additional sensor text when an error limit is crossed.</summary>
        public string LimitErrorMessage { get; set; }

        /// <summary>Legacy integer view of <see cref="MinimumWarning"/>. Null if absent or not an exact Int32.</summary>
        public int? LimitMinWarning { get => AsInteger(MinimumWarning); set => MinimumWarning = value; }
        /// <summary>Legacy integer view of <see cref="MinimumError"/>. Null if absent or not an exact Int32.</summary>
        public int? LimitMinError { get => AsInteger(MinimumError); set => MinimumError = value; }
        /// <summary>Legacy integer view of <see cref="MaximumWarning"/>. Null if absent or not an exact Int32.</summary>
        public int? LimitMaxWarning { get => AsInteger(MaximumWarning); set => MaximumWarning = value; }
        /// <summary>Legacy integer view of <see cref="MaximumError"/>. Null if absent or not an exact Int32.</summary>
        public int? LimitMaxError { get => AsInteger(MaximumError); set => MaximumError = value; }

        /// <summary>0 selects Auto, 1 selects All, and null uses the PRTG default.</summary>
        public int? DecimalMode { get; set; }
        public int? LimitMode { get; set; }

        /// <summary>Set the sensor to Warning while retaining measurements. Null omits the flag.</summary>
        public bool? Warning { get; set; }
        /// <summary>Initial visibility in graphs. Null leaves the PRTG default.</summary>
        public bool? ShowChart { get; set; }
        /// <summary>Initial visibility in tables. Null leaves the PRTG default.</summary>
        public bool? ShowTable { get; set; }
        /// <summary>Interpret the reading as an absolute value or a counter. Null omits the mode.</summary>
        public PrtgMode? Mode { get; set; }

        public Channel() { }

        public Channel(string channel, object value, string customUnit = null, string valueLookupName = null,
            string unit = null, int? limitMinWarning = null, int? limitMinError = null,
            int? limitMaxWarning = null, int? limitMaxError = null, int? decimalMode = null, int? limitMode = null)
        {
            Name = channel;
            Value = value;
            ValueLookupName = valueLookupName;
            Unit = unit;
            CustomUnit = customUnit;
            LimitMinWarning = limitMinWarning;
            LimitMinError = limitMinError;
            LimitMaxWarning = limitMaxWarning;
            LimitMaxError = limitMaxError;
            DecimalMode = decimalMode;
            LimitMode = limitMode;
        }

        /// <summary>Sets a built-in unit and returns this channel.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The unit is undefined.</exception>
        public Channel WithUnit(PrtgUnit unit)
        {
            if (!Enum.IsDefined(typeof(PrtgUnit), unit)) throw new ArgumentOutOfRangeException(nameof(unit));
            Unit = unit.ToString();
            return this;
        }

        /// <summary>Sets the initial decimal places option and returns this channel.</summary>
        public Channel WithDecimalMode(PrtgDecimalMode mode)
        {
            DecimalMode = (int)mode;
            return this;
        }

        /// <summary>Sets the initial limit mode and returns this channel.</summary>
        public Channel WithLimitMode(PrtgLimitMode mode)
        {
            LimitMode = (int)mode;
            return this;
        }

        /// <summary>Sets the supplied warning bounds and optional message. Enables limits unless a mode was specified.</summary>
        /// <exception cref="ArgumentException">Neither bound was supplied.</exception>
        public Channel WithWarningLimit(double? min = null, double? max = null, string message = null)
        {
            if (!min.HasValue && !max.HasValue) throw new ArgumentException("Supply a minimum or maximum warning limit.");
            MinimumWarning = min ?? MinimumWarning;
            MaximumWarning = max ?? MaximumWarning;
            LimitWarningMessage = message ?? LimitWarningMessage;
            LimitMode = LimitMode ?? (int)PrtgLimitMode.Enabled;
            return this;
        }

        /// <summary>Sets the supplied error bounds and optional message. Enables limits unless a mode was specified.</summary>
        /// <exception cref="ArgumentException">Neither bound was supplied.</exception>
        public Channel WithErrorLimit(double? min = null, double? max = null, string message = null)
        {
            if (!min.HasValue && !max.HasValue) throw new ArgumentException("Supply a minimum or maximum error limit.");
            MinimumError = min ?? MinimumError;
            MaximumError = max ?? MaximumError;
            LimitErrorMessage = message ?? LimitErrorMessage;
            LimitMode = LimitMode ?? (int)PrtgLimitMode.Enabled;
            return this;
        }

        private static int? AsInteger(double? value) =>
            value >= int.MinValue && value <= int.MaxValue && value == Math.Truncate(value.Value)
                ? (int?)value.Value : null;

        private static bool ValidLimit(double? value) =>
            !value.HasValue || (!double.IsNaN(value.Value) && !double.IsInfinity(value.Value));

        private static int? Flag(bool? value) => value.HasValue ? (value.Value ? 1 : 0) : (int?)null;

        private bool TryGetMeasurement(out bool floatingPoint)
        {
            floatingPoint = false;
            if (Value is sbyte || Value is byte || Value is short || Value is ushort ||
                Value is int || Value is uint || Value is long || Value is ulong)
                return true;

            floatingPoint = true;
            if (Value is decimal) return true;
            if (Value is float single) return !float.IsNaN(single) && !float.IsInfinity(single);
            if (Value is double number) return !double.IsNaN(number) && !double.IsInfinity(number);

            // Preserve the original numeric text for legacy callers, without rounding it.
            if (!(Value is string text) || text.IndexOf('\0') >= 0) return false;
            if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            {
                floatingPoint = false;
                return true;
            }
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                && !double.IsNaN(parsed) && !double.IsInfinity(parsed);
        }

        public XElement ToXElement()
        {
            if (!TryToXElement(out var result, out var error))
                throw new InvalidOperationException(error);
            return result;
        }

        internal bool TryToXElement(out XElement result, out string error)
        {
            result = null;
            string name = Name == null ? null : Extensions.SanitizeXmlText(Name);
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Each PRTG channel needs a name.";
                return false;
            }
            if (Mode.HasValue && !Enum.IsDefined(typeof(PrtgMode), Mode.Value))
            {
                error = $"Channel '{Name}' requires Absolute or Difference mode.";
                return false;
            }
            if (!TryGetMeasurement(out bool floatingPoint))
            {
                error = $"Channel '{Name}' requires a finite numeric measurement.";
                return false;
            }
            if (DecimalMode.HasValue && DecimalMode != 0 && DecimalMode != 1)
            {
                error = $"Channel '{Name}' requires decimal mode 0 (Auto) or 1 (All).";
                return false;
            }

            if (!ValidLimit(MinimumWarning) || !ValidLimit(MaximumWarning) ||
                !ValidLimit(MinimumError) || !ValidLimit(MaximumError))
            {
                error = $"Channel '{Name}' requires finite limits.";
                return false;
            }

            if (LimitMode.HasValue && LimitMode != 0 && LimitMode != 1)
            {
                error = $"Channel '{Name}' requires limit mode 0 (disabled) or 1 (enabled).";
                return false;
            }

            error = null;
            string decimalMode = DecimalMode == 0 ? "Auto" : DecimalMode == 1 ? "All" : null;
            result = new XElement("result", new XElement("channel", name))
                .AddElement("value", Value)
                .AddElement("float", floatingPoint ? (int?)1 : null)
                .AddElement("valueLookup", ValueLookupName)
                .AddElement("unit", Unit)
                .AddElement("customUnit", CustomUnit)
                .AddElement("limitMinWarning", MinimumWarning)
                .AddElement("limitMinError", MinimumError)
                .AddElement("limitMaxWarning", MaximumWarning)
                .AddElement("limitMaxError", MaximumError)
                .AddElement("limitWarningMsg", SensorResult.SensorText(LimitWarningMessage))
                .AddElement("limitErrorMsg", SensorResult.SensorText(LimitErrorMessage))
                .AddElement("limitMode", LimitMode)
                .AddElement("decimalMode", decimalMode)
                .AddElement("mode", Mode?.ToString())
                .AddElement("warning", Flag(Warning))
                .AddElement("showChart", Flag(ShowChart))
                .AddElement("showTable", Flag(ShowTable));
            return true;
        }

        public override string ToString() => ToXElement().ToString();
    }
}
