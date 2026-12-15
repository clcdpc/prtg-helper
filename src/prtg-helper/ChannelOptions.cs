namespace Clc.Prtg
{
    /// <summary>PRTG channel units. Use Custom with a short custom unit label.</summary>
    public enum PrtgUnit
    {
        /// <summary>Bandwidth in bytes.</summary>
        BytesBandwidth,
        /// <summary>Disk space in bytes.</summary>
        BytesDisk,
        /// <summary>Temperature.</summary>
        Temperature,
        /// <summary>Percentage.</summary>
        Percent,
        /// <summary>Response time in milliseconds.</summary>
        TimeResponse,
        /// <summary>Duration in seconds.</summary>
        TimeSeconds,
        /// <summary>A custom label supplied by the channel.</summary>
        Custom,
        /// <summary>Number of items.</summary>
        Count,
        /// <summary>CPU load percentage.</summary>
        CPU,
        /// <summary>File size in bytes.</summary>
        BytesFile,
        /// <summary>Disk transfer speed.</summary>
        SpeedDisk,
        /// <summary>Network transfer speed.</summary>
        SpeedNet,
        /// <summary>Duration in hours.</summary>
        TimeHours
    }

    /// <summary>How PRTG interprets successive readings.</summary>
    public enum PrtgMode
    {
        /// <summary>Use the reported value directly.</summary>
        Absolute,
        /// <summary>Calculate the change since the previous reading.</summary>
        Difference
    }

    /// <summary>Initial decimal places setting.</summary>
    public enum PrtgDecimalMode
    {
        /// <summary>Let PRTG choose the precision.</summary>
        Auto = 0,
        /// <summary>Show all decimal places.</summary>
        All = 1
    }

    /// <summary>Initial channel limit setting.</summary>
    public enum PrtgLimitMode
    {
        /// <summary>Store thresholds without activating them.</summary>
        Disabled = 0,
        /// <summary>Activate the configured thresholds.</summary>
        Enabled = 1
    }
}
