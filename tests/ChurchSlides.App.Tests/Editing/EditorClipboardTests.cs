using System.Windows;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>What the editor copies and what a paste becomes (C2.3 decision 11, S3-1).</summary>
public class EditorClipboardTests
{
    private static void AssertRich(RichText expected, RichText actual) =>
        Assert.Equal(RichTextJson.Serialize(expected), RichTextJson.Serialize(actual));

    private const string WordLikeRtf =
        @"{\rtf1\ansi\deff0{\fonttbl{\f0 Calibri;}{\f1 Georgia;}}{\colortbl;\red255\green0\blue0;\red255\green255\blue0;}" +
        @"\f0\fs22 Plain, \b bold\b0 , \i italic\i0 , {\f1\fs48 big Georgia}, {\cf1 red}, \ul underlined\ulnone , {\highlight2 highlighted} and \{\{preacher\}\}.\par " +
        @"Second paragraph.\par}";

    [Fact]
    public void TPL_024_SLD_021a_paste_from_word_like_rtf_keeps_bold_italic_and_underline_only() => Sta.Run(() =>
    {
        var data = new DataObject();
        data.SetData(DataFormats.Rtf, WordLikeRtf);
        data.SetData(DataFormats.UnicodeText, "ignored when rich text is there");

        AssertRich(
            new RichText
            {
                Paragraphs =
                [
                    P(T("Plain, "), T("bold", new RunFormat { Bold = true }), T(", "), T("italic", new RunFormat { Italic = true }),
                      T(", big Georgia, red, "), T("underlined", new RunFormat { Underline = true }),
                      T(", highlighted and "), Tok("{{preacher}}"), T(".")),
                    P(T("Second paragraph.")),
                ],
            },
            EditorClipboard.Read(data));
    });

    [Fact]
    public void SLD_027_plain_text_markup_pastes_as_a_token() => Sta.Run(() =>
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, "Preacher: {{preacher}}\r\nnext\r\n");
        AssertRich(new RichText { Paragraphs = [P(T("Preacher: "), Tok("{{preacher}}")), P(T("next"))] }, EditorClipboard.Read(data));
    });

    [Fact]
    public void SLD_021_our_own_copy_pastes_back_exactly_and_carries_plain_text_for_other_programs() => Sta.Run(() =>
    {
        var fragment = All[5].Text;
        var data = new DataObject();
        EditorClipboard.Write(data, fragment);
        data.SetData(DataFormats.Rtf, WordLikeRtf); // ours wins over any other format

        AssertRich(fragment, EditorClipboard.Read(data));
        Assert.Equal(fragment.ToPlainText().Replace("\n", Environment.NewLine, StringComparison.Ordinal), data.GetData(DataFormats.UnicodeText));
    });

    [Fact]
    public void SLD_024_a_pasted_list_comes_in_as_a_list() => Sta.Run(() =>
    {
        const string xaml = "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><List><ListItem><Paragraph>one</Paragraph></ListItem>" +
            "<ListItem><Paragraph><Run FontWeight=\"Bold\">two</Run></Paragraph></ListItem></List></Section>";
        var data = new DataObject();
        data.SetData(DataFormats.Xaml, xaml);
        AssertRich(new RichText { Paragraphs = [L(ListKind.Bullet, 1, T("one")), L(ListKind.Bullet, 1, T("two", new RunFormat { Bold = true }))] }, EditorClipboard.Read(data));
    });
}
