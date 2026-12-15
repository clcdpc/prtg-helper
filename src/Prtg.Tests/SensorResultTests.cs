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
}
