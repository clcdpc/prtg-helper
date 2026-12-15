using System.Collections.Generic;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public sealed class SensorResult
    {
        public bool Error { get; set; }
        public string Text { get; set; }
        public List<Channel> Channels { get; set; } = new List<Channel>();

        public override string ToString()
        {
            var root = new XElement("prtg");
            // PRTG discards all measurements when a sensor reports an error.
            if (Error || Channels == null || Channels.Count == 0)
            {
                root.AddElement("error", 1);
                root.AddElement("text", string.IsNullOrWhiteSpace(Text)
                    ? (Error ? "Sensor check failed." : "No channels returned.") : Text);
            }
            else
            {
                foreach (var channel in Channels)
                    root.Add(channel.ToXElement());
                root.AddElement("text", Text);
            }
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

        public XElement ToXElement()
        {
            return new XElement("result")
                .AddElement("channel", Name)
                .AddElement("value", Value)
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
