using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Storage.Samples;

/// <summary>
/// The sample Library the app offers (LIB-010, C11.6): fifteen public domain songs, a "Sunday Service", a "Christmas Service"
/// and the Service Template "Sunday Morning", on six backgrounds drawn for it (<c>tools/sample-art</c>). The guide's lessons
/// name what is in it. Ids are fixed, so every sample Library is the same.
/// </summary>
public static class StarterLibrary
{
    public static Id<Service> SundayServiceId { get; } = Fixed<Service>(1);
    public static Id<Service> ChristmasServiceId { get; } = Fixed<Service>(2);
    public static Id<ServiceTemplate> SundayMorningId { get; } = Fixed<ServiceTemplate>(3);

    /// <summary>The Bible "KJV (sample)": King James Version excerpts.</summary>
    public static Id<Bible> BibleId { get; } = Fixed<Bible>(4);

    private static readonly Id<Category> Hymns = Fixed<Category>(10);
    private static readonly Id<Category> Worship = Fixed<Category>(11);
    private static readonly Id<Category> Christmas = Fixed<Category>(12);
    private static readonly Id<Category> Welcome = Fixed<Category>(13);
    private static readonly Id<Category> CommunionLiturgy = Fixed<Category>(14);
    private static readonly Id<Category> Sermons = Fixed<Category>(15);

    private static readonly Id<Template> HymnsTemplate = Fixed<Template>(20);
    private static readonly Id<Template> WorshipTemplate = Fixed<Template>(21);
    private static readonly Id<Template> ChristmasTemplate = Fixed<Template>(22);
    private static readonly Id<Template> WelcomeTemplate = Fixed<Template>(23);
    private static readonly Id<Template> CommunionTemplate = Fixed<Template>(24);
    private static readonly Id<Template> SermonTemplate = Fixed<Template>(25);
    private static readonly Id<Template> ScriptureTemplate = Fixed<Template>(26);

    private static readonly Id<Show> Countdown = Fixed<Show>(30);
    private static readonly Id<Show> WelcomeShow = Fixed<Show>(31);
    private static readonly Id<Show> Catechism = Fixed<Show>(32);
    private static readonly Id<Show> SermonOutline = Fixed<Show>(33);
    private static readonly Id<Show> SermonTitle = Fixed<Show>(34);
    private static readonly Id<Show> LiftUpYourHearts = Fixed<Show>(35);
    private static readonly Id<Show> WeDoNotPresume = Fixed<Show>(36);
    private static readonly Id<Show> Blessing = Fixed<Show>(37);

    private static readonly Id<ServiceItem> SundayWelcomeItem = Fixed<ServiceItem>(51);
    private static readonly Id<ServiceItem> SundayMorningWelcomeItem = Fixed<ServiceItem>(81);

    private const string Body = "Body";
    private const string Title = "Title";
    private const string Subtitle = "Subtitle";
    private const string Footer = "Footer";
    private const string ImagesFolder = "media/images/";
    private const string LogoFile = "starter-logo.png";
    private const string BibleFile = "starter-kjv.xml";
    private const string ServiceStart = "ServiceStart";

    private const string Serif = "Georgia";
    private const string Sans = "Segoe UI";
    private const string White = "#FFFFFF";
    private const string Navy = "#0B2545";
    private const string Green = "#2B463C";

    private static readonly RunFormat Bold = new() { Bold = true };
    private static readonly RunFormat Italic = new() { Italic = true };

    /// <summary>
    /// Writes the sample into <paramref name="library"/> and its media folder. Never overwrites: a file that already
    /// exists is left alone and reported. Returns the problems, empty when everything was written. The Scripture slides
    /// are made afterwards by the app, since that needs text measuring.
    /// </summary>
    public static IReadOnlyList<string> Write(ILibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        var problems = new List<string>();
        void Check(SaveResult result, string what)
        {
            if (result.Outcome != SaveOutcome.Saved) problems.Add($"{what}: {result.Outcome} {result.Error}".TrimEnd());
        }

        foreach (var name in new[] { "parchment.jpg", "evening.jpg", "christmas.jpg", "dawn.jpg", "communion.jpg", "linen.jpg", LogoFile })
            WriteResource(name, LibraryRelativePath.Create(ImagesFolder + name).ResolveUnder(library.Layout.Root), problems);

        Check(library.Settings.Save(Settings(), null), "library.json");
        Check(library.Categories.Save(Categories(), null), "categories.json");
        foreach (var template in Templates()) Check(library.Templates.Save(template, null), template.Name);
        var shows = Shows().ToDictionary(s => s.Id);
        foreach (var show in shows.Values) Check(library.Shows.Save(show, null), show.Title);
        foreach (var service in new[] { SundayService(shows), ChristmasService(shows) })
            Check(library.Services.Save(service with { Items = ShowTitles.Refresh(service.Items, shows.GetValueOrDefault) }, null), service.Name); // SVC-026
        var sundayMorning = SundayMorning();
        Check(library.ServiceTemplates.Save(sundayMorning with { Items = ShowTitles.Refresh(sundayMorning.Items, shows.GetValueOrDefault) }, null), sundayMorning.Name);
        WriteResource(BibleFile, BibleFiles.XmlPath(library.Layout, BibleId), problems);
        Check(library.Bibles.Save(new Bible { Id = BibleId, Name = "KJV (sample)", Abbreviation = "KJV" }, null), "Bible");
        return problems;
    }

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
            using var source = typeof(StarterLibrary).Assembly.GetManifestResourceStream("Samples." + name)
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
        LogoPath = LibraryRelativePath.Create(ImagesFolder + LogoFile),
        Transition = TransitionKind.Crossfade,
        CrossfadeMilliseconds = 300,
        DefaultTemplateId = WelcomeTemplate,
        Variables = // VAR-009
        [
            new VariableDefinition { Name = "preacher", Kind = VariableKind.Text, Choices = ["Pastor Sam", "Pastor Lee"] },
            new VariableDefinition { Name = "catechismQuestion", Kind = VariableKind.LongText },
            new VariableDefinition { Name = "catechismAnswer", Kind = VariableKind.LongText },
        ],
        Timers = // TMR-001
        [
            Timer(ServiceStart) with { Type = TimerType.CountdownToClockTime, TargetClockTime = new TimeOnly(10, 30) },
            Timer("FiveMinutes") with { Type = TimerType.CountdownDuration, Duration = TimeSpan.FromMinutes(5) },
        ],
    };

    private static CountdownTimer Timer(string name) => new()
    {
        Name = name,
        EndBehavior = TimerEndBehavior.HoldAtZero,
        WarningThresholdSeconds = 60,
        WarningColorHex = "#C5221F",
        AutoStartOnDisplay = true,
    };

    private static CategoryList Categories() => new()
    {
        Categories =
        [
            new Category { Id = Hymns, Name = "Hymns", DefaultTemplateId = HymnsTemplate },
            new Category { Id = Worship, Name = "Worship", DefaultTemplateId = WorshipTemplate },
            new Category { Id = Christmas, Name = "Christmas", DefaultTemplateId = ChristmasTemplate },
            new Category { Id = Welcome, Name = "Welcome" }, // no Template: follows the Library's
            new Category { Id = CommunionLiturgy, Name = "Communion liturgy", DefaultTemplateId = CommunionTemplate },
            new Category { Id = Sermons, Name = "Sermons", DefaultTemplateId = SermonTemplate },
            BuiltInCategories.Scripture with { DefaultTemplateId = ScriptureTemplate },
        ],
    };

    // ---- Templates (C11.6 decision 6). Sizes are px of a 1080-line screen; fonts that every Windows computer has. ----

    private static Template[] Templates() =>
    [
        SongTemplate(HymnsTemplate, "Hymns", "parchment.jpg", Style(62, Navy), "#5B4A2E"),
        SongTemplate(WorshipTemplate, "Worship", "evening.jpg", Shadowed(Style(66, White)), "#D5DCE8"),
        SongTemplate(ChristmasTemplate, "Christmas", "christmas.jpg", Shadowed(Style(66, White)), "#D5DCE8", top: 0.16),
        NewTemplate(WelcomeTemplate, "Welcome", "dawn.jpg",
            Box(Body, 0.06, 0.07, 0.88, 0.28, Shadowed(Style(110, White))),
            Box(Subtitle, 0.06, 0.36, 0.88, 0.16, Style(52, "#17324D") with { Italic = true, VAlign = VerticalAlign.Top })),
        NewTemplate(CommunionTemplate, "Communion", "communion.jpg",
            Box(Body, 0.07, 0.08, 0.86, 0.82, Shadowed(Style(62, White)) with { LineSpacing = 1.15 })),
        NewTemplate(SermonTemplate, "Sermon", "linen.jpg",
            Box(Body, 0.08, 0.24, 0.84, 0.62, Style(54, "#26332E", Sans) with { HAlign = HorizontalAlign.Left, VAlign = VerticalAlign.Top, LineSpacing = 1.2 }),
            Box(Title, 0.08, 0.07, 0.68, 0.14, Style(62, Green) with { HAlign = HorizontalAlign.Left, Bold = true }),
            Box(Footer, 0.08, 0.89, 0.84, 0.06, Style(30, "#5F746A", Sans) with { HAlign = HorizontalAlign.Left })),
        NewTemplate(ScriptureTemplate, "Scripture", "parchment.jpg",
            Box(Body, 0.09, 0.09, 0.82, 0.7, Style(58, Navy) with { HAlign = HorizontalAlign.Left, LineSpacing = 1 }),
            Box("Reference", 0.09, 0.82, 0.82, 0.08, Style(38, "#8A5A1E") with { HAlign = HorizontalAlign.Right, Italic = true })), // SCR-010
    ];

    private static TextDefaults Style(double size, string color, string font = Serif) =>
        new() { FontFamily = font, FontSizeRelative = Math.Round(size / 1080, 6), ColorHex = color, LineSpacing = 1.08 };

    private static TextDefaults Shadowed(TextDefaults style) => style with { Shadow = Shadow.Default };

    private static TemplateBox Box(string name, double x, double y, double width, double height, TextDefaults style) =>
        new() { Name = name, Geometry = new RectRelative(x, y, width, height), Defaults = style };

    /// <summary>The words, and a copyright box for the songs a church adds (these need none, CCLI-005).</summary>
    private static Template SongTemplate(Id<Template> id, string name, string background, TextDefaults style, string copyrightColor, double top = 0.05) =>
        NewTemplate(id, name, background,
            Box(Body, 0.06, top, 0.88, 0.88 - top, style),
            Box("Copyright", 0.05, 0.9, 0.9, 0.08, Style(26, copyrightColor, Sans) with { VAlign = VerticalAlign.Bottom }) with { IsCopyrightBox = true });

    private static Template NewTemplate(Id<Template> id, string name, string background, params TemplateBox[] boxes) => new()
    {
        Id = id,
        Name = name,
        Background = new Background { Kind = MediaKind.Image, MediaPath = LibraryRelativePath.Create(ImagesFolder + background), Fit = BackgroundFit.Fill },
        Boxes = [.. boxes],
    };

    // ---- Shows ----

    private static IEnumerable<Show> Shows() =>
    [
        .. StarterSongs.Hymns.Select(s => Song(s, Hymns)),
        .. StarterSongs.Worship.Select(s => Song(s, Worship)),
        .. StarterSongs.Christmas.Select(s => Song(s, Christmas)),
        ServiceCountdown(),
        Presentation(WelcomeShow, "Welcome", Welcome,
            ("Welcome", [Text(Body, "Welcome"), Text(Subtitle, "We're glad you're here")]),
            ("Today", [Text(Body, "Today"), Text(Subtitle, "{{sermonTitle}}", "with {{preacher}}")])),
        Presentation(Catechism, "Catechism", Sermons, // VAR-010
            ("Question and answer",
            [
                Text(Body, new Paragraph { Inlines = [Variable("catechismQuestion", Italic)] }) with { Geometry = new RectRelative(0.08, 0.08, 0.84, 0.24) },
                Text(Body, new Paragraph { Inlines = [Variable("catechismAnswer", Bold)] }) with { Geometry = new RectRelative(0.08, 0.36, 0.84, 0.54) },
            ])),
        SermonOutlineShow(),
        SermonTitleShow(),
        // The Book of Common Prayer, 1662. The leader in italic, everyone in bold.
        Presentation(LiftUpYourHearts, "Lift up your hearts", CommunionLiturgy,
            ("Invitation",
            [
                Text(Body, Line("Lift up your hearts.", Italic), Line("We lift them up unto the Lord.", Bold),
                    Line("Let us give thanks unto our Lord God.", Italic), Line("It is meet and right so to do.", Bold)),
            ]),
            ("Bread", [Text(Body, "Take, eat, this is my Body", "which is given for you:", "Do this in remembrance of me.")]),
            ("Cup", [Text(Body, "Drink ye all of this;", "for this is my Blood of the New Testament,", "which is shed for you and for many", "for the remission of sins.")])),
        Presentation(WeDoNotPresume, "We do not presume", CommunionLiturgy,
            ("Prayer",
            [
                Text(Body, Line("We do not presume to come to this thy Table,", Bold), Line("O merciful Lord,", Bold),
                    Line("trusting in our own righteousness,", Bold), Line("but in thy manifold and great mercies.", Bold)),
            ]),
            ("Prayer",
            [
                Text(Body, Line("We are not worthy so much as to gather up", Bold), Line("the crumbs under thy Table.", Bold),
                    Line("But thou art the same Lord,", Bold), Line("whose property is always to have mercy.", Bold)),
            ])),
        BlessingShow(),
    ];

    private static Show Song(StarterSongs.Song song, Id<Category> category) => new()
    {
        Id = Fixed<Show>(song.Number),
        Title = song.Title,
        Kind = ShowKind.Song,
        CategoryId = category,
        CopyrightPlacement = CopyrightPlacement.FirstSlide,
        Metadata = new SongMetadata { Authors = song.Authors, IsPublicDomain = true },
        Tags = song.Title is "Doxology" or "Alas! and Did My Savior Bleed" ? ["Communion"] : [], // CAT-008
        Slides = [.. song.Text.ReplaceLineEndings("\n").Split("\n\n").Select((block, i) => SongSlide(song, i, block.Split('\n')))],
    };

    private static Slide SongSlide(StarterSongs.Song song, int index, string[] block)
    {
        var label = block[0].Trim('[', ']');
        return NewSlide(Fixed<Show>(song.Number), index, label, Text(Body, block[1..])) with
        {
            SkippedByDefault = song.Title == "Amazing Grace" && label == "Verse 3", // so Lesson 1 can show a Skipped slide
        };
    }

    /// <summary>The loop before the service (AS-04): the countdown and two announcements, 8 seconds each.</summary>
    private static Show ServiceCountdown()
    {
        static SlideTextBox Clock(double y, double height, double size) => Text(Body, new Paragraph
        {
            Inlines = [new TokenRun { Token = new TimerToken { Name = ServiceStart }, Format = new RunFormat { FontFamily = Sans, FontSize = size } }],
        }) with
        { Geometry = new RectRelative(0.06, y, 0.88, height) };

        static SlideTextBox[] Announcement(string text) =>
        [
            Text(Body, new Paragraph { Inlines = [new TextRun { Text = text, Format = new RunFormat { FontSize = 0.07 } }] }) with { Geometry = new RectRelative(0.06, 0.06, 0.88, 0.24) },
            Clock(0.32, 0.2, 0.12),
        ];

        var show = Presentation(Countdown, "Service countdown", Welcome,
            ("Countdown", [Clock(0.18, 0.36, 0.24), Text(Body, new Paragraph { Inlines = [new TextRun { Text = "Our service begins in", Format = new RunFormat { FontSize = 0.055 } }] }) with { Geometry = new RectRelative(0.06, 0.05, 0.88, 0.13) }]),
            ("Coffee", Announcement("Join us for coffee in the hall after the service")),
            ("Bible study", Announcement("Bible study is on Wednesday at 7:00 pm")));
        return show with
        {
            Slides =
            [
                ActionEditing.AutoAdvance(show.Slides[0], 8),
                ActionEditing.AutoAdvance(show.Slides[1], 8),
                show.Slides[2] with
                {
                    Actions = [new TriggeredAction { Trigger = new SlideDisplayed(), Delay = TimeSpan.FromSeconds(8), Commands = [new GoToSlide { Target = new SlideTarget(show.Slides[0].Id) }] }],
                },
            ],
        };
    }

    /// <summary>A title slide and the points of a sermon on Psalm 23: numbered points with sub-items (SLD-024), the logo in the corner (SLD-030).</summary>
    private static Show SermonOutlineShow()
    {
        static Paragraph Point(string text) => new() { Inlines = [new TextRun { Text = text }], List = ListKind.Number, Indent = 1 };
        static Paragraph Sub(string text) => new() { Inlines = [new TextRun { Text = text }], List = ListKind.Bullet, Indent = 2 };
        var show = Presentation(SermonOutline, "Sermon outline", Sermons,
            ("Title", SermonTitleBoxes()),
            ("Points",
            [
                Text(Title, "{{sermonTitle}}"),
                Text(Body, Point("He provides for his sheep"), Sub("green pastures and still waters"), Point("He goes with them"),
                    Sub("even through the valley of the shadow"), Point("He brings them home"), Sub("to the house of the LORD for ever")),
                Text(Footer, "Psalm 23"),
            ]));
        return show with { Slides = [WithLogo(show.Slides[0]), show.Slides[1]] };
    }

    /// <summary>Numbers 6:24-26, King James Version, on the Worship Template.</summary>
    private static Show BlessingShow() => Presentation(Blessing, "Blessing", Welcome,
        ("Blessing",
        [
            Text(Body, "The LORD bless thee, and keep thee:", "The LORD make his face shine upon thee,", "and be gracious unto thee:",
                "The LORD lift up his countenance upon thee,", "and give thee peace."),
        ])) with
    { DefaultTemplateId = WorshipTemplate };

    private static Show SermonTitleShow()
    {
        var show = Presentation(SermonTitle, "Sermon title", Sermons, ("Title", SermonTitleBoxes()));
        return show with { Slides = [WithLogo(show.Slides[0])] };
    }

    private static SlideTextBox[] SermonTitleBoxes() =>
    [
        Text(Title, "{{sermonTitle}}") with { Geometry = new RectRelative(0.08, 0.36, 0.84, 0.2) },
        Text(Body, "{{preacher}}") with { Geometry = new RectRelative(0.08, 0.57, 0.84, 0.12) },
    ];

    private static Slide WithLogo(Slide slide) => slide with
    {
        PictureBoxes = [new SlidePictureBox { Geometry = new RectRelative(0.72, 0.05, 0.24, 0.28), MediaPath = LibraryRelativePath.Create(ImagesFolder + LogoFile) }],
    };

    private static Show Presentation(Id<Show> id, string title, Id<Category> category, params (string Label, SlideTextBox[] Boxes)[] slides) => new()
    {
        Id = id,
        Title = title,
        Kind = ShowKind.Presentation,
        CategoryId = category,
        CopyrightPlacement = CopyrightPlacement.None,
        Slides = [.. slides.Select((s, i) => NewSlide(id, i, s.Label, s.Boxes))],
    };

    private static Slide NewSlide(Id<Show> show, int index, string label, params SlideTextBox[] boxes)
    {
        // Show numbers end their Guid, so a slide's number is the Show's, then its place.
        var number = (int.Parse(show.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture) * 1000) + (index * 10);
        return new()
        {
            Id = Fixed<Slide>(number),
            Label = label,
            TextBoxes = [.. boxes.Select((b, i) => b with { Id = Fixed<SlideTextBox>(number + i) })],
        };
    }

    private static SlideTextBox Text(string box, params string[] lines) =>
        Text(box, [.. lines.Select(l => new Paragraph { Inlines = TokenMarkup.Parse(l) })]);

    private static SlideTextBox Text(string box, params Paragraph[] paragraphs) =>
        new() { TemplateBoxName = box, Content = new RichText { Paragraphs = [.. paragraphs] } };

    private static Paragraph Line(string text, RunFormat format) => new() { Inlines = [new TextRun { Text = text, Format = format }] };

    private static TokenRun Variable(string name, RunFormat format) => new() { Token = new VariableToken { Name = name }, Format = format };

    // ---- Services ----

    private static Service SundayService(Dictionary<Id<Show>, Show> shows) => new()
    {
        Id = SundayServiceId,
        Name = "Sunday Service",
        Date = new DateOnly(2026, 12, 27), // the newest, so Home opens it
        Items =
        [
            Reference(50, Countdown, shows),
            Reference(SundayWelcomeItem, WelcomeShow, shows),
            Reading(52, "Call to worship", "Ps 100"),
            Reference(53, Fixed<Show>(103), shows), // Come, Thou Almighty King
            Reference(54, Catechism, shows),
            Reference(55, Fixed<Show>(102), shows), // Amazing Grace
            Reading(56, "Scripture reading", "Ps 23"),
            Reference(57, SermonOutline, shows),
            Reference(58, LiftUpYourHearts, shows),
            Reference(59, Fixed<Show>(110), shows), // Alas! and Did My Savior Bleed
            Reference(60, Fixed<Show>(112), shows), // Come, Thou Fount
            Reference(61, Fixed<Show>(105), shows), // Doxology
            Reference(62, Blessing, shows),
        ],
        Actions = [CountdownEnds(SundayWelcomeItem)],
        Variables =
        [
            new Variable { Name = "preacher", Value = "Pastor Sam" },
            new Variable { Name = "sermonTitle", Value = "The Good Shepherd" },
            // Heidelberg Catechism Q&A 1, the 1879 translation.
            new Variable { Name = "catechismQuestion", Value = "What is thy only comfort in life and death?" },
            new Variable { Name = "catechismAnswer", Value = "That I with body and soul, both in life and death, am not my own, but belong unto my faithful Saviour Jesus Christ." },
        ],
    };

    private static Service ChristmasService(Dictionary<Id<Show>, Show> shows) => new()
    {
        Id = ChristmasServiceId,
        Name = "Christmas Service",
        Date = new DateOnly(2026, 12, 24),
        Items =
        [
            Reference(70, WelcomeShow, shows),
            Reference(71, Fixed<Show>(123), shows), // O Come, All Ye Faithful
            Reading(72, "Christmas reading", "Luke 2:8-14"),
            Reference(73, Fixed<Show>(120), shows), // Angels from the Realms of Glory
            Reference(74, SermonTitle, shows),
            Reference(75, Fixed<Show>(121), shows), // Hark! the Herald Angels Sing
            Reference(76, Fixed<Show>(122), shows), // Joy to the World
            Reference(77, Blessing, shows),
        ],
        Variables =
        [
            new Variable { Name = "preacher", Value = "Pastor Lee" },
            new Variable { Name = "sermonTitle", Value = "Good Tidings of Great Joy" },
        ],
    };

    /// <summary>The weekly order, with Placeholders for what changes (SVC-030). Its Variables have names and no values (VAR-004).</summary>
    private static ServiceTemplate SundayMorning()
    {
        static PlaceholderItem Slot(int item, string label, Id<Category>? category, ShowKind? kind) =>
            new() { Id = Fixed<ServiceItem>(item), Placeholder = new PlaceholderSpec { Label = label, CategoryFilter = category, KindFilter = kind } };
        static ShowReferenceItem Always(int item, Id<Show> show) => new() { Id = Fixed<ServiceItem>(item), ShowId = show };

        return new()
        {
            Id = SundayMorningId,
            Name = "Sunday Morning",
            Items =
            [
                Always(80, Countdown),
                new ShowReferenceItem { Id = SundayMorningWelcomeItem, ShowId = WelcomeShow },
                Slot(82, "Opening song", null, ShowKind.Song),
                Always(83, Catechism),
                Slot(84, "Hymn", Hymns, null),
                Reading(85, "Scripture reading", ""),
                Slot(86, "Sermon", null, ShowKind.Presentation),
                Slot(87, "Communion liturgy", CommunionLiturgy, null),
                Slot(88, "Response song", Worship, null),
                Always(89, Fixed<Show>(105)), // Doxology
                Always(90, Blessing),
            ],
            Actions = [CountdownEnds(SundayMorningWelcomeItem)],
            Variables =
            [
                new Variable { Name = "preacher" },
                new Variable { Name = "sermonTitle" },
                new Variable { Name = "catechismQuestion" },
                new Variable { Name = "catechismAnswer" },
            ],
        };
    }

    /// <summary>When the countdown reaches zero, the welcome comes up (AS-04).</summary>
    private static TriggeredAction CountdownEnds(Id<ServiceItem> welcome) => new()
    {
        Trigger = new TimerExpired { TimerName = ServiceStart },
        Commands = [new GoToItem { ItemId = welcome }],
    };

    private static ShowReferenceItem Reference(int item, Id<Show> show, Dictionary<Id<Show>, Show> shows) => Reference(Fixed<ServiceItem>(item), show, shows);

    private static ShowReferenceItem Reference(Id<ServiceItem> item, Id<Show> show, Dictionary<Id<Show>, Show> shows) => new()
    {
        Id = item,
        ShowId = show,
        SkippedSlideIds = [.. shows[show].Slides.Where(s => s.SkippedByDefault).Select(s => s.Id)], // SVC-027
    };

    private static ScriptureItem Reading(int item, string label, string reference) => new()
    {
        Id = Fixed<ServiceItem>(item),
        Scripture = new ScriptureSpec { Label = label, BibleId = BibleId.ToString(), Reference = reference },
    };

    private static Id<T> Fixed<T>(int n) => new(Guid.Parse($"5a3e0001-0000-4000-8000-{n:D12}"));
}
