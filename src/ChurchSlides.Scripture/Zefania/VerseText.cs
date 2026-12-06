using System.Text;
using System.Xml.Linq;

namespace ChurchSlides.Scripture.Zefania;

/// <summary>
/// The plain text of a VERS element (SCR-002, C7.1 decision 3): all text inside it except inside NOTE and XREF
/// (footnotes and cross-references); other markup keeps its text; BR is a space; whitespace runs collapse to one
/// space and the ends are trimmed. Square brackets stay as they are in the file.
/// </summary>
public static class VerseText
{
    public static string Of(XElement verse)
    {
        ArgumentNullException.ThrowIfNull(verse);
        var text = new StringBuilder();
        Append(verse, text);
        return Collapse(text.ToString());
    }

    private static void Append(XElement element, StringBuilder text)
    {
        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XText t:
                    text.Append(t.Value);
                    break;
                case XElement e when ZefaniaReader.Is(e.Name.LocalName, "NOTE") || ZefaniaReader.Is(e.Name.LocalName, "XREF"):
                    break;
                case XElement e when ZefaniaReader.Is(e.Name.LocalName, "BR"):
                    text.Append(' ');
                    break;
                case XElement e:
                    Append(e, text);
                    break;
            }
        }
    }

    /// <summary>Whitespace runs become one space; the ends are trimmed.</summary>
    public static string Collapse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var text = new StringBuilder(value.Length);
        var space = false;
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                space = text.Length > 0;
                continue;
            }
            if (space)
                text.Append(' ');
            space = false;
            text.Append(c);
        }
        return text.ToString();
    }
}
