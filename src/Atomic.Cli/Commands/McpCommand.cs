using Atomic.Core.IO;
using Atomic.Mcp;

namespace Atomic.Cli.Commands;

/// <summary>
/// atomic mcp [--root &lt;dir&gt;]: runs a read-only MCP server over stdio.
/// stdout belongs to the protocol, so this command writes nothing to it itself;
/// errors go to stderr. MCP clients start servers from arbitrary folders, so
/// --root names the corpus explicitly.
/// </summary>
public class McpCommand(IFileSystem fileSystem, TextWriter? errorWriter = null) : ICommand
{
    private const string Usage = "Usage: atomic mcp [--root <corpus folder>]";

    private readonly TextWriter _error = errorWriter ?? System.Console.Error;

    public bool Use(string command)
    {
        return command.Equals("mcp", StringComparison.CurrentCultureIgnoreCase);
    }

    public int Execute(string[] args)
    {
        if (!TryParseRoot(args, out var root))
        {
            _error.WriteLine(Usage);
            return 2;
        }

        var startPath = root ?? fileSystem.GetCurrentDirectory();
        if (root is not null && !fileSystem.DirectoryExists(startPath))
        {
            _error.WriteLine($"Error: folder not found: {startPath}");
            return 2;
        }

        var corpus = fileSystem.FindAtomicRoot(startPath);
        if (corpus is null)
        {
            _error.WriteLine($"Error: no .atomic directory found from {startPath}. Run `atomic init` first, or pass --root.");
            return 3;
        }

        try
        {
            AtomicMcpServer.RunAsync(corpus).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception ex)
        {
            _error.WriteLine($"Error: MCP server failed: {ex.Message}");
            return 1;
        }
    }

    private static bool TryParseRoot(string[] args, out string? root)
    {
        root = null;

        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] is "--root" && i + 1 < args.Length && root is null)
            {
                root = ExpandHome(args[++i]);
                continue;
            }

            return false;
        }

        return true;
    }

    // MCP client configs often pass "~/notes" without a shell to expand it.
    private static string ExpandHome(string path)
    {
        if (path == "~" || path.StartsWith("~/") || path.StartsWith(@"~\"))
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path.TrimStart('~', '/', '\\'));

        return Path.GetFullPath(path);
    }
}
