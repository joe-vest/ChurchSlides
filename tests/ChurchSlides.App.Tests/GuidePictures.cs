using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChurchSlides.App.Catalog;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Settings;
using ChurchSlides.App.Templates;
using ChurchSlides.App.Tests.Settings;
using ChurchSlides.Audio;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using NAudio.MediaFoundation;
using NAudio.Wave;

namespace ChurchSlides.App.Tests;

/// <summary>Runs only when <c>CHURCHSLIDES_PICTURES</c> is set: its value is the folder to write to, such as <c>docs/user/images</c>'s full path.</summary>
public sealed class PicturesFactAttribute : FactAttribute
{
    public PicturesFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("CHURCHSLIDES_PICTURES") is null)
            Skip = "The guide's pictures: set CHURCHSLIDES_PICTURES to the folder to write them to (C11.6c).";
    }
}

/// <summary>
/// Takes every picture of the user guide (HLP-001, C11.6c): the app's own windows on a new sample Library, opened as the
/// app opens them. Windows are drawn to a file, not photographed, so nothing else on the screen gets in; the title bar is
/// drawn here. No real address, folder or church's song shows. Run: <c>scripts/pictures.ps1</c>.
/// </summary>
[Collection(nameof(LeakTests))]
public sealed class GuidePictures : IDisposable
{
    private const double TitleBarHeight = 32;

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-pictures-" + Guid.NewGuid().ToString("N"));
    private readonly string target = Environment.GetEnvironmentVariable("CHURCHSLIDES_PICTURES") ?? "";

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private sealed class SundayClock : IClock
    {
        private static readonly DateTime Sunday = new(2026, 12, 27, 10, 22, 0);
        public DateTimeOffset Now { get; } = new(Sunday, TimeZoneInfo.Local.GetUtcOffset(Sunday));
    }

    [PicturesFact]
    public void HLP_001_take_the_pictures_of_the_guide() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var folder = Path.Combine(root, "Library");
        var paths = new LocalDataPaths(Path.Combine(root, "Local"));
        var library = new FolderLibrary(folder);
        Assert.Empty(SampleSetup.Write(library, paths.BibleCacheFolder));
        AddUnusedMedia(folder);
        foreach (var name in new[] { "parchment.jpg", "linen.jpg" }) Smooth(Path.Combine(folder, "media", "images", name));

        var clock = new SundayClock();
        var log = new FileLog(paths.LogFile);
        DisplayInfo[] displays =
        [
            new(@"\\.\DISPLAY1", new PixelRect(0, 0, 1920, 1080), IsPrimary: true, RefreshHz: 60),
            new(@"\\.\DISPLAY2", new PixelRect(1920, 0, 1440, 900), IsPrimary: false, RefreshHz: 60),
        ];
        using var composition = new Composition(paths, folder, clock, displays, log, new NAudioPlayer(folder, log.Write), new NAudioPlayer(folder, log.Write));
        using var shows = new ShowEditors(composition, log);
        using var services = new ServiceEditors(composition, shows);
        using var templates = new TemplateEditors(composition, log);
        var amazingGrace = composition.Loaded.Shows.Single(s => s.Title == "Amazing Grace");
        var owner = new Window();

        Home(composition, log);
        Output(composition, amazingGrace);

        shows.OpenCatalog(); // after Home went Live, so its use columns are filled
        var catalog = (CatalogViewModel)Take("catalog", shows.Windows.Last()).DataContext;
        var categories = catalog.NewCategories();
        categories.Selected = composition.Loaded.Categories.Single(c => c.Name == "Hymns");
        Take("categories", Show(new CategoriesWindow(categories)));
        shows.Windows.Last().Close();

        shows.Open(amazingGrace.Id, owner);
        Take("show-editor", shows.Windows.Last(), w =>
        {
            var vm = ((ShowEditorWindow)w).ViewModel;
            vm.SelectBox(vm.Boxes[0].Id);
        }).Close();
        shows.Open(composition.Loaded.Shows.Single(s => s.Title == "Service countdown").Id, owner);
        Take("show-editor-actions", shows.Windows.Last(), w =>
        {
            ((ShowEditorWindow)w).ActionsTab.IsSelected = true;
            ((ShowEditorWindow)w).ViewModel.ActionOwnerIndex = 1; // the first slide
        }).Close();

        services.OpenServices();
        Take("services", services.Windows.First()).Close();
        services.Open(StarterLibrary.SundayServiceId, owner);
        Take("service-editor", services.Windows.Last(), w =>
        {
            var vm = ((ServiceEditorWindow)w).ViewModel;
            vm.SelectItem(vm.Service.Items[5].Id); // Amazing Grace
        });
        Take("service-editor-variables", services.Windows.Last(), w => ((ServiceEditorWindow)w).VariablesTab.IsSelected = true).Close();

        templates.OpenTemplates();
        Take("templates", templates.Windows.First(), w =>
        {
            var vm = ((TemplatesWindow)w).ViewModel;
            vm.Selected = vm.Items.Single(t => t.Name == "Hymns");
        }).Close();
        templates.Open(composition.Loaded.Templates.Single(t => t.Name == "Hymns").Id, owner);
        Take("template-editor", templates.Windows.Last()).Close();

        SettingsWindow(composition, paths);
        Dialogs(composition, amazingGrace);

        // These change the Library, so they come last.
        var done = Assert.IsType<ServiceResult.Done>(composition.Services(_ => false, _ => false).CreateFromTemplate(StarterLibrary.SundayMorningId, "Sunday Morning", new DateOnly(2027, 1, 3)));
        var made = library.Services.Load(done.ServiceId!.Value)!.Result.Value!;
        services.Open(made.Id, owner, made.Items.OfType<PlaceholderItem>().First().Id);
        Take("quick-start-fill", services.Windows.Last(), w =>
        {
            var search = ((ServiceEditorWindow)w).ViewModel.Search;
            search.Text = "amazing";
            Dispatching.For(500);
            search.Selected = search.Results.First(r => r.Title == "Amazing Grace");
        }).Close();
        AudioTab(composition, shows, folder, owner);
    });

    private void Home(Composition composition, FileLog log)
    {
        var remote = new FakeRemoteSwitch();
        remote.Set(RemoteStatus.Off with { State = RemoteRunState.Running }); // so its button shows
        using var vm = new OperatorViewModel(composition, log, new OperatorPrompts(() => null), remote);
        using var readout = new SystemReadout(composition.Frames);
        var window = new MainWindow(vm, readout, composition.CurrentPreview, composition.NextPreview) { WindowState = WindowState.Normal, Width = 1440, Height = 860 };
        Show(window);
        var session = composition.Session!;
        session.StartPresenting(ServiceMode.Live, CommandOrigin.Operator); // logs the Shows, for the Catalog's use columns
        Dispatching.For(300);
        session.StopPresenting(CommandOrigin.Operator);
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        session.GoToItem(session.State.Service.Items[5].Id, CommandOrigin.Operator); // Amazing Grace
        Dispatching.For(2000);
        session.Next(CommandOrigin.Operator); // a second fade, so the status line isn't about the first, which also loads everything
        Dispatching.For(1000);
        session.Previous(CommandOrigin.Operator);
        Dispatching.For(1000);
        Take("home", window);
        session.StopPresenting(CommandOrigin.Operator);
        window.Close();
    }

    private void Output(Composition composition, Show show)
    {
        var model = SlideResolver.Resolve(show.Slides[0], new ResolutionContext { Templates = composition.Loaded.TemplateSet, Library = composition.Loaded.Settings, Show = show });
        var background = BitmapFrame.Create(new Uri(model.Background.MediaPath!.Value.ResolveUnder(composition.Library.Layout.Root)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var file = Path.Combine(root, "output.png");
        RenderHarness.RenderToPng(model, new PixelSize(960, 600), CanvasAspect.Ratio16x10, new SlideImages(background, []), file);
        Save("output", BitmapFrame.Create(new Uri(file), BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
    }

    private void SettingsWindow(Composition composition, LocalDataPaths paths)
    {
        var prompts = new FakeSettingsPrompts();
        var model = new SettingsViewModel(
            composition.Settings(), composition.Loaded, composition.Library.Layout, new LocalSettingsStore(paths), composition.Library.Layout.Root, () => composition.Displays,
            _ => { }, () => false, prompts, new CcliReportViewModel(composition.Library.UsageLogs, composition.Clock, prompts, _ => { }),
            new SettingsBiblesViewModel(composition.Loaded, composition.Library, composition.BibleCacheFolder, prompts, composition.ApplyChanges),
            new FakeRemoteSwitch(), composition.InstalledFonts, new FakeProjectorSwitch(), () => []);
        Take("settings", Show(new SettingsWindow(model))).Close();
    }

    private void Dialogs(Composition composition, Show amazingGrace)
    {
        var categories = composition.Loaded.Categories;
        var hymns = categories.Single(c => c.Name == "Hymns").Id;

        var fromText = new NewShowFromTextViewModel(categories, hymns, _ => false) { Text = HolyHolyHoly.ReplaceLineEndings("\n") };
        Take("new-show-from-text", Show(new NewShowFromTextWindow(fromText))).Close();

        var import = new FreeShowImportViewModel(categories, hymns, () => @"D:\FreeShow", (_, _) => FreeShowSongs(amazingGrace),
            title => composition.Loaded.Shows.Any(s => s.Title == title), (_, _, _, _) => throw new NotSupportedException(), _ => { });
        var importWindow = Show(new FreeShowImportWindow(import));
        _ = import.ChooseFolderAsync();
        Dispatching.Until(() => import.Rows.Count > 0 && !import.IsBusy);
        foreach (var row in import.Rows.Where(r => r.Title is "Be Thou My Vision" or "Holy, Holy, Holy" or "Rock of Ages")) row.IsTicked = true;
        Take("import-freeshow", importWindow).Close();

        var host = amazingGrace with { DefaultTemplateId = composition.Loaded.Templates.Single(t => t.Name == "Scripture").Id };
        var scripture = new InsertScriptureViewModel(host, composition.Loaded, composition.ScriptureEditing()) { Reference = "Rom 8:28-30" };
        Take("insert-scripture", Show(new InsertScriptureWindow(scripture))).Close();

        var unused = new UnusedMediaViewModel(composition.FindUnusedMedia, composition.Library.Layout.Root, new ShellRecycleBin(), _ => { });
        var unusedWindow = Show(new UnusedMediaWindow(unused));
        Dispatching.Until(() => unused.Rows.Count > 0);
        unused.Rows[^1].IsTicked = true;
        Take("clean-up-media", unusedWindow).Close();

        var remote = new FakeRemoteSwitch();
        remote.Set(RemoteStatus.Off with { State = RemoteRunState.Running });
        Take("phone-remote", Show(new PhoneRemoteWindow(remote))).Close();
    }

    /// <summary>The sample has no audio, so a made-up recording is attached to one song: chords that swell and fade.</summary>
    private void AudioTab(Composition composition, ShowEditors shows, string folder, Window owner)
    {
        var path = LibraryRelativePathOf("media/audio/leaning.mp3");
        Directory.CreateDirectory(Path.GetDirectoryName(path.ResolveUnder(folder))!);
        MediaFoundationApi.Startup();
        MediaFoundationEncoder.EncodeToMp3(new Chords(seconds: 132).ToWaveProvider16(), path.ResolveUnder(folder), 128_000);

        var song = composition.Loaded.Shows.Single(s => s.Title == "Leaning on the Everlasting Arms");
        double[] cues = [24.5, 44, 66.5, 86, 108.5];
        var withAudio = song with
        {
            Audio = new AudioTrack { MediaPath = path, Cues = [.. cues.Select((at, i) => new Domain.Model.Cue(song.Slides[i + 1].Id, TimeSpan.FromSeconds(at)))] },
        };
        composition.Loaded.Put(withAudio);
        Assert.True(composition.Library.Shows.Save(withAudio, composition.Library.Shows.Load(song.Id)?.Stamp).Succeeded);
        shows.Open(song.Id, owner);
        Take("show-editor-audio", shows.Windows.Last(), w =>
        {
            ((ShowEditorWindow)w).AudioTab.IsSelected = true;
            ((ShowEditorWindow)w).ViewModel.Audio.SelectedRowIndex = 1;
            Dispatching.For(3000); // the waveform is read in the background
        }).Close();
    }

    private static Domain.LibraryRelativePath LibraryRelativePathOf(string path) => Domain.LibraryRelativePath.Create(path);

    private static void AddUnusedMedia(string folder)
    {
        void Add(string name, int bytes)
        {
            var file = Path.Combine(folder, "media", name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, new byte[bytes]);
        }
        Add("audio/practice-recording.mp3", 4_310_000);
        Add("images/easter-2025.jpg", 812_000);
        Add("images/harvest.jpg", 655_000);
        Add("images/old-logo.png", 48_000);
    }

    /// <summary>Takes the paper's grain out: it can't be seen at this size, and a PNG with it is over the guide's limit.</summary>
    private static void Smooth(string file)
    {
        var full = BitmapFrame.Create(new Uri(file), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var small = new CachedBitmap(new TransformedBitmap(full, new ScaleTransform(0.04, 0.04)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var smooth = new TransformedBitmap(small, new ScaleTransform((double)full.PixelWidth / small.PixelWidth, (double)full.PixelHeight / small.PixelHeight));
        RenderOptions.SetBitmapScalingMode(smooth, BitmapScalingMode.HighQuality);
        var encoder = new PngBitmapEncoder(); // the name stays .jpg; Windows goes by the content
        encoder.Frames.Add(BitmapFrame.Create(smooth));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }

    private static FreeShowFolderContents FreeShowSongs(Show like)
    {
        ImportedSlide Slide(int n) => new($"Verse {n}", null, false, like.Slides[0].TextBoxes[0].Content);
        (string Title, int Slides, string Category)[] songs =
        [
            ("Abide with Me", 5, "Songs"), ("Advent candles", 4, "Presentations"), ("All Hail the Power of Jesus' Name", 5, "Songs"), ("Amazing Grace", 5, "Songs"),
            ("Be Thou My Vision", 5, "Songs"), ("Blessed Assurance", 6, "Songs"), ("Church picnic", 2, "Presentations"), ("Fairest Lord Jesus", 4, "Songs"),
            ("Holy, Holy, Holy", 4, "Songs"), ("It Is Well with My Soul", 8, "Songs"), ("Joy to the World", 4, "Songs"), ("Nearer, My God, to Thee", 5, "Songs"),
            ("Rock of Ages", 4, "Songs"), ("Silent Night", 3, "Songs"), ("What a Friend We Have in Jesus", 3, "Songs"),
        ];
        return new(
            [.. songs.Select(s => new FreeShowFile(s.Title + ".show", new FreeShowShow(s.Title, s.Category, [.. Enumerable.Range(1, s.Slides).Select(Slide)], null), null))],
            ["Presentations", "Songs"]);
    }

    /// <summary>The words of Lesson 3, with its mistake corrected.</summary>
    private const string HolyHolyHoly = """
        Holy, Holy, Holy

        Verse 1
        Holy, holy, holy! Lord God Almighty!
        Early in the morning our song shall rise to Thee;
        Holy, holy, holy! Merciful and mighty!
        God in three Persons, blessed Trinity!

        Verse 2
        Holy, holy, holy! All the saints adore Thee,
        Casting down their golden crowns around the glassy sea;
        Cherubim and seraphim falling down before Thee,
        Which wert, and art, and evermore shalt be.
        """;

    // ---- Taking a picture ----

    private static Window Show(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -6000;
        window.Show();
        return window;
    }

    private Window Take(string name, Window window, Action<Window>? prepare = null)
    {
        window.Left = -6000;
        Dispatching.Until(() => window.IsLoaded);
        Dispatching.For(300);
        prepare?.Invoke(window);
        Dispatching.For(1200); // thumbnails and previews are drawn in the background
        var content = (FrameworkElement)VisualTreeHelper.GetChild(window, 0);
        var client = new RenderTargetBitmap((int)content.ActualWidth, (int)content.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        client.Render(content);

        var picture = new DrawingVisual();
        using (var dc = picture.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, client.PixelWidth, client.PixelHeight + TitleBarHeight));
            DrawTitleBar(dc, window, client.PixelWidth);
            dc.DrawImage(client, new Rect(0, TitleBarHeight, client.PixelWidth, client.PixelHeight));
            dc.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0xC4, 0xC7, 0xCC)), 1), new Rect(0.5, 0.5, client.PixelWidth - 1, client.PixelHeight + TitleBarHeight - 1));
        }
        var bitmap = new RenderTargetBitmap(client.PixelWidth, client.PixelHeight + (int)TitleBarHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(picture);
        Save(name, bitmap);
        return window;
    }

    private static void DrawTitleBar(DrawingContext dc, Window window, double width)
    {
        static FormattedText Words(string text, string font, double size) =>
            new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(font), size, Brushes.Black, 1);

        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)), null, new Rect(0, 0, width, TitleBarHeight));
        var icon = BitmapFrame.Create(new Uri(Path.Combine(AppContext.BaseDirectory, "ChurchSlides.ico"))).Decoder.Frames.OrderBy(f => Math.Abs(f.PixelWidth - 16)).First();
        dc.DrawImage(icon, new Rect(10, 8, 16, 16));
        dc.DrawText(Words(window.Title, "Segoe UI", 12), new Point(34, 8));
        var buttons = window.ResizeMode == ResizeMode.NoResize ? "\uE8BB" : "\uE8BB\uE922\uE921"; // close, maximize, minimize
        for (var i = 0; i < buttons.Length; i++)
            dc.DrawText(Words(buttons[i].ToString(), "Segoe MDL2 Assets", 10), new Point(width - 28 - (46 * i), 11));
    }

    /// <summary>A PNG in full color, or with every second to fourth shade only, the first that is within the guide's limit.</summary>
    private void Save(string name, BitmapSource bitmap)
    {
        var (width, height, stride) = (bitmap.PixelWidth, bitmap.PixelHeight, bitmap.PixelWidth * 3);
        var pixels = new byte[stride * height];
        new FormatConvertedBitmap(bitmap, PixelFormats.Bgr24, null, 0).CopyPixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
        byte[] Png(int step)
        {
            var shades = Array.ConvertAll(pixels, b => (byte)Math.Min(255, (b + (step / 2)) / step * step));
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr24, null, shades, stride)));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            return stream.ToArray();
        }

        var limit = name == "home" ? 250 : 150; // KB; Home shows many slides at once (WRITING-GUIDE, Screenshots)
        var file = Enumerable.Range(1, 4).Select(Png).FirstOrDefault(f => f.Length <= limit * 1024);
        Assert.True(file is not null, $"{name}.png is over the guide's limit of {limit} KB.");
        Directory.CreateDirectory(target);
        File.WriteAllBytes(Path.Combine(target, name + ".png"), file);
    }

    private sealed class Chords(int seconds) : ISampleProvider
    {
        private long position;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);

        public int Read(Span<float> buffer)
        {
            var left = ((long)seconds * 44100 * 2) - position;
            var count = (int)Math.Min(buffer.Length, left);
            for (var i = 0; i < count; i++)
            {
                var t = (position + i) / 2 / 44100.0;
                var swell = 0.35 + (0.3 * Math.Abs(Math.Sin(t * 0.7))) + (0.2 * Math.Abs(Math.Sin(t * 2.9)));
                var beat = Math.Exp(-(t % 0.75) * 1.6);
                buffer[i] = (float)(swell * beat * 0.3 * (Math.Sin(t * 1382) + Math.Sin(t * 1742) + Math.Sin(t * 2073)));
            }
            position += count;
            return count;
        }
    }
}
