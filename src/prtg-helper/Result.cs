using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace prtg_helper
{
    public class Result
    {
        public string Channel { get; set; }
        public string Value { get; set; }
        public string ValueLookupName { get; set; }
        public string Unit { get; set; }
        public string CustomUnit { get; set; }
        public int LimitMinWarning { get; set; }
        public int LimitMinError { get; set; }
        public int LimitMaxWarning { get; set; }
        public int LimitMaxError { get; set; }
        public int DecimalMode { get; set; }
        public int LimitMode { get; set; }
    }
}
