using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// A real <see cref="FolderLibrary"/> in a temp folder, deleted afterwards. Ids are small numbers. Slide n's only text
/// box has Id n too, so a <see cref="RenderModel"/> can be told apart by <see cref="Slide(RenderModel?)"/>.
/// </summary>
internal sealed class TestLibrary : IDisposable
{
    public TestLibrary()
    {
        Root = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", Guid.NewGuid().ToString("N"));
        Library = new FolderLibrary(Root);
    }

    public string Root { get; }
    public FolderLibrary Library { get; }

    public static Id<T> I<T>(int n) => new(Guid.Parse($"00000000-0000-0000-0000-{n:D12}"));

    public static Id<Template> TemplateId => I<Template>(1);

    public static Id<Category> CategoryId => I<Category>(2);

    /// <summary>"S7" for slide 7's model, "black" for none.</summary>
    public static string Slide(RenderModel? model) =>
        model is null ? "black" : "S" + N(model.TextBoxes[0].SourceId!.Value);

    /// <summary>The number <see cref="I{T}"/> made the Id from.</summary>
    public static int N<T>(Id<T> id) => int.Parse(id.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture);

    public static Template Template() => new()
    {
        Id = TemplateId,
        Name = "Plain",
        Background = new Background { Kind = MediaKind.SolidColor, ColorHex = "#000000" },
        Boxes =
        [
            new TemplateBox { Name = "Body", Geometry = new RectRelative(0.1, 0.1, 0.8, 0.7) },
            new TemplateBox { Name = "Copyright", Geometry = new RectRelative(0.1, 0.85, 0.8, 0.1), IsCopyrightBox = true },
        ],
    };

    public static Show Show(int id, params int[] slides) => new()
    {
        Id = I<Show>(id),
        Title = $"Show {id}",
        Kind = ShowKind.Song,
        CategoryId = CategoryId,
        DefaultTemplateId = TemplateId,
        CopyrightPlacement = CopyrightPlacement.FirstSlide,
        Metadata = new SongMetadata { Authors = "Someone", Copyright = "2020" },
        Slides = [.. slides.Select(n => Slide(n, $"Slide {n}"))],
    };

    public static Slide Slide(int n, string text) => new()
    {
        Id = I<Slide>(n),
        Label = $"S{n}",
        TextBoxes =
        [
            new SlideTextBox
            {
                Id = I<SlideTextBox>(n),
                TemplateBoxName = "Body",
                Content = new RichText { Paragraphs = [new Paragraph { Inlines = TokenMarkup.Parse(text) }] },
            },
        ],
    };

    public static ShowReferenceItem Ref(int item, int show, params int[] skipped) => new()
    {
        Id = I<ServiceItem>(item),
        ShowId = I<Show>(show),
        SkippedSlideIds = [.. skipped.Select(I<Slide>)],
    };

    public static Service Service(int id, DateOnly date, params ServiceItem[] items) => new()
    {
        Id = I<Service>(id),
        Name = $"Service {id}",
        Date = date,
        Items = [.. items],
        Variables = [new Variable { Name = "preacher", Value = "Pastor Ana" }],
    };

    public static LibrarySettings Settings(TransitionKind transition = TransitionKind.Crossfade, int ms = 300) =>
        new() { Transition = transition, CrossfadeMilliseconds = ms };

    /// <summary>Saves (or overwrites) objects through <see cref="Library"/>, as an editor here would.</summary>
    public TestLibrary With(params object[] objects)
    {
        Save(Library, objects);
        return this;
    }

    /// <summary>Saves through a second <see cref="FolderLibrary"/>, as another machine would, so the monitor reports it.</summary>
    public void Elsewhere(params object[] objects) => Save(new FolderLibrary(Root), objects);

    private static void Save(FolderLibrary library, object[] objects)
    {
        foreach (var o in objects)
        {
            var result = o switch
            {
                Show s => library.Shows.Save(s, library.Shows.Load(s.Id)?.Stamp),
                Service s => library.Services.Save(s, library.Services.Load(s.Id)?.Stamp),
                Template t => library.Templates.Save(t, library.Templates.Load(t.Id)?.Stamp),
                ServiceTemplate t => library.ServiceTemplates.Save(t, library.ServiceTemplates.Load(t.Id)?.Stamp),
                Bible b => library.Bibles.Save(b, library.Bibles.Load(b.Id)?.Stamp),
                LibrarySettings l => library.Settings.Save(l, library.Settings.Load().Stamp),
                CategoryList c => library.Categories.Save(c, library.Categories.Load().Stamp),
                _ => throw new ArgumentException(o.GetType().Name),
            };
            Assert.True(result.Succeeded, $"{o.GetType().Name}: {result.Outcome}");
        }
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
