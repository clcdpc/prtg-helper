using Clc.Prtg;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

public class ChannelTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\0\v")]
    public void StandaloneAndSensorRejectMissingNamesAfterXmlCleanup(string name)
    {
        var channel = new Channel(name, 1);
        var error = Assert.Throws<InvalidOperationException>(() => channel.ToXElement());
        Assert.Throws<InvalidOperationException>(() => new Result(name, 1).ToString());
        var xml = XElement.Parse(new List<Channel> { new Channel("Good", 2), channel }.ToXml());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Equal(error.Message, (string)xml.Element("text"));
        Assert.Empty(xml.Elements("result"));
    }

    [Theory]
    [InlineData("Server\r\nLatency", "Server\nLatency")]
    [InlineData("Server\rLatency", "Server\nLatency")]
    [InlineData("Server\rLatency", "Server\r\nLatency")]
    [InlineData(" Server\vA\r\nLatency ", "server a\nlatency")]
    public void DuplicateNamesAfterXmlLineEndingNormalizationFailTheScan(string first, string second)
    {
        var sensor = new SensorResult();
        sensor.AddChannel(first, 1);
        sensor.AddChannel(second, 2);
        var legacy = new List<Result> { new Result(first, 1), new Result(second, 2) };

        foreach (string output in new[] { sensor.ToXml(), legacy.ToXml() })
        {
            var xml = XElement.Parse(output);
            Assert.Equal("1", (string)xml.Element("error"));
            Assert.Contains("Duplicate PRTG channel name", (string)xml.Element("text"));
            Assert.Empty(xml.Elements("result"));
        }
    }

    [Fact]
    public void LineEndingComparisonPreservesDistinctNamesAndOriginalInput()
    {
        var sensor = new SensorResult();
        var channel = sensor.AddChannel("Server\r\nLatency", 1);
        sensor.AddChannel("Server\r\r\nLatency", 2);
        sensor.AddChannel("Server Latency", 3);

        var xml = XElement.Parse(sensor.ToXml());
        Assert.Equal(new[] { "Server\nLatency", "Server\n\nLatency", "Server Latency" },
            xml.Elements("result").Select(result => (string)result.Element("channel")));
        Assert.Equal("Server\r\nLatency", channel.Name);
    }

    [Fact]
    public void SensorHelpersKeepTheExistingXmlContract()
    {
        var sensor = new SensorResult();
        var channel = sensor.AddChannel("Latency", 120);
        channel.CustomUnit = "ms";
        Assert.Same(channel, Assert.Single(sensor.Channels));
        Assert.Equal(new List<Channel> { new Channel("Latency", 120, "ms") }.ToXml(), sensor.ToXml());
        Assert.Equal(sensor.ToString(), sensor.ToXml());
        Assert.True(XNode.DeepEquals(XElement.Parse("<result><channel>Latency</channel><value>120</value><customUnit>ms</customUnit></result>"),
            channel.ToXElement()));
    }

    [Fact]
    public void FailureFactorySuppressesAnyMeasurements()
    {
        var sensor = SensorResult.Failure("A & B #1");
        sensor.AddChannel("Ignored", 1);
        Assert.True(sensor.Error);
        var xml = XElement.Parse(sensor.ToXml());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Equal("A & B  1", (string)xml.Element("text"));
        Assert.Empty(xml.Elements("result"));
    }

    [Fact]
    public void WarningRetainsMeasurementsAndVisibilityIsOptIn()
    {
        var sensor = new SensorResult { Text = "High latency" };
        var latency = sensor.AddChannel("Latency", 230, PrtgUnit.TimeResponse);
        latency.Warning = true;
        latency.ShowChart = false;
        latency.ShowTable = true;
        var count = sensor.AddChannel("Requests", 20, PrtgUnit.Count);
        count.Warning = false;
        count.ShowChart = true;
        count.ShowTable = false;
        var xml = XElement.Parse(sensor.ToXml());
        Assert.Null(xml.Element("error"));
        Assert.Equal("High latency", (string)xml.Element("text"));
        var results = xml.Elements("result").ToArray();
        Assert.Equal(new[] { "230", "20" }, results.Select(r => (string)r.Element("value")));
        Assert.Equal(new[] { "TimeResponse", "Count" }, results.Select(r => (string)r.Element("unit")));
        Assert.Equal(new[] { "1", "0" }, results.Select(r => (string)r.Element("warning")));
        Assert.Equal(new[] { "0", "1" }, results.Select(r => (string)r.Element("showChart")));
        Assert.Equal(new[] { "1", "0" }, results.Select(r => (string)r.Element("showTable")));
    }

    [Theory]
    [InlineData(PrtgMode.Absolute, "Absolute")]
    [InlineData(PrtgMode.Difference, "Difference")]
    public void TypedModesAlsoWorkForLegacyResults(PrtgMode mode, string expected)
    {
        var result = new Result("Counter", 32, "lookup") { Mode = mode };
        result.WithUnit(PrtgUnit.CPU).WithDecimalMode(PrtgDecimalMode.All).WithLimitMode(PrtgLimitMode.Disabled);
        var xml = XElement.Parse(new List<Result> { result }.ToXml()).Element("result");
        Assert.Equal("CPU", (string)xml.Element("unit"));
        Assert.Equal("lookup", (string)xml.Element("valueLookup"));
        Assert.Equal(expected, (string)xml.Element("mode"));
        Assert.Equal("All", (string)xml.Element("decimalMode"));
        Assert.Equal("0", (string)xml.Element("limitMode"));
    }

    [Fact]
    public void UndefinedTypedUnitDoesNotAddAChannel()
    {
        var sensor = new SensorResult();
        Assert.Throws<ArgumentOutOfRangeException>(() => sensor.AddChannel("Test", 1, (PrtgUnit)999));
        Assert.Empty(sensor.Channels);
    }

    [Fact]
    public void UndefinedModesRejectTheWholeScan()
    {
        foreach (var channel in new[]
        {
            new Channel("Bad", 1) { Mode = (PrtgMode)9 },
            new Channel("Bad", 1).WithDecimalMode((PrtgDecimalMode)9),
            new Channel("Bad", 1).WithLimitMode((PrtgLimitMode)9)
        })
        {
            Assert.Throws<InvalidOperationException>(() => channel.ToXElement());
            var sensor = new SensorResult { Channels = { new Channel("Good", 2), channel } };
            var xml = XElement.Parse(sensor.ToXml());
            Assert.Equal("1", (string)xml.Element("error"));
            Assert.Contains("Bad", (string)xml.Element("text"));
            Assert.Empty(xml.Elements("result"));
        }
    }
}
