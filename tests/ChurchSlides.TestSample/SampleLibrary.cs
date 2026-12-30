using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Storage.Samples;

/// <summary>
/// Test data only since C11.6 (the app writes StarterLibrary): a Library with planted problems (C2.2 decision 4): three Templates, eleven Shows and one
/// Service with every item status the Service view shows. Song texts are public domain or made up. Ids are fixed, so
/// tests can find things. The audio file of the cued song is not included (audio arrives in C4.1).
/// </summary>
public static class SampleLibrary
{
    public static Id<Service> ServiceId { get; } = Fixed<Service>(1);

    /// <summary>The Song "Amazing Grace" (four verses, Hymns Template, the third verse skipped by default).</summary>
    public static Id<Show> AmazingGraceId { get; } = Fixed<Show>(30);

    /// <summary>The Presentation "Sermon outline": numbered points with bullet sub-items, left-aligned (SLD-024).</summary>
    public static Id<Show> SermonOutlineId { get; } = Fixed<Show>(37);

    /// <summary>The Presentation "Catechism": a question and answer filled from Long text Variables (VAR-010).</summary>
    public static Id<Show> CatechismId { get; } = Fixed<Show>(38);

    private static readonly Id<Category> Hymns = Fixed<Category>(10);
    private static readonly Id<Category> Worship = Fixed<Category>(11);
    private static readonly Id<Category> Welcome = Fixed<Category>(12);
    private static readonly Id<Category> CommunionLiturgy = Fixed<Category>(13);

    /// <summary>The Service Template "Sunday Morning" (SVC-030, C3.3 decision 11).</summary>
    public static Id<ServiceTemplate> ServiceTemplateId { get; } = Fixed<ServiceTemplate>(60);

    /// <summary>The title the sample Service kept for a Show that isn't in the Catalog, so Missing show can be seen (SVC-026).</summary>
    public const string MissingShowTitle = "Song from another computer";

    /// <summary>The Presentations "Communion liturgy A" and "Communion liturgy B", in the Category "Communion liturgy".</summary>
    public static Id<Show> CommunionLiturgyAId { get; } = Fixed<Show>(39);

    public static Id<Show> CommunionLiturgyBId { get; } = Fixed<Show>(40);

    /// <summary>The Presentation "Service countdown": the ServiceStart Timer over a welcome line (TMR-009, C5.1c decision 9).</summary>
    public static Id<Show> ServiceCountdownId { get; } = Fixed<Show>(41);

    private static readonly Id<Template> HymnsTemplate = Fixed<Template>(20);
    private static readonly Id<Template> WorshipTemplate = Fixed<Template>(21);
    private static readonly Id<Template> PlainTemplate = Fixed<Template>(22);
    private static readonly Id<Template> ScriptureTemplate = Fixed<Template>(23);

    /// <summary>The Bible "KJV (sample)": public-domain King James Version excerpts (C7.2 decision 13).</summary>
    public static Id<Bible> BibleId { get; } = Fixed<Bible>(70);

    /// <summary>The Service's "Scripture reading" slot, filled with <c>Rom 8:28-39</c> (C7.2 decision 13).</summary>
    public static Id<ServiceItem> ScriptureReadingId { get; } = Fixed<ServiceItem>(51);

    private const string Body = "Body";
    private const string Copyright = "Copyright";
    private const string ImagesFolder = "media/images/";
    private const string Background4x3 = "background-4x3.jpg";
    private const string Background16x9 = "background-16x9.jpg";
    private const string Logo = "logo.png";
    private const string KjvSample = "kjv-sample.xml";

    /// <summary>
    /// Writes the sample into <paramref name="library"/> and its media folder. Never overwrites: a file that already
    /// exists is left alone and reported. Returns the problems, empty when everything was written.
    /// </summary>
    public static IReadOnlyList<string> Write(ILibrary library)
    {
        var problems = new List<string>();
        void Check(SaveResult result, string what)
        {
            if (result.Outcome != SaveOutcome.Saved) problems.Add($"{what}: {result.Outcome} {result.Error}".TrimEnd());
        }

        foreach (var name in new[] { Background4x3, Background16x9, Logo })
            WriteMedia(library.Layout.Root, name, problems);

        Check(library.Settings.Save(Settings(), null), "library.json");
        Check(library.Categories.Save(Categories(), null), "categories.json");
        foreach (var template in Templates()) Check(library.Templates.Save(template, null), template.Name);
        var shows = Shows();
        foreach (var show in shows) Check(library.Shows.Save(show, null), show.Title);
        Show? FindShow(Id<Show> id) => shows.FirstOrDefault(s => s.Id == id);
        var service = Service(shows);
        var serviceTemplate = ServiceTemplate();
        Check(library.Services.Save(service with { Items = ShowTitles.Refresh(service.Items, FindShow) }, null), "Service"); // SVC-026
        Check(library.ServiceTemplates.Save(serviceTemplate with { Items = ShowTitles.Refresh(serviceTemplate.Items, FindShow) }, null), "Service Template");
        WriteResource(KjvSample, BibleFiles.XmlPath(library.Layout, BibleId), problems);
        Check(library.Bibles.Save(new Bible { Id = BibleId, Name = "KJV (sample)", Abbreviation = "KJV" }, null), "Bible");
        return problems;
    }

    private static void WriteMedia(string root, string name, List<string> problems) =>
        WriteResource(name, LibraryRelativePath.Create(ImagesFolder + name).ResolveUnder(root), problems);

    private static void WriteResource(string name, string path, List<string> problems)
    {
        if (File.Exists(path))
        {
            problems.Add($"{name}: already exists");
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var source = typeof(SampleLibrary).Assembly.GetManifestResourceStream("Samples." + name)
                ?? throw new InvalidOperationException($"The sample file {name} is not embedded.");
            using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            source.CopyTo(target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"{name}: {ex.Message}");
        }
    }

    private static LibrarySettings Settings() => new()
    {
        Canvas = CanvasAspect.Ratio16x10,
        CcliLicenseNumber = "123456",
        LogoPath = LibraryRelativePath.Create(ImagesFolder + Logo),
        Transition = TransitionKind.Crossfade,
        CrossfadeMilliseconds = 300,
        DefaultTemplateId = PlainTemplate,
        Variables = // VAR-009, C3.2 decision 2
        [
            new VariableDefinition { Name = "preacher", Kind = VariableKind.Text, Choices = ["Pastor Sam", "Pastor Lee"] },
            new VariableDefinition { Name = "catechismQuestion", Kind = VariableKind.LongText },
            new VariableDefinition { Name = "catechismAnswer", Kind = VariableKind.LongText },
        ],
        Timers = // TMR-001, C5.1c decision 9
        [
            new CountdownTimer
            {
                Name = "ServiceStart",
                Type = TimerType.CountdownToClockTime,
                TargetClockTime = new TimeOnly(10, 30),
                EndBehavior = TimerEndBehavior.HoldAtZero,
                WarningThresholdSeconds = 60,
                WarningColorHex = "#FF0000",
                AutoStartOnDisplay = true,
            },
            new CountdownTimer
            {
                Name = "FiveMinutes",
                Type = TimerType.CountdownDuration,
                Duration = TimeSpan.FromMinutes(5),
                EndBehavior = TimerEndBehavior.HoldAtZero,
                WarningThresholdSeconds = 60,
                WarningColorHex = "#FF0000",
                AutoStartOnDisplay = true,
            },
        ],
    };

    private static CategoryList Categories() => new()
    {
        Categories =
        [
            new Category { Id = Hymns, Name = "Hymns", DefaultTemplateId = HymnsTemplate },
            new Category { Id = Worship, Name = "Worship", DefaultTemplateId = WorshipTemplate },
            new Category { Id = Welcome, Name = "Welcome" },
            new Category { Id = CommunionLiturgy, Name = "Communion liturgy" },
            BuiltInCategories.Scripture with { DefaultTemplateId = ScriptureTemplate },
        ],
    };

    private static Template[] Templates() =>
    [
        // The 4:3 image on a 16:10 canvas: Fit, Fill and Stretch look different (S2-5).
        Template(HymnsTemplate, "Hymns", new Background
        {
            Kind = MediaKind.Image,
            MediaPath = LibraryRelativePath.Create(ImagesFolder + Background4x3),
            Fit = BackgroundFit.Fill,
        }),
        Template(WorshipTemplate, "Worship", new Background
        {
            Kind = MediaKind.Image,
            MediaPath = LibraryRelativePath.Create(ImagesFolder + Background16x9),
            Fit = BackgroundFit.Fill,
        }),
        Template(PlainTemplate, "Plain", new Background { Kind = MediaKind.SolidColor, ColorHex = "#102030" }),
        Scripture(),
    ];

    /// <summary>
    /// "Scripture": the verses left-aligned in the body box over a smaller reference line in the box named
    /// <c>reference</c> (SCR-010, C7.2 decision 13), on the Plain background.
    /// </summary>
    private static Template Scripture()
    {
        var plain = Template(ScriptureTemplate, "Scripture", new Background { Kind = MediaKind.SolidColor, ColorHex = "#102030" });
        return plain with
        {
            Boxes =
            [
                new TemplateBox
                {
                    Name = Body,
                    Geometry = new RectRelative(0.08, 0.08, 0.84, 0.68),
                    Defaults = new TextDefaults { FontSizeRelative = 0.055, HAlign = HorizontalAlign.Left, VAlign = VerticalAlign.Top },
                },
                new TemplateBox
                {
                    Name = "Reference",
                    Geometry = new RectRelative(0.08, 0.77, 0.84, 0.08),
                    Defaults = new TextDefaults { FontSizeRelative = 0.04, ColorHex = "#D0D0D0", HAlign = HorizontalAlign.Right, Italic = true },
                },
                plain.Boxes[1],
            ],
        };
    }

    private static Template Template(Id<Template> id, string name, Background background) => new()
    {
        Id = id,
        Name = name,
        Background = background,
        Boxes =
        [
            new TemplateBox { Name = Body, Geometry = new RectRelative(0.08, 0.08, 0.84, 0.74), Defaults = new TextDefaults { FontSizeRelative = 0.065 } },
            new TemplateBox
            {
                Name = Copyright,
                Geometry = new RectRelative(0.05, 0.87, 0.9, 0.1),
                Defaults = new TextDefaults { FontSizeRelative = 0.024, ColorHex = "#D0D0D0", VAlign = VerticalAlign.Bottom },
                IsCopyrightBox = true,
            },
        ],
    };

    private static Show[] Shows() =>
    [
        Song(30, "Amazing Grace", Hymns, new SongMetadata { Authors = "John Newton", IsPublicDomain = true },
            ("Verse 1", false, ["Amazing grace! How sweet the sound", "That saved a wretch like me!", "I once was lost, but now am found;", "Was blind, but now I see."]),
            ("Verse 2", false, ["'Twas grace that taught my heart to fear,", "And grace my fears relieved;", "How precious did that grace appear", "The hour I first believed."]),
            ("Verse 3", true, ["Through many dangers, toils and snares,", "I have already come;", "'Tis grace hath brought me safe thus far,", "And grace will lead me home."]),
            ("Verse 4", false, ["When we've been there ten thousand years,", "Bright shining as the sun,", "We've no less days to sing God's praise", "Than when we'd first begun."]))
            with { Tags = ["Communion"] }, // CAT-008
        MorningLight(),
        CuedSong(),
        Presentation(33, "Welcome",
            ("Welcome", ["Welcome!", "We're glad you're here"]),
            ("Today", ["Today's message: {{sermonTitle}}", "with {{preacher}}"])),
        Song(34, "Doxology", Hymns, new SongMetadata { Authors = "Thomas Ken", IsPublicDomain = true },
            ("Doxology", false, ["Praise God, from whom all blessings flow;", "Praise Him, all creatures here below;", "Praise Him above, ye heavenly host;", "Praise Father, Son, and Holy Ghost."]))
            with { Tags = ["Communion"] },
        Presentation(35, "Benediction",
            ("Blessing", ["Go in peace"]),
            ("Goodbye", ["See you next week"])),
        SermonOutline(),
        Catechism(),
        Liturgy(39, "Communion liturgy A",
            ("Invitation", ["The Lord be with you.", "And also with you."]),
            ("Words", ["Take, eat; this is my body,", "given for you."])),
        Liturgy(40, "Communion liturgy B",
            ("Invitation", ["Lift up your hearts.", "We lift them up to the Lord."]),
            ("Words", ["Drink of this, all of you;", "this is my blood, shed for you."])),
        ServiceCountdown(),
    ];

    /// <summary>"Morning Light", tagged Morning, with its Chorus in a chosen title color beside the automatic ones (SHOW-009, C10.2 decision 15).</summary>
    private static Show MorningLight()
    {
        var song = Song(31, "Morning Light", Worship, new SongMetadata { Authors = "Sample Writer", Copyright = "2024 Sample Music", CcliSongNumber = "7654321" },
            ("Verse 1", false, ["(A made-up song for trying the app)", "Morning light is on the hills,", "Every valley wakes and sings"]),
            ("Chorus", false, ["Rise and shine, the day is new,", "Every hour we walk with You"]),
            ("Verse 2", false, ["Evening falls and stars appear,", "Still the song is ringing clear"]),
            ("Tag", true, ["Every hour we walk with You"]));
        return SlideTitleColors.SetForTitle(song, "Chorus", SlideTitleColors.Pink.Name) with { Tags = ["Morning"] };
    }

    private static Show Liturgy(int n, string title, params (string Label, string[] Lines)[] slides) =>
        Presentation(n, title, slides) with { CategoryId = CommunionLiturgy };

    /// <summary>
    /// "Sunday Morning": the weekly run order with Placeholders for the songs, the rotating liturgy and the sermon
    /// (SVC-002, SVC-030, SVC-032, SVC-036). Its Variables have names and no values (VAR-004).
    /// </summary>
    private static ServiceTemplate ServiceTemplate()
    {
        static PlaceholderItem Slot(int item, string label, Id<Category>? category, ShowKind? kind) => new()
        {
            Id = Fixed<ServiceItem>(item),
            Placeholder = new PlaceholderSpec { Label = label, CategoryFilter = category, KindFilter = kind },
        };
        static ShowReferenceItem Reference(int item, int show) => new() { Id = Fixed<ServiceItem>(item), ShowId = Fixed<Show>(show) };

        return new()
        {
            Id = ServiceTemplateId,
            Name = "Sunday Morning",
            Items =
            [
                Reference(66, 41),
                Reference(60, 33),
                Slot(61, "Opening song", null, ShowKind.Song),
                Slot(62, "Hymn", Hymns, null),
                Slot(63, "Communion liturgy", CommunionLiturgy, null),
                Slot(64, "Response song", Worship, null),
                ScriptureReading(67, ""),
                Slot(68, "Sermon", null, ShowKind.Presentation),
                Reference(65, 38),
            ],
            Variables =
            [
                new Variable { Name = "preacher" },
                new Variable { Name = "sermonTitle" },
                new Variable { Name = "catechismQuestion" },
                new Variable { Name = "catechismAnswer" },
            ],
        };
    }

    /// <summary>
    /// The weekly catechism slide: the question in bold over the answer, two boxes filled from Long text Variables
    /// (VAR-010; C3.2). Both boxes take the body box's text defaults at their own place.
    /// </summary>
    private static Show Catechism()
    {
        var show = Presentation(38, "Catechism", ("Question and answer", []));
        static SlideTextBox Box(int id, RectRelative geometry, string name, RunFormat? format) => new()
        {
            Id = Fixed<SlideTextBox>(id),
            TemplateBoxName = Body,
            Geometry = geometry,
            Content = new RichText { Paragraphs = [new Paragraph { Inlines = [new TokenRun { Token = new VariableToken { Name = name }, Format = format }] }] },
        };
        return show with
        {
            Slides =
            [
                show.Slides[0] with
                {
                    TextBoxes =
                    [
                        Box(3801, new RectRelative(0.08, 0.06, 0.84, 0.24), "catechismQuestion", new RunFormat { Bold = true }),
                        Box(3802, new RectRelative(0.08, 0.34, 0.84, 0.5), "catechismAnswer", null),
                    ],
                },
            ],
        };
    }

    /// <summary>
    /// The pre-service loop (AS-04, C5.2 decision 13): the countdown slide (C5.1c decision 9) and two announcements, each
    /// with the Timer alone in its own box (TMR-009) and a line in a second box, both at the body box's text defaults.
    /// Each slide moves on after 8 s; the last one goes back to the first.
    /// </summary>
    private static Show ServiceCountdown()
    {
        var show = Presentation(41, "Service countdown", ("Countdown", []), ("Coffee", []), ("Prayer", []));
        static SlideTextBox Box(int id, RectRelative geometry, IEnumerable<Inline> inlines) => new()
        {
            Id = Fixed<SlideTextBox>(id),
            TemplateBoxName = Body,
            Geometry = geometry,
            Content = new RichText { Paragraphs = [new Paragraph { Inlines = [.. inlines] }] },
        };
        static TokenRun Timer(double size) => new() { Token = new TimerToken { Name = "ServiceStart" }, Format = new RunFormat { FontSize = size, Bold = true } };
        var countdown = show.Slides[0] with
        {
            TextBoxes =
            [
                Box(4101, new RectRelative(0.1, 0.12, 0.8, 0.46), [Timer(0.2)]),
                Box(4102, new RectRelative(0.1, 0.64, 0.8, 0.2), [new TextRun { Text = "Welcome! The service begins soon." }]),
            ],
        };
        Slide Announcement(int index, int box, string text) => show.Slides[index] with
        {
            TextBoxes =
            [
                Box(box, new RectRelative(0.1, 0.12, 0.8, 0.5), [new TextRun { Text = text }]),
                Box(box + 1, new RectRelative(0.1, 0.68, 0.8, 0.18), [Timer(0.1)]),
            ],
        };
        var last = Announcement(2, 4105, "Prayer team at the front after the service");
        return show with
        {
            Slides =
            [
                ActionEditing.AutoAdvance(countdown, 8),
                ActionEditing.AutoAdvance(Announcement(1, 4103, "Coffee in the hall after the service"), 8),
                last with
                {
                    Actions = [new TriggeredAction { Trigger = new SlideDisplayed(), Delay = TimeSpan.FromSeconds(8), Commands = [new GoToSlide { Target = new SlideTarget(countdown.Id) }] }],
                },
            ],
        };
    }

    /// <summary>
    /// An outline as the church types it: numbered points with "◦" sub-items in a left-aligned box, and one underlined
    /// word (SLD-024, SLD-021a; C3.1L decision 12). The title slide has the logo in its top-right corner (SLD-030; C3.1M decision 12).
    /// </summary>
    private static Show SermonOutline()
    {
        var show = Presentation(37, "Sermon outline",
            ("Title", ["Light for the Path", "Philippians 4:4-7"]),
            ("Points", []));
        static Paragraph Item(ListKind kind, int indent, params Inline[] inlines) => new() { Inlines = [.. inlines], List = kind, Indent = indent };
        static TextRun Text(string text, RunFormat? format = null) => new() { Text = text, Format = format };
        var points = new RichText
        {
            Paragraphs =
            [
                Item(ListKind.Number, 1, Text("Rejoice in the Lord "), Text("always", new RunFormat { Underline = true })),
                Item(ListKind.Bullet, 2, Text("not only when things go well")),
                Item(ListKind.Bullet, 2, Text("the Lord is near")),
                Item(ListKind.Number, 1, Text("Do not be anxious about anything")),
                Item(ListKind.Bullet, 2, Text("pray about everything")),
                Item(ListKind.Bullet, 2, Text("with thanksgiving")),
                Item(ListKind.Number, 1, Text("The peace of God will guard your hearts")),
            ],
        };
        var title = show.Slides[0] with
        {
            PictureBoxes = [new SlidePictureBox
            {
                Geometry = new RectRelative(0.78, 0.04, 0.18, 0.18),
                MediaPath = LibraryRelativePath.Create(ImagesFolder + Logo),
            }],
        };
        var slide = show.Slides[1];
        return show with
        {
            Slides = [title, slide with { TextBoxes = [slide.TextBoxes[0] with { Content = points, HAlign = HorizontalAlign.Left }] }],
        };
    }

    /// <summary>A song with Cues: Next passes over nothing (SVC-025). Its audio file is not part of the sample.</summary>
    private static Show CuedSong()
    {
        var song = Song(32, "River of Grace", Worship, new SongMetadata { Authors = "Sample Writer", Copyright = "2023 Sample Music", CcliSongNumber = "1234567" },
            ("Verse", false, ["(A made-up song with Cues)", "Down by the river of grace"]),
            ("Chorus", false, ["Flow, river, flow"]),
            ("Ending", false, ["Down by the river of grace"]));
        return song with
        {
            Audio = new AudioTrack
            {
                MediaPath = LibraryRelativePath.Create("media/audio/river-of-grace.mp3"),
                Cues = [.. song.Slides.Select((s, n) => new Cue(s.Id, TimeSpan.FromSeconds(n * 20)))],
            },
        };
    }

    private static Show Song(int n, string title, Id<Category> category, SongMetadata metadata, params (string Label, bool Skipped, string[] Lines)[] slides) => new()
    {
        Id = Fixed<Show>(n),
        Title = title,
        Kind = ShowKind.Song,
        CategoryId = category,
        CopyrightPlacement = CopyrightPlacement.FirstSlide,
        Metadata = metadata,
        Slides = [.. slides.Select((s, i) => Slide(n, i, s.Label, s.Skipped, s.Lines))],
    };

    private static Show Presentation(int n, string title, params (string Label, string[] Lines)[] slides) => new()
    {
        Id = Fixed<Show>(n),
        Title = title,
        Kind = ShowKind.Presentation,
        CategoryId = Welcome,
        CopyrightPlacement = CopyrightPlacement.None,
        Slides = [.. slides.Select((s, i) => Slide(n, i, s.Label, false, s.Lines))],
    };

    private static Slide Slide(int show, int index, string label, bool skipped, string[] lines) => new()
    {
        Id = Fixed<Slide>((show * 100) + index),
        Label = label,
        SkippedByDefault = skipped,
        TextBoxes =
        [
            new SlideTextBox
            {
                Id = Fixed<SlideTextBox>((show * 100) + index),
                TemplateBoxName = Body,
                Content = new RichText { Paragraphs = [.. lines.Select(l => new Paragraph { Inlines = TokenMarkup.Parse(l) })] },
            },
        ],
    };

    private static Service Service(Show[] shows)
    {
        Show Find(int n) => shows.Single(s => s.Id == Fixed<Show>(n));
        ShowReferenceItem Reference(int item, int show) => new()
        {
            Id = Fixed<ServiceItem>(item),
            ShowId = Fixed<Show>(show),
            SkippedSlideIds = [.. Find(show).Slides.Where(s => s.SkippedByDefault).Select(s => s.Id)], // SVC-027
        };

        var welcome = Find(33);
        return new()
        {
            Id = ServiceId,
            Name = "Sunday Service",
            Date = new DateOnly(2026, 12, 6),
            Items =
            [
                Reference(50, 41),
                Reference(40, 33),
                Reference(41, 30),
                Reference(42, 31),
                new PlaceholderItem { Id = Fixed<ServiceItem>(43), Placeholder = new PlaceholderSpec { Label = "Response song", CategoryFilter = Worship } },
                new ShowReferenceItem { Id = Fixed<ServiceItem>(44), ShowId = Fixed<Show>(99), ShowTitle = MissingShowTitle }, // not in the Catalog (SVC-026)
                Reference(45, 32),
                new ShowCopyItem
                {
                    Id = Fixed<ServiceItem>(46),
                    OriginShowId = welcome.Id,
                    LocalShow = welcome with
                    {
                        Id = Fixed<Show>(36),
                        Slides = [welcome.Slides[0] with { TextBoxes = [welcome.Slides[0].TextBoxes[0] with { Content = Lines("Announcements", "Coffee after the service") }] }],
                    },
                },
                ScriptureReading(51, "Rom 8:28-39"),
                Reference(49, 38),
                Reference(47, 34),
                Reference(48, 35),
            ],
            Actions = // AS-04, C5.2 decision 13: when the countdown ends, the welcome
            [
                new TriggeredAction { Trigger = new TimerExpired { TimerName = "ServiceStart" }, Commands = [new GoToItem { ItemId = Fixed<ServiceItem>(40) }] },
            ],
            Variables =
            [
                new Variable { Name = "preacher", Value = "Pastor Sam" },
                new Variable { Name = "sermonTitle", Value = "Light for the Path" },
                // Heidelberg Catechism Q&A 1, the 1879 translation (public domain).
                new Variable { Name = "catechismQuestion", Value = "What is thy only comfort\nin life and death?" },
                new Variable { Name = "catechismAnswer", Value = "That I with body and soul,\nboth in life and death,\nam not my own, but belong\nunto my faithful Saviour\nJesus Christ." },
            ],
        };
    }

    /// <summary>
    /// The "Scripture reading" slot (SCR-021): the sample KJV, verse numbers and reference line on, the Category's
    /// Template. Slides are made by the app when it creates the sample, since generating needs text measuring.
    /// </summary>
    private static ScriptureItem ScriptureReading(int item, string reference) => new()
    {
        Id = Fixed<ServiceItem>(item),
        Scripture = new ScriptureSpec { Label = "Scripture reading", BibleId = BibleId.ToString(), Reference = reference },
    };

    private static RichText Lines(params string[] lines) =>
        new() { Paragraphs = [.. lines.Select(l => new Paragraph { Inlines = [new TextRun { Text = l }] })] };

    /// <summary>A fixed Id, the same in every sample Library.</summary>
    private static Id<T> Fixed<T>(int n) => new(Guid.Parse($"5a3e0000-0000-4000-8000-{n:D12}"));
}
