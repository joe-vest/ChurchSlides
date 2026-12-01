using System.Text;
using System.Windows;
using System.Windows.Documents;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.App.Editing;

/// <summary>
/// What the slide editor puts on the clipboard and what a paste becomes (C2.3 decision 11). Our own copies carry the
/// model fragment as JSON and paste back exactly. Other rich text keeps bold, italic and underline only (S3-1, owner
/// 2026-11-29; C3.1L decision 10), so font, size and color come from the Template (TPL-024); its lists and indent stay
/// (SLD-024). <c>{{...}}</c> markup becomes tokens.
/// </summary>
public static class EditorClipboard
{
    /// <summary>The clipboard format our own copies carry.</summary>
    public const string ModelFormat = "ChurchSlides.RichText";

    public static void Write(IDataObject data, RichText fragment)
    {
        data.SetData(ModelFormat, RichTextJson.Serialize(fragment));
        data.SetData(DataFormats.UnicodeText, fragment.ToPlainText().Replace("\n", Environment.NewLine, StringComparison.Ordinal));
    }

    public static RichText Read(IDataObject data)
    {
        if (data.GetDataPresent(ModelFormat) && data.GetData(ModelFormat) is string json && RichTextJson.Deserialize(json) is { } own)
            return RichTextEdit.Normalize(own);

        var rich = data.GetDataPresent(DataFormats.Xaml) ? DataFormats.Xaml
            : data.GetDataPresent(DataFormats.Rtf) ? DataFormats.Rtf
            : null;
        if (rich is not null && data.GetData(rich) is string content && FromRich(content, rich) is { } formatted)
            return formatted;

        var plain = data.GetData(DataFormats.UnicodeText) as string ?? data.GetData(DataFormats.Text) as string ?? "";
        return RichTextEdit.FromPlainText(plain.TrimEnd('\r', '\n'));
    }

    /// <summary>
    /// Rich text loaded into a bare document and read back with bold, italic and underline only. Only <c>true</c> survives: a
    /// pasted run that is merely not bold shouldn't override a bold Template (TPL-024).
    /// </summary>
    private static RichText? FromRich(string content, string format)
    {
        var doc = new FlowDocument();
        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            new TextRange(doc.ContentStart, doc.ContentEnd).Load(stream, format);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Xml.XmlException or System.Windows.Markup.XamlParseException)
        {
            return null;
        }
        var text = RichTextEdit.KeepEmphasis(FlowConverter.ToModel(doc, 1));
        var trimmed = TrimTrailingEmpty(text);
        return RichTextEdit.Normalize(trimmed with
        {
            Paragraphs = [.. trimmed.Paragraphs.Select(p => p with
            {
                Inlines = [.. p.Inlines.Select(i => i with { Format = OnlyTrue(i.Format) })],
            })],
        });
    }

    private static RunFormat? OnlyTrue(RunFormat? f) => f is null ? null : new RunFormat
    {
        Bold = f.Bold == true ? true : null,
        Italic = f.Italic == true ? true : null,
        Underline = f.Underline == true ? true : null,
    };

    /// <summary>A copy from another program usually ends with an empty paragraph, which would add a line here.</summary>
    private static RichText TrimTrailingEmpty(RichText text)
    {
        var paragraphs = text.Paragraphs;
        while (paragraphs.Length > 1 && paragraphs[^1].Inlines.IsEmpty)
            paragraphs = paragraphs.RemoveAt(paragraphs.Length - 1);
        return text with { Paragraphs = paragraphs };
    }
}
