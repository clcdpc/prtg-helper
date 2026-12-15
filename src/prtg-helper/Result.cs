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
                if (string.IsNullOrWhiteSpace(name))
                    return "Each PRTG channel needs a name.";
                if (!names.Add(name.Trim()))
                    return $"Duplicate PRTG channel name: {name}";
                root.Add(measurement);
            }
            return null;
        }

        private static string SensorText(string text)
        {
            // PRTG stops displaying a message at the first number sign.
            text = text?.Replace('#', ' ');
            if (text == null || text.Length <= MaxTextLength) return text;
            int end = MaxTextLength - 1;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            return text.Substring(0, end) + "\u2026";
        }

        public override string ToString()
        {
            var root = new XElement("prtg");
            // PRTG discards all measurements when a sensor reports an error.
            string error = BuildResults(root);
            if (error != null)
                root = new XElement("prtg", new XElement("error", 1));

            root.AddElement("text", SensorText(error ?? Text));
            return root.ToString();
        }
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
        public int? LimitMinWarning { get; set; }
        public int? LimitMinError { get; set; }
        public int? LimitMaxWarning { get; set; }
        public int? LimitMaxError { get; set; }
        /// <summary>0 selects Auto, 1 selects All, and null uses the PRTG default.</summary>
        public int? DecimalMode { get; set; }
        public int? LimitMode { get; set; }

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

            if (LimitMode.HasValue && LimitMode != 0 && LimitMode != 1)
            {
                error = $"Channel '{Name}' requires limit mode 0 (disabled) or 1 (enabled).";
                return false;
            }

            error = null;
            string decimalMode = DecimalMode == 0 ? "Auto" : DecimalMode == 1 ? "All" : null;
            result = new XElement("result")
                .AddElement("channel", Name)
                .AddElement("value", Value)
                .AddElement("float", floatingPoint ? (int?)1 : null)
                .AddElement("valueLookup", ValueLookupName)
                .AddElement("unit", Unit)
                .AddElement("customUnit", CustomUnit)
                .AddElement("limitMinWarning", LimitMinWarning)
                .AddElement("limitMinError", LimitMinError)
                .AddElement("limitMaxWarning", LimitMaxWarning)
                .AddElement("limitMaxError", LimitMaxError)
                .AddElement("limitMode", LimitMode)
                .AddElement("decimalMode", decimalMode);
            return true;
        }

        public override string ToString() => ToXElement().ToString();
    }
}
