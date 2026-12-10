using System.Net;
using System.Text;

namespace ChurchSlides.HelpBuild;

/// <summary>
/// The parts of a page that come from the contents (C11.1 decision 4; USER-DOCS-PLAN 6.1, 6.2): the sidebar, breadcrumb,
/// Previous / Next, See also and the Contents page. They all read the same <see cref="Part"/> list, so they agree.
/// </summary>
internal static class PageShell
{
    public static string Encode(string text) => WebUtility.HtmlEncode(text);

    /// <summary>Replaces each <c>{{name}}</c> in the page template.</summary>
    public static string Fill(string template, IReadOnlyDictionary<string, string> slots)
    {
        var page = new StringBuilder(template);
        foreach (var (name, value) in slots)
            page.Replace("{{" + name + "}}", value);
        return page.ToString();
    }

    public static string Href(Topic to, string root) => root + to.Path + ".html";

    public static string Sidebar(IReadOnlyList<Part> parts, IReadOnlyDictionary<string, Topic> byPath, Topic? current, string root)
    {
        var html = new StringBuilder("<ul class=\"toc\">\n");
        foreach (var part in parts)
        {
            var open = current?.Part == part ? " open" : "";
            html.Append($"<li><details{open}><summary>{Encode(part.Title)}</summary><ul>\n");
            foreach (var topic in part.Paths.Select(p => byPath[p]))
            {
                var mark = topic == current ? " class=\"current\" aria-current=\"page\"" : "";
                html.Append($"<li><a href=\"{Href(topic, root)}\"{mark}>{Encode(topic.Title)}</a></li>\n");
            }
            html.Append("</ul></details></li>\n");
        }
        return html.Append("</ul>").ToString();
    }

    /// <summary>Help ▸ part ▸ title; just "Help" on Help home.</summary>
    public static string Breadcrumb(string? partTitle, string? title, string root)
    {
        if (title is null)
            return "Help";
        var crumbs = new StringBuilder($"<a href=\"{root}index.html\">Help</a>");
        if (partTitle is not null)
            crumbs.Append(" ▸ ").Append(Encode(partTitle));
        return crumbs.Append(" ▸ ").Append(Encode(title)).ToString();
    }

    public static string PrevNext(List<Topic> order, Topic current, string root)
    {
        var at = order.IndexOf(current);
        if (at < 0)
            return "";
        var html = new StringBuilder();
        if (at > 0)
            html.Append($"<a class=\"prev\" href=\"{Href(order[at - 1], root)}\">Previous: {Encode(order[at - 1].Title)}</a>");
        if (at < order.Count - 1)
            html.Append($"<a class=\"next\" href=\"{Href(order[at + 1], root)}\">Next: {Encode(order[at + 1].Title)}</a>");
        return html.ToString();
    }

    public static string SeeAlso(IEnumerable<Topic> topics, string root)
    {
        var items = topics.Select(t => $"<li><a href=\"{Href(t, root)}\">{Encode(t.Title)}</a>: {Encode(t.Summary)}</li>").ToList();
        return items.Count == 0 ? "" : "<h2>See also</h2>\n<ul>\n" + string.Join("\n", items) + "\n</ul>";
    }

    /// <summary>The Contents page body: each part with its topics' titles and summaries.</summary>
    public static string Contents(IReadOnlyList<Part> parts, IReadOnlyDictionary<string, Topic> byPath)
    {
        var html = new StringBuilder();
        foreach (var part in parts)
        {
            html.Append($"<h2>{Encode(part.Title)}</h2>\n<ul>\n");
            foreach (var topic in part.Paths.Select(p => byPath[p]))
                html.Append($"<li><a href=\"{Href(topic, "")}\">{Encode(topic.Title)}</a>: {Encode(topic.Summary)}</li>\n");
            html.Append("</ul>\n");
        }
        return html.ToString();
    }
}
