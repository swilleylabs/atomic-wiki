using System.Diagnostics;
using Atomic.Core;
using Atomic.Core.Health;
using Atomic.Core.IO;
using Atomic.Core.Site;

namespace Atomic.Cli.Commands;

/// <summary>
/// atomic site [--open]: renders the corpus as static HTML pages in .atomic/site for reading
/// in a browser. Reads notes and the index; replaces only the site folder.
/// </summary>
public class SiteCommand(
    IConsole console,
    IFileSystem fileSystem,
    IAtomicEngine engine,
    IMarkdownParser markdownParser,
    Action<string>? openInBrowser = null) : ICommand
{
    private const string Usage = "Usage: atomic site [--open]";

    private readonly Action<string> _openInBrowser = openInBrowser ?? OpenInBrowser;

    public bool Use(string command)
    {
        return command.Equals("site", StringComparison.CurrentCultureIgnoreCase);
    }

    public int Execute(string[] args)
    {
        var options = args.Skip(1).ToList();
        var open = options.Remove("--open");
        if (options.Count > 0)
        {
            console.WriteLineError(Usage);
            return 2;
        }

        try
        {
            var corpus = fileSystem.FindAtomicRoot(fileSystem.GetCurrentDirectory());
            if (corpus is null)
            {
                console.WriteLineError("No .atomic directory found. Run `atomic init` first.");
                return 3;
            }

            var health = new AtomicHealth(fileSystem, engine, markdownParser).Inspect(corpus, readNotes: true);
            if (health.Graph is null || health.Index.NeedsRebuild)
            {
                console.WriteLineError(health.Graph is null
                    ? "This corpus hasn't been indexed yet. Run `atomic index` first."
                    : new IndexOutOfDateException().Message);
                return 6;
            }

            var result = new SiteGenerator(fileSystem, engine, markdownParser).Generate(corpus, health.Graph, health);

            console.WriteLineSuccess($"Wrote {result.NotePageCount} note page{(result.NotePageCount == 1 ? "" : "s")} " +
                                     $"and {result.TagPageCount} tag page{(result.TagPageCount == 1 ? "" : "s")}");
            console.WriteLine($"  open: {new Uri(result.IndexPage).AbsoluteUri}");

            if (!health.Index.UpToDate)
                console.WriteLineWarning("The index is out of date, so the site may be missing recent changes. " +
                                         "Run `atomic index` and then `atomic site` again, or keep `atomic watch --site` running.");

            if (open)
                _openInBrowser(result.IndexPage);

            return 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            console.WriteLineError($"Permission denied: {ex.Message}");
            return 5;
        }
        catch (Exception ex)
        {
            console.WriteLineError($"Site failed: {ex.Message}");
            return 1;
        }
    }

    private static void OpenInBrowser(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
}
