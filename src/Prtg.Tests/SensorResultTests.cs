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
}
