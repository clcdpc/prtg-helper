using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Clc.Prtg
{
    public static class Extensions
    {
        public static XElement AddElement(this XElement element, string name, object content)
        {
            if (content != null)
            {
                element.Add(new XElement(name, content));
            }

            return element;
        }

        public static string ToXml(this List<Channel> results)
        {
            var prtgElement = new XElement("prtg");
            results.ForEach(r => prtgElement.Add(r.ToXElement()));
            return new XDocument(prtgElement).ToString();
        }
    }
}
