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

        private string GetError()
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
                if (string.IsNullOrWhiteSpace(channel?.Name))
                    return "Each PRTG channel needs a name.";
                if (!names.Add(channel.Name.Trim()))
                    return $"Duplicate PRTG channel name: {channel.Name}";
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
            string error = GetError();
            if (error != null)
                root.AddElement("error", 1);
            else
                foreach (var channel in Channels)
                    root.Add(channel.ToXElement());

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

        private bool IsFloatingPoint()
        {
            if (Value is decimal || Value is double || Value is float) return true;
            // The legacy Result API also accepts numbers as invariant strings.
            return Value is string text &&
                !long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) &&
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        public XElement ToXElement()
        {
            return new XElement("result")
                .AddElement("channel", Name)
                .AddElement("value", Value)
                .AddElement("float", IsFloatingPoint() ? (int?)1 : null)
                .AddElement("valueLookup", ValueLookupName)
                .AddElement("unit", Unit)
                .AddElement("customUnit", CustomUnit)
                .AddElement("limitMinWarning", LimitMinWarning)
                .AddElement("limitMinError", LimitMinError)
                .AddElement("limitMaxWarning", LimitMaxWarning)
                .AddElement("limitMaxError", LimitMaxError)
                .AddElement("limitMode", LimitMode)
                .AddElement("decimalMode", DecimalMode);
        }

        public override string ToString() => ToXElement().ToString();
    }
}
