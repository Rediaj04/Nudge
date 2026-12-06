using System.IO;

namespace Nudge.Tests;

public class MacroFileTests
{
    private static MacroFile Sample() => new()
    {
        Name = "demo",
        Events =
        {
            new MacroEvent { Delay = 120, Kind = MacroEventKind.Move, X = 10, Y = 20 },
            new MacroEvent { Delay = 0, Kind = MacroEventKind.KeyDown, Data = 65 },
        },
    };

    [Fact]
    public void RoundTripKeepsEventsAndMetadata()
    {
        string json = MacroFile.Serialize(Sample());

        var copy = MacroFile.Deserialize(json);

        Assert.Equal(MacroFile.FormatName, copy.Format);
        Assert.Equal("demo", copy.Name);
        Assert.Equal(2, copy.Events.Count);
        Assert.Equal(MacroEventKind.Move, copy.Events[0].Kind);
        Assert.Equal(10, copy.Events[0].X);
        Assert.Equal(65, copy.Events[1].Data);
    }

    [Fact]
    public void SavesAndLoadsFromDisk()
    {
        string path = Path.Combine(Path.GetTempPath(), $"nudge-macro-{Guid.NewGuid():N}.nudge");

        try
        {
            MacroFile.Save(path, Sample());
            var copy = MacroFile.Load(path);

            Assert.Equal("demo", copy.Name);
            Assert.Equal(2, copy.Events.Count);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void RejectsJsonThatIsNotANudgeMacro()
    {
        Assert.Throws<InvalidDataException>(() => MacroFile.Deserialize("{\"name\":\"x\"}"));
    }

    [Fact]
    public void RejectsMalformedJson()
    {
        Assert.Throws<InvalidDataException>(() => MacroFile.Deserialize("{not json"));
    }

    [Fact]
    public void RejectsUnknownEventKind()
    {
        string json = MacroFile.Serialize(new MacroFile
        {
            Events = { new MacroEvent { Kind = (MacroEventKind)99 } },
        });

        Assert.Throws<InvalidDataException>(() => MacroFile.Deserialize(json));
    }

    [Fact]
    public void ClampsNegativeDelayAndFillsEmptyName()
    {
        string json = MacroFile.Serialize(new MacroFile
        {
            Name = "  ",
            Events = { new MacroEvent { Delay = -25, Kind = MacroEventKind.KeyUp } },
        });

        var copy = MacroFile.Deserialize(json);

        Assert.Equal("Macro", copy.Name);
        Assert.Equal(0, copy.Events[0].Delay);
    }
}
