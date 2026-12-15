using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public static class Extensions
    {
        public static XElement AddElement(this XElement element, string name, object content)
        {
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
