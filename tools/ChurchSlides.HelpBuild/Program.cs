using ChurchSlides.HelpBuild;

// C11.1 decision 1: arguments only; the work is in HelpBuilder.
// Usage: ChurchSlides.HelpBuild <guide folder> [<output folder>] [--version <version>]   (no output folder: check only)
var paths = new List<string>();
var version = "";
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--version" && i + 1 < args.Length)
        version = args[++i];
    else
        paths.Add(args[i]);
}
if (paths.Count is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: ChurchSlides.HelpBuild <guide folder> [<output folder>] [--version <version>]");
    return 2;
}

var source = Path.GetFullPath(paths[0]);
var result = HelpBuilder.Build(source, paths.Count == 2 ? Path.GetFullPath(paths[1]) : null, version);
// Errors in MSBuild's "error: text" form fail the build; warnings are printed as notes, so -warnaserror doesn't fail on them.
foreach (var warning in result.Warnings)
    Console.WriteLine($"User guide note: {Path.Combine(source, warning)}");
foreach (var error in result.Errors)
    Console.Error.WriteLine($"error: user guide: {Path.Combine(source, error)}");
return result.Errors.Count == 0 ? 0 : 1;
