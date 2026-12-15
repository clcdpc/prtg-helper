using Clc.Prtg;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

public class SensorResultTests
{
    [Fact]
    public void ErrorWithoutChannelsProducesMessage()
    {
        var sensor = new SensorResult { Error = true, Text = "Server A & B failed" };
        var xml = XElement.Parse(sensor.ToString());
        Assert.Equal("1", xml.Element("error").Value);
        Assert.Equal(sensor.Text, xml.Element("text").Value);
        Assert.Empty(xml.Elements("result"));
    }

    [Fact]
    public void ErrorSuppressesMeasurements()
    {
        var sensor = new SensorResult { Error = true, Channels = { new Channel("First", 123) } };
        var xml = XElement.Parse(sensor.ToString());
        Assert.Empty(xml.Elements("result"));
        Assert.NotEmpty(xml.Element("text").Value);
    }

    [Fact]
    public void EmptySuccessIsAnError()
    {
        Assert.Equal("1", XElement.Parse(new SensorResult().ToString()).Element("error").Value);
    }

    [Fact]
    public void ChannelLimitsAndUnitsSurviveSerialization()
    {
        var channels = new List<Channel>
        {
            new Channel("A & B", 150, "ms", limitMaxError: 120, limitMode: 1),
            new Channel("Second", 10, limitMode: 0)
        };
        var xml = XElement.Parse(channels.ToXml());
        Assert.Null(xml.Element("error"));
        var results = xml.Elements("result").ToList();
        Assert.Equal(2, results.Count);
        Assert.Equal("A & B", results[0].Element("channel").Value);
        Assert.Equal("150", results[0].Element("value").Value);
        Assert.Equal("ms", results[0].Element("customUnit").Value);
        Assert.Equal("120", results[0].Element("limitMaxError").Value);
        Assert.Equal("1", results[0].Element("limitMode").Value);
        Assert.Equal("0", results[1].Element("limitMode").Value);
    }

    [Fact]
    public void OriginalResultConstructorKeepsArgumentOrder()
    {
        var results = new List<Result> { new Result("first", 2, "lookup", "Custom", "ms") };
        results[0].Channel = "updated";
        var xml = XElement.Parse(results.ToXml()).Element("result");
        Assert.Equal("updated", xml.Element("channel").Value);
        Assert.Equal("lookup", xml.Element("valueLookup").Value);
        Assert.Equal("Custom", xml.Element("unit").Value);
        Assert.Equal("ms", xml.Element("customUnit").Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MessagesRespectPrtgTextLimits(bool error)
    {
        var sensor = new SensorResult
        {
            Error = error,
            Text = "A#B" + new string('x', 1995) + "\U0001F680" + "tail",
            Channels = { new Channel("First", 123) }
        };
        var xml = XElement.Parse(sensor.ToString());
        var text = xml.Element("text").Value;
        Assert.DoesNotContain("#", text);
        Assert.Contains("B", text);
        Assert.InRange(text.Length, 1998, 2000);
        Assert.DoesNotContain('\uFFFD', text);
        Assert.EndsWith("\u2026", text, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ExactlyTwoThousandCharactersRemainIntact()
    {
        var sensor = new SensorResult { Error = true, Text = new string('x', 2000) };
        Assert.Equal(sensor.Text, XElement.Parse(sensor.ToString()).Element("text").Value);
    }

    [Fact]
    public void FractionalMeasurementsUseFloatingPointMode()
    {
        foreach (object value in new object[] { 1.25m, 1.25f, 1.25d, "1.25" })
        {
            var xml = new Channel("Latency", value, "ms").ToXElement();
            Assert.Equal("1.25", xml.Element("value").Value);
            Assert.Equal("1", (string)xml.Element("float"));
        }
        Assert.Null(new Channel("Count", 2L).ToXElement().Element("float"));
        Assert.Null(new Result("Count", "2").ToXElement().Element("float"));
    }

    [Theory]
    [InlineData(50)]
    [InlineData(51)]
    public void OversizedScansFailWithoutTruncatingChannels(int count)
    {
        var sensor = new SensorResult();
        for (int i = 0; i < count; i++)
            sensor.Channels.Add(new Channel("Channel " + i, i));
        var xml = XElement.Parse(sensor.ToString());
        if (count == 50)
        {
            Assert.Null(xml.Element("error"));
            Assert.Equal(50, xml.Elements("result").Count());
        }
        else
        {
            Assert.Equal("1", (string)xml.Element("error"));
            Assert.Contains("50", xml.Element("text").Value);
            Assert.Empty(xml.Elements("result"));
        }
    }

    [Theory]
    [InlineData("first")]
    [InlineData(" FIRST ")]
    [InlineData(" ")]
    public void InvalidChannelNamesReturnAnError(string second)
    {
        var sensor = new SensorResult { Channels = { new Channel("First", 1), new Channel(second, 2) } };
        var xml = XElement.Parse(sensor.ToString());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Empty(xml.Elements("result"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("n/a")]
    [InlineData("1,25")]
    [InlineData("NaN")]
    [InlineData("-Infinity")]
    [InlineData("1e999")]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(true)]
    public void InvalidMeasurementsFailTheScanWithoutPartialOutput(object value)
    {
        var invalid = new Channel("Latency", value);
        var sensor = new SensorResult { Channels = { new Channel("Count", 2), invalid } };
        var xml = XElement.Parse(sensor.ToString());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Contains("Latency", xml.Element("text").Value);
        Assert.Empty(xml.Elements("result"));
        Assert.Throws<System.InvalidOperationException>(() => invalid.ToXElement());
    }

    [Theory]
    [InlineData(0, "Auto")]
    [InlineData(1, "All")]
    [InlineData(null, null)]
    public void DecimalModeUsesPrtgNamesForBothApis(int? mode, string expected)
    {
        var channel = new Channel("Time", 2.5, decimalMode: mode);
        Assert.Equal(expected, (string)channel.ToXElement().Element("decimalMode"));
        var legacy = new List<Result> { new Result("Time", "2.5", decimalMode: mode) };
        var xml = XElement.Parse(legacy.ToXml());
        Assert.Equal(expected, (string)xml.Element("result").Element("decimalMode"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void UnsupportedDecimalModesAreRejected(int mode)
    {
        var channel = new Channel("Time", 2.5, decimalMode: mode);
        var xml = XElement.Parse(new List<Channel> { channel }.ToXml());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Contains("Time", xml.Element("text").Value);
        Assert.Empty(xml.Elements("result"));
        Assert.Throws<System.InvalidOperationException>(() => channel.ToXElement());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void UnsupportedLimitModesRejectTheEntireScanForBothApis(int mode)
    {
        var invalid = new Channel("Time", 2, limitMode: mode);
        var legacy = new Result("Time", 2, limitMode: mode);
        foreach (var output in new[]
        {
            new List<Channel> { new Channel("Count", 1), invalid }.ToXml(),
            new List<Result> { new Result("Count", 1), legacy }.ToXml()
        })
        {
            var xml = XElement.Parse(output);
            Assert.Equal("1", (string)xml.Element("error"));
            Assert.Empty(xml.Elements("result"));
            Assert.Contains("Time", xml.Element("text").Value);
            Assert.Contains("limit mode", xml.Element("text").Value);
        }
        Assert.Throws<System.InvalidOperationException>(() => invalid.ToXElement());
        Assert.Throws<System.InvalidOperationException>(() => legacy.ToString());
    }

    [Fact]
    public void XmlReplacesInvalidCharactersAndPreservesValidUnicode()
    {
        const string original = "A\vB\0C\uFFFFD\uD800E\uDC00F\t\n&\U0001F680";
        const string expected = "A B C D E F\t\n&\U0001F680";
        var channel = new Channel(original, 1, original, original, original);
        var sensor = new SensorResult { Text = original, Channels = { channel } };
        var xml = XElement.Parse(sensor.ToString());
        Assert.Equal(expected, (string)xml.Element("text"));
        var result = Assert.Single(xml.Elements("result"));
        foreach (var name in new[] { "channel", "customUnit", "valueLookup", "unit" })
            Assert.Equal(expected, (string)result.Element(name));
        Assert.Equal(expected, (string)XElement.Parse(channel.ToString()).Element("channel"));
        Assert.Equal(original, channel.Name);
    }

    [Fact]
    public void ErrorsStayReadableWhenTheirTextContainsInvalidXml()
    {
        var failure = new SensorResult { Error = true, Text = "Main\vLibrary #1" };
        var xml = XElement.Parse(failure.ToString());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Equal("Main Library  1", (string)xml.Element("text"));
        Assert.Empty(xml.Elements("result"));
    }

    [Theory]
    [InlineData("Main\vLibrary")]
    [InlineData("\0")]
    public void NamesMustStayDistinctAndNonblankAfterXmlCleanup(string name)
    {
        var channels = new List<Channel> { new Channel("Main Library", 1), new Channel(name, 2) };
        var xml = XElement.Parse(channels.ToXml());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Empty(xml.Elements("result"));
        Assert.False(string.IsNullOrWhiteSpace((string)xml.Element("text")));
    }

    [Fact]
    public void FiniteValuesKeepPrecisionAndUseInvariantFormatting()
    {
        var original = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            var channels = new List<Channel>
            {
                new Channel("Zero", 0),
                new Channel("Negative", -1.25m),
                new Channel("Exponent", "1.25e-2"),
                new Channel("Large", long.MaxValue)
            };
            var entries = XElement.Parse(channels.ToXml()).Elements("result").ToList();
            Assert.Equal(new[] { "0", "-1.25", "1.25e-2", "9223372036854775807" },
                entries.Select(entry => (string)entry.Element("value")));
            Assert.Equal(new[] { null, "1", "1", null },
                entries.Select(entry => (string)entry.Element("float")));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = original;
        }
    }
}
