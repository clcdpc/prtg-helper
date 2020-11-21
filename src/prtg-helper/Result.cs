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
        public string Channel { get; set; }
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

        public Result()
        {

        }

        public Result(string channel, object value, string valueLookupName = null, string unit = null, string customUnit = null, int? limitMinWarning = null, int? limitMinError = null, int? limitMaxWarning = null, int? limitMaxError = null, int? decimalMode = null, int? limitMode = null)
        {
            Channel = channel;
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
                .AddElement("channel", Channel)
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
    }
}
