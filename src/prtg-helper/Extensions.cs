using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public static class Extensions
    {
        private static string SanitizeXmlText(string text)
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

        public static XElement AddElement(this XElement element, string name, object content)
        {
            if (content is string text) content = SanitizeXmlText(text);
            if (content != null)
                element.Add(new XElement(name, content));
            return element;
        }

        public static string ToXml(this List<Result> results) =>
            new SensorResult { Channels = results.Cast<Channel>().ToList() }.ToString();

        public static string ToXml(this List<Channel> results) =>
            new SensorResult { Channels = results }.ToString();
    }
}
