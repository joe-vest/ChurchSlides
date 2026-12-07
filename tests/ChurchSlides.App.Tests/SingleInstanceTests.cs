namespace ChurchSlides.App.Tests;

/// <summary>A second start brings the running copy to the front instead of a message (ARCH 4.3 step 1, C9.1 decision 5).</summary>
public class SingleInstanceTests
{
    [Fact]
    public void SingleInstance_second_copy_signals_the_first()
    {
        var name = "ChurchSlidesTest." + Guid.NewGuid().ToString("N");
        using var activated = new SemaphoreSlim(0);

        var first = SingleInstance.Claim(() => activated.Release(), name);
        Assert.NotNull(first);
        using (first)
        {
            Assert.Null(SingleInstance.Claim(() => Assert.Fail("the second copy is not the one woken"), name));
            Assert.True(activated.Wait(TimeSpan.FromSeconds(5)));

            Assert.Null(SingleInstance.Claim(() => { }, name)); // and again: the wait repeats
            Assert.True(activated.Wait(TimeSpan.FromSeconds(5)));
        }

        using var after = SingleInstance.Claim(() => { }, name); // released on dispose
        Assert.NotNull(after);
    }
}
