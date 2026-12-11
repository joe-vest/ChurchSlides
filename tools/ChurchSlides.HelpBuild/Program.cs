using ChurchSlides.HelpBuild;

// C11.1 decision 1: arguments only; the work is in HelpBuilder.
// Usage: ChurchSlides.HelpBuild <guide folder> [<output folder>] [--version <version>] [--kit] [--report]
//   no output folder: check only; --kit: first write GUIDE-MAP.md and UI-LABELS.md into ../user-work;
//   --report: print the skeleton topics and the requirements no topic covers (never fails).
var paths = new List<string>();
var version = "";
var kit = false;
var report = false;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--version" && i + 1 < args.Length)
        version = args[++i];
    else if (args[i] == "--kit")
        kit = true;
    else if (args[i] == "--report")
        report = true;
    else
        paths.Add(args[i]);
}
if (paths.Count is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: ChurchSlides.HelpBuild <guide folder> [<output folder>] [--version <version>] [--kit] [--report]");
    return 2;
}

var source = Path.GetFullPath(paths[0]);
// The kit is written before the checks, so a new label in UI-LABELS.md is there for the bold check (decision 14).
if (kit)
    KitFiles.Write(source);
var result = HelpBuilder.Build(source, paths.Count == 2 ? Path.GetFullPath(paths[1]) : null, version);
// Errors in MSBuild's "error: text" form fail the build; warnings are printed as notes, so -warnaserror doesn't fail on them.
foreach (var warning in result.Warnings)
    Console.WriteLine($"User guide note: {Path.Combine(source, warning)}");
foreach (var error in result.Errors)
    Console.Error.WriteLine($"error: user guide: {Path.Combine(source, error)}");
if (report)
{
    var traceability = Path.Combine(source, "..", "TRACEABILITY.md");
    Console.Write(Coverage.Report(source, File.Exists(traceability) ? File.ReadAllText(traceability) : ""));
}
return result.Errors.Count == 0 ? 0 : 1;
