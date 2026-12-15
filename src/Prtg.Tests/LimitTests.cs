using Clc.Prtg;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using Xunit;

public class LimitTests
{
    [Fact]
    public void FractionalLimitsAndMessagesUsePrtgXmlUnderOtherCultures()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            var sensor = new SensorResult();
            var channel = sensor.AddChannel("Temperature", 1.25, PrtgUnit.Temperature)
                .WithWarningLimit(min: -2.25, max: 3.5, message: "A & B <low>")
                .WithErrorLimit(min: -5.75, max: 6.125, message: "Check\vprobe #1");
            Assert.Same(channel, Assert.Single(sensor.Channels));
            var xml = XElement.Parse(sensor.ToXml()).Element("result");
            Assert.Equal("-2.25", (string)xml.Element("limitMinWarning"));
            Assert.Equal("3.5", (string)xml.Element("limitMaxWarning"));
            Assert.Equal("-5.75", (string)xml.Element("limitMinError"));
            Assert.Equal("6.125", (string)xml.Element("limitMaxError"));
            Assert.Equal("A & B <low>", (string)xml.Element("limitWarningMsg"));
            Assert.Equal("Check probe  1", (string)xml.Element("limitErrorMsg"));
            Assert.Equal("1", (string)xml.Element("limitMode"));
            Assert.Null(xml.Element("warning"));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void PartialUpdatesKeepOtherBoundsAndRespectExplicitLimitMode()
    {
        var channel = new Channel("Availability", 99.95)
            .WithLimitMode(PrtgLimitMode.Disabled)
            .WithWarningLimit(min: 99.9, message: "Low")
            .WithWarningLimit(max: 100)
            .WithErrorLimit(min: 99);
        var xml = channel.ToXElement();
        Assert.Equal("99.9", (string)xml.Element("limitMinWarning"));
        Assert.Equal("100", (string)xml.Element("limitMaxWarning"));
        Assert.Equal("99", (string)xml.Element("limitMinError"));
        Assert.Equal("Low", (string)xml.Element("limitWarningMsg"));
        Assert.Null(xml.Element("limitMaxError"));
        Assert.Null(xml.Element("limitErrorMsg"));
        Assert.Equal("0", (string)xml.Element("limitMode"));
    }

    [Fact]
    public void LegacyAndFractionalLimitsShareOneValuePerBound()
    {
        var legacy = new Result("Latency", 12, null, "Custom", "ms", 1, 0, 50, 60);
        Assert.Equal(1d, legacy.MinimumWarning);
        Assert.Equal(0d, legacy.MinimumError);
        Assert.Equal(50d, legacy.MaximumWarning);
        Assert.Equal(60d, legacy.MaximumError);
        legacy.WithWarningLimit(max: 48.5).WithErrorLimit(max: 55);
        Assert.Null(legacy.LimitMaxWarning);
        Assert.Equal(55, legacy.LimitMaxError);
        legacy.LimitMaxWarning = 49;
        legacy.LimitMaxError = null;
        var xml = XElement.Parse(new List<Result> { legacy }.ToXml()).Element("result");
        Assert.Equal("49", (string)xml.Element("limitMaxWarning"));
        Assert.Null(xml.Element("limitMaxError"));
        Assert.Equal("1", (string)xml.Element("limitMinWarning"));
        Assert.Equal("0", (string)xml.Element("limitMinError"));
        Assert.Null(xml.Element("float"));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NonFiniteLimitsFailTheWholeScan(double value)
    {
        foreach (var channel in new[]
        {
            new Channel("Bad", 1).WithWarningLimit(min: value),
            new Channel("Bad", 1).WithWarningLimit(max: value),
            new Channel("Bad", 1).WithErrorLimit(min: value),
            new Channel("Bad", 1).WithErrorLimit(max: value)
        })
        {
            Assert.Throws<InvalidOperationException>(() => channel.ToXElement());
            var xml = XElement.Parse(new SensorResult { Channels = { new Channel("Good", 2), channel } }.ToXml());
            Assert.Equal("1", (string)xml.Element("error"));
            Assert.Contains("Bad", (string)xml.Element("text"));
            Assert.Empty(xml.Elements("result"));
        }
    }

    [Fact]
    public void EmptyLimitCallsDoNotEnableLimits()
    {
        var channel = new Channel("Count", 1);
        Assert.Throws<ArgumentException>(() => channel.WithWarningLimit());
        Assert.Throws<ArgumentException>(() => channel.WithErrorLimit(message: "No bound"));
        Assert.Null(channel.LimitMode);
    }
}
