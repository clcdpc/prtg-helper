using Clc.Prtg;
using System;
using System.Collections.Generic;

namespace testapp
{
    class Program
    {
        static void Main()
        {
            var results = new List<Result>
            {
                new Result("API latency", 1.234m, customUnit: "ms", limitMaxWarning: 100, limitMode: 1),
                new Result("Search latency", 25, customUnit: "ms")
            };

            Console.WriteLine(results.ToXml());
        }
    }
}
