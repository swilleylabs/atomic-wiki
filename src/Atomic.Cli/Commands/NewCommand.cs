using Atomic.Core;
using Atomic.Core.IO;

namespace Atomic.Cli.Commands;

public class NewCommand(
    IConsole console,
    IFileSystem fileSystem,
    IAtomicEngine engine,
    IMarkdownParser markdownParser) : ICommand
{
    public bool Use(string command)
    {
        return command.Equals("new", StringComparison.CurrentCultureIgnoreCase);
    }

    public int Execute(string[] args)
    {
        switch (args.Length)
        {
            case 1:
                return Create("Untitled");
            case 2:
                return Create(args[1]);
        }

        console.WriteLineError("Usage: atomic new");
        console.WriteLineError("Usage: atomic new \"Title\"");

        return 1;
    }

    private int Create(string title)
    {
        var currentDirectory = fileSystem.GetCurrentDirectory();
        var findResult = fileSystem.FindAtomicRoot(currentDirectory);
        if (findResult is null)
        {
            console.WriteLineError("No .atomic directory found.");
            return 3;
        }

        string fileName;
        var version = 0;

        do
        {
            fileName = DetermineFileNameOnConflict(title, version);
            version++;
        } while (fileSystem.FileExists(fileSystem.PathCombine(currentDirectory, fileName)));

        var filePath = fileSystem.PathCombine(currentDirectory, fileName);
        var meta = new DocumentMeta();
        var fullMarkdown = markdownParser.Serialize(meta, $"# {title}");

        // Index under the corpus-relative path, the key `atomic index` uses for
        // every note. An absolute path here made the next index run add a duplicate.
        var relativePath = fileSystem.GetRelativePath(findResult.Root, filePath);
        var document = new AtomicDocument(relativePath, new AtomicDocumentContent(fullMarkdown, markdownParser));

        fileSystem.WriteAllText(filePath, document.Content.Value);
        console.WriteLine($"Created {relativePath}");

        try
        {
            engine.Index(document, findResult.IndexDir.Path, "");
        }
        catch (IndexOutOfDateException)
        {
            // The note exists; only search is behind. Adding to an old-format index isn't allowed.
            console.WriteLineWarning("The search index was built by an older version of Atomic, so the note " +
                                     "isn't searchable yet. Run `atomic index` to rebuild it.");
        }

        return 0;
    }

    private static string GetSafeFileName(string title, string extension)
    {
        var fileName = $"{string.Join(" ", title.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries))}";
        if (!string.IsNullOrWhiteSpace(extension))
        {
            fileName = $"{fileName}.{extension}";
        }

        return fileName;
    }

    private static string DetermineFileNameOnConflict(string title, int version)
    {
        if (version == 0)
        {
            return GetSafeFileName(title, "md");
        }

        var fileName = GetSafeFileName(title, "");
        fileName = $"{fileName} ({version}).md";
        return fileName;
    }
}
