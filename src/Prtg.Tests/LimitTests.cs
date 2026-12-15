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

    [Theory]
    [InlineData(100)]
    [InlineData("100")]
    public void FractionalLimitsEnableFloatingPointForAbsoluteReadings(object value)
    {
        foreach (var channel in new[]
        {
            new Channel("Availability", value).WithWarningLimit(min: 99.9),
            new Channel("Availability", value).WithWarningLimit(max: 100.5),
            new Result("Availability", value).WithErrorLimit(min: 98.5),
            new Result("Availability", value).WithErrorLimit(max: 101.5)
        })
        {
            Assert.Equal("1", (string)channel.ToXElement().Element("float"));
            channel.Mode = PrtgMode.Absolute;
            var xml = XElement.Parse(new SensorResult { Channels = { channel } }.ToXml()).Element("result");
            Assert.Equal("1", (string)xml.Element("float"));
            Assert.Equal("100", (string)xml.Element("value"));
            Assert.Same(value, channel.Value);
        }
    }

    [Fact]
    public void CounterRateLimitsPreserveTheRawCounterType()
    {
        var counter = new Channel("Requests", long.MaxValue) { Mode = PrtgMode.Difference };
        counter.WithErrorLimit(max: 0.5);
        var xml = counter.ToXElement();
        Assert.Null(xml.Element("float"));
        Assert.Equal("9223372036854775807", (string)xml.Element("value"));
        Assert.Equal("0.5", (string)xml.Element("limitMaxError"));
        counter.Value = 15.5;
        Assert.Equal("1", (string)counter.ToXElement().Element("float"));
    }

    [Fact]
    public void ChangingTheLastFractionalBoundRestoresIntegerMode()
    {
        var channel = new Channel("Count", 15, limitMode: 0).WithWarningLimit(max: 18.5);
        Assert.Equal("1", (string)channel.ToXElement().Element("float"));
        channel.MaximumWarning = 3000000000d;
        Assert.Null(channel.ToXElement().Element("float"));
    }

    [Theory]
    [InlineData(2, 1, null, null)]
    [InlineData(2, null, 1, null)]
    [InlineData(2, null, null, 1)]
    [InlineData(null, 2, 1, null)]
    [InlineData(null, 2, null, 1)]
    [InlineData(null, null, 2, 1)]
    public void ContradictoryBoundsRejectTheWholeScan(int? minError, int? minWarning, int? maxWarning, int? maxError)
    {
        var invalid = new Result("Range", 1, limitMinError: minError, limitMinWarning: minWarning,
            limitMaxWarning: maxWarning, limitMaxError: maxError, limitMode: 1);
        var error = Assert.Throws<InvalidOperationException>(() => invalid.ToXElement());
        Assert.Contains("Range", error.Message);
        Assert.Contains("limit", error.Message);
        var xml = XElement.Parse(new List<Result> { new Result("Good", 1), invalid }.ToXml());
        Assert.Equal("1", (string)xml.Element("error"));
        Assert.Equal(error.Message, (string)xml.Element("text"));
        Assert.Empty(xml.Elements("result"));
    }

    [Fact]
    public void RepeatedUpdatesValidateTheFinalRangeAndAllowEqualBounds()
    {
        var channel = new Channel("Latency", 2.5).WithErrorLimit(min: 1.5, max: 4.5)
            .WithWarningLimit(min: 2.5).WithWarningLimit(max: 2.25);
        Assert.Throws<InvalidOperationException>(() => channel.ToXElement());
        channel.WithWarningLimit(max: 2.5).WithErrorLimit(min: 2.5, max: 2.5);
        Assert.Equal("2.5", (string)channel.ToXElement().Element("limitMaxError"));
    }

    [Fact]
    public void AutomaticModeEndsWhenTheLastBoundIsCleared()
    {
        var channel = new Result("Temperature", 20);
        channel.WithWarningLimit(min: 15.5, max: 30).WithErrorLimit(min: 10, max: 35.5);
        channel.MinimumWarning = null;
        channel.LimitMaxWarning = null;
        channel.LimitMinError = null;
        Assert.Equal(1, channel.LimitMode);
        Assert.Equal("1", (string)channel.ToXElement().Element("limitMode"));

        channel.MaximumError = null;
        Assert.Null(channel.LimitMode);
        Assert.Null(channel.ToXElement().Element("limitMode"));

        // Direct assignment preserves the legacy opt-in behavior.
        channel.LimitMinWarning = 15;
        Assert.Null(channel.LimitMode);
        channel.WithWarningLimit(max: 30);
        Assert.Equal(1, channel.LimitMode);
    }

    [Fact]
    public void ClearingViaLegacyAliasRemovesAutomaticModeAndFloatFlag()
    {
        var channel = new Channel("Count", 10).WithWarningLimit(max: 12.5);
        channel.LimitMaxWarning = null;
        var xml = XElement.Parse(new List<Channel> { channel }.ToXml()).Element("result");
        Assert.Null(xml.Element("limitMode"));
        Assert.Null(xml.Element("float"));
        Assert.Null(xml.Element("limitMaxWarning"));
    }

    [Theory]
    [InlineData(PrtgLimitMode.Enabled, "1")]
    [InlineData(PrtgLimitMode.Disabled, "0")]
    public void ExplicitModeSurvivesClearingAllBounds(PrtgLimitMode mode, string expected)
    {
        var before = new Channel("Before", 10, limitMode: (int)mode).WithErrorLimit(min: 5);
        var after = new Channel("After", 10).WithErrorLimit(min: 5).WithLimitMode(mode);
        foreach (var channel in new[] { before, after })
        {
            channel.MinimumError = null;
            Assert.Equal((int)mode, channel.LimitMode);
            Assert.Equal(expected, (string)channel.ToXElement().Element("limitMode"));
        }
    }

    [Fact]
    public void ExplicitlyUnsettingModeOmitsItUntilTheNextFluentLimit()
    {
        var channel = new Channel("Count", 10).WithWarningLimit(max: 12);
        channel.LimitMode = null;
        Assert.Null(channel.ToXElement().Element("limitMode"));
        channel.WithErrorLimit(max: 15);
        Assert.Equal(1, channel.LimitMode);
        channel.MaximumWarning = null;
        channel.LimitMaxError = null;
        Assert.Null(channel.LimitMode);
    }
}
