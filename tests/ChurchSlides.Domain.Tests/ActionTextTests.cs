using System.Reflection;
using System.Text.Json.Serialization;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Tests;

/// <summary>The names the editor and the pending indicator show (ACT-043, C5.2a).</summary>
public class ActionTextTests
{
    private static IEnumerable<T> EveryKind<T>() =>
        typeof(T).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => (T)Activator.CreateInstance(a.DerivedType)!);

    [Fact]
    public void ACT_010_to_016_every_trigger_has_its_own_name()
    {
        var names = EveryKind<ActionTrigger>().Select(ActionText.Name).ToList();

        Assert.Equal(7, names.Count);
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Contains("Slide displayed", names);
        Assert.Contains("Timer expired", names);
    }

    [Fact]
    public void ACT_020_to_033_every_command_has_its_own_name()
    {
        var names = EveryKind<Command>().Select(ActionText.Name).ToList();

        Assert.Equal(14, names.Count);
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Contains("Next slide", names);
        Assert.Contains("Go to Show", names);
        Assert.Contains("Next Show", names);
        Assert.Contains("Previous Show", names);
        Assert.Contains("Start Timer", names);
    }
}
