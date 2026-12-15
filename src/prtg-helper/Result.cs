using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public class Result
    {
        public bool Error { get; set; }
        public string Text { get; set; }
        public List<Channel> Channels { get; set; }

        public override string ToString()
        {
            var prtgElement = new XElement("prtg");
            prtgElement.AddElement("error", Error ? 1 : 0);
            prtgElement.AddElement("text", Text);
            Channels.ForEach(r => prtgElement.Add(r.ToXElement()));
            return new XDocument(prtgElement).ToString();
        }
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
        public int? Error { get; set; }

        public Channel()
        {

        }

        public Channel(string channel, object value, string customUnit = null, string valueLookupName = null, string unit = null, int? limitMinWarning = null, int? limitMinError = null, int? limitMaxWarning = null, int? limitMaxError = null, int? decimalMode = null, int? limitMode = null)
        {
            Name = channel;
            Value = value;
            ValueLookupName = valueLookupName;
            Unit = unit;
            CustomUnit = customUnit;
            LimitMinWarning = limitMinWarning;
            LimitMinError = limitMinError;
            LimitMaxWarning = limitMaxWarning;
            DecimalMode = decimalMode;
            LimitMode = limitMode;
        }

        public XElement ToXElement()
        {
            var resultElement = new XElement("result")
                .AddElement("channel", Name)
                .AddElement("value", Value)
                .AddElement("valueLookup", ValueLookupName)
                .AddElement("unit", Unit)
                .AddElement("customUnit", CustomUnit)
                .AddElement("limitMinWarning", LimitMinWarning)
                .AddElement("limitMinError", LimitMinError)
                .AddElement("limitMaxWarning", LimitMaxWarning)
                .AddElement("limitMaxError", LimitMaxError)
                .AddElement("decimalMode", DecimalMode);

            return resultElement;
        }

        public override string ToString() => ToXElement().ToString();
    }
}
