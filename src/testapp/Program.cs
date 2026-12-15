using Clc.Prtg;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace testapp
{
    class Program
    {
        static void Main(string[] args)
        {
            var foo = new List<Result>
            {
                new Result("test channel 1", "1.234", "foo.bar.baz", "ms", limitMinWarning: 1),
                new Result("test channel 1", "1.234", "foo.bar.baz")
            };

            var bar = foo.ToXml();
            var baz = bar;
        }
    }
}
