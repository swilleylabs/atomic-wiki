using Atomic.Core;
using Atomic.Core.IO;

namespace Atomic.Cli.Commands;

public class InitCommand(
    IConsole console,
    IFileSystem fileSystem,
    IAtomicInitializer initializer) : ICommand
{
    public bool Use(string command)
    {
        return command.Equals("init", StringComparison.CurrentCultureIgnoreCase);
    }

    public int Execute(string[] args)
    {
        try
        {
            var root = fileSystem.GetCurrentDirectory();
            var atomicDir = fileSystem.PathCombine(root, Constants.AtomicDirName);
            var configPath = fileSystem.PathCombine(atomicDir, Constants.ConfigFileName);

            if (initializer.IsInitialized(atomicDir))
            {
                console.WriteLineError("Atomic already initialized (.atomic directory exists).");
                return 4;
            }

            initializer.Initialize(atomicDir);

            var toml = GenerateDefaultConfig();
            fileSystem.WriteAllText(configPath, toml);

            console.WriteLine("Initialized Atomic");
            console.WriteLine($"  root:   {root}");
            console.WriteLine($"  config: {configPath}");
            console.WriteLine("");
            console.WriteLine("Next: atomic index");

            return 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            console.WriteLineError($"Permission denied: {ex.Message}");
            return 5;
        }
        catch (Exception ex)
        {
            console.WriteLineError($"Failed to initialize Atomic: {ex.Message}");
            return 1;
        }
    }

    private static string GenerateDefaultConfig()
    {
        // Keep this deliberately minimal.
        // No sections. No versioning. No magic.
        return
            """
            # Atomic configuration
            # This file is safe to edit manually.

            default_editor = "code"

            """;
    }
}
