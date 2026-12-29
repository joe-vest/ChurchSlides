using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>A <see cref="SlideTextEditor"/> in an off-screen window, so it is laid out and can take keyboard focus.</summary>
internal sealed class EditorHost : IDisposable
{
    private readonly Window window;

    public EditorHost()
    {
        Editor = new SlideTextEditor();
        window = new Window
        {
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = true,
            SizeToContent = SizeToContent.WidthAndHeight,
            Left = -20000,
            Top = -20000,
            Content = new Grid { Children = { Editor } },
        };
        window.Show();
        window.Activate();
    }

    public SlideTextEditor Editor { get; }

    public SlideTextEditor Load(RichText text, TextDefaults? defaults = null, SlideTextBox? box = null, Size? size = null, double canvasHeight = 540)
    {
        Editor.Load(text, defaults ?? EditorSamples.All[0].Defaults, box ?? EditorSamples.PlainBox, size ?? new Size(768, 378), canvasHeight);
        Editor.Focus();
        Keyboard.Focus(Editor);
        Run();
        return Editor;
    }

    /// <summary>Types as the keyboard would. The control inserts typed text at Background priority, so this waits for it, once for all the keys.</summary>
    public void Type(params string[] keys)
    {
        Editor.Focus();
        foreach (var text in keys)
            TextCompositionManager.StartComposition(new TextComposition(InputManager.Current, Editor, text));
        Run();
    }

    /// <summary>Lets queued dispatcher work (typing, posted pastes) run.</summary>
    public static void Run() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

    public void Dispose() => window.Close();

    /// <summary>Where each line starts in the editor, as offsets in the model's plain text.</summary>
    public List<int> EditorLineStarts()
    {
        Editor.UpdateLayout();
        var doc = Editor.Document;
        var starts = new List<int>();
        var line = doc.ContentStart.GetLineStartPosition(0);
        while (line is not null)
        {
            var offset = TextOffsets.Offset(doc, line);
            if (starts.Count == 0 || starts[^1] != offset) starts.Add(offset);
            var next = line.GetLineStartPosition(1, out var moved);
            if (moved == 0) break;
            line = next;
        }
        return starts;
    }

    /// <summary>
    /// Where each line starts in the renderer's layout of the same text (tokens as markup, as outside a Service,
    /// VAR-003). A highlight geometry per character: slow, for tests only.
    /// </summary>
    public static List<int> RendererLineStarts(RichText text, TextDefaults defaults, SlideTextBox box, Size boxSize, double canvasHeight) =>
        RendererLayout(text, defaults, box, boxSize, canvasHeight).Starts;

    /// <summary>The renderer's line starts and its laid-out box (indent and list markers as the resolver gives them, SLD-024).</summary>
    public static (List<int> Starts, LaidOutBox Laid) RendererLayout(RichText text, TextDefaults defaults, SlideTextBox box, Size boxSize, double canvasHeight)
    {
        var canvasWidth = (int)Math.Ceiling(boxSize.Width);
        var canvas = new PixelSize(canvasWidth, (int)canvasHeight);
        var render = new RenderTextBox
        {
            Geometry = new RectRelative(0, 0, boxSize.Width / canvasWidth, boxSize.Height / canvasHeight),
            HAlign = box.HAlign ?? defaults.HAlign,
            VAlign = box.VAlign ?? defaults.VAlign,
            LineSpacing = box.LineSpacing ?? defaults.LineSpacing,
            IndentStep = 1.5 * defaults.FontSizeRelative,
            Paragraphs = [.. text.Paragraphs.Select((p, i) => new RenderParagraph
            {
                Runs = [.. p.Inlines.Select(inline => Run(inline, defaults))],
                Indent = p.ClampedIndent(),
                Marker = ListNumbering.Markers(text.Paragraphs)[i],
            })],
        };
        var laid = TextLayout.Layout(render, canvas);
        var starts = new List<int>();
        var offset = 0;
        var lines = text.ToPlainText().Split('\n');
        for (var k = 0; k < lines.Length; k++)
        {
            starts.Add(offset);
            Rect? previous = null;
            for (var i = 0; i < lines[k].Length; i++)
            {
                if (laid.Paragraphs[k].Text.BuildHighlightGeometry(default, i, 1) is not { } geometry) continue;
                var bounds = geometry.Bounds;
                if (previous is { } p && bounds.Top >= p.Bottom - 1 && starts[^1] != offset + i) starts.Add(offset + i);
                previous = bounds;
            }
            offset += lines[k].Length + 1;
        }
        return (starts, laid);
    }

    /// <summary>Where each paragraph's first character starts in the editor, in its pixels.</summary>
    public List<double> EditorParagraphStarts()
    {
        Editor.UpdateLayout();
        return [.. FlowConverter.AllParagraphs(Editor.Document.Blocks).Select(p => p.ContentStart.GetCharacterRect(System.Windows.Documents.LogicalDirection.Forward).X)];
    }

    private static RenderRun Run(Domain.Text.Inline inline, TextDefaults d) => new RenderTextRun
    {
        Text = inline switch
        {
            TextRun run => run.Text,
            TokenRun token => token.Token.ToMarkup(),
            _ => "",
        },
        Style = new RunStyle
        {
            FontFamily = inline.Format?.FontFamily ?? d.FontFamily,
            FontSize = inline.Format?.FontSize ?? d.FontSizeRelative,
            ColorHex = inline.Format?.ColorHex ?? d.ColorHex,
            Bold = inline.Format?.Bold ?? d.Bold,
            Italic = inline.Format?.Italic ?? d.Italic,
        },
    };
}
