using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Clc.Prtg
{
    /// <summary>XML helpers for PRTG channels and legacy result lists.</summary>
    public static class Extensions
    {
        internal static string SanitizeXmlText(string text)
        {
            char[] cleaned = null;
            for (int i = 0; i < text.Length; i++)
            {
                if (XmlConvert.IsXmlChar(text[i])) continue;
                // Valid supplementary characters occupy two UTF-16 code units.
                if (char.IsSurrogatePair(text, i))
                {
                    i++;
                    continue;
                }

                if (cleaned == null) cleaned = text.ToCharArray();
                cleaned[i] = ' ';
            }
            return cleaned == null ? text : new string(cleaned);
        }

        /// <summary>Adds a non-null child value, replacing invalid XML characters in strings with spaces.</summary>
        public static XElement AddElement(this XElement element, string name, object content)
        {
            if (content is string text) content = SanitizeXmlText(text);
            if (content != null)
                element.Add(new XElement(name, content));
            return element;
        }

        /// <summary>Returns the complete sensor XML for a list of legacy results.</summary>
        public static string ToXml(this List<Result> results) =>
            new SensorResult { Channels = results.Cast<Channel>().ToList() }.ToXml();

        /// <summary>Returns the complete sensor XML for a list of channels.</summary>
        public static string ToXml(this List<Channel> results) =>
            new SensorResult { Channels = results }.ToXml();
    }
}
