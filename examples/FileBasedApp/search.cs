#:project ../../src/Atomic.Engine.Lucene/Atomic.Engine.Lucene.csproj
// Lucene.Net relies on reflection, so don't compile ahead of time (the file-based app default).
#:property PublishAot=false

// Search a corpus from a single C# file, using the Atomic libraries directly.
//
//   dotnet run examples/FileBasedApp/search.cs -- ~/knowledge "event sourcing"
//
// Read-only: it uses the index that `atomic index` (or `atomic watch`) keeps up to date.

using Atomic.Core;
using Atomic.Core.IO;
using Atomic.Core.Links;
using Atomic.Core.Search;
using Atomic.Engine.Lucene;
using Console = System.Console; // Atomic.Core.IO has its own Console

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: dotnet run search.cs -- <corpus folder> \"query\"");
    return 2;
}

var fileSystem = new FileSystem();
var folder = args[0].StartsWith('~')
    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), args[0].TrimStart('~', '/', '\\'))
    : Path.GetFullPath(args[0]);
var query = string.Join(' ', args[1..]);

var corpus = fileSystem.FindAtomicRoot(folder);
if (corpus is null)
{
    Console.Error.WriteLine($"No .atomic directory found from {folder}. Run `atomic init` there first.");
    return 3;
}

var engine = new LuceneEngine(fileSystem);
var graph = new LinkGraphStore(fileSystem).Load(corpus.IndexDir.Path);
if (graph is null || engine.NeedsRebuild(corpus.IndexDir.Path))
{
    Console.Error.WriteLine("The corpus isn't indexed, or its index is out of date. Run `atomic index` first.");
    return 6;
}

// The same ranking as `atomic search`: text relevance, boosted by backlinks.
var results = SearchRanker.Rank(engine.Search(new SearchQuery(query), corpus.IndexDir.Path), graph)
    .Take(5)
    .ToList();

if (results.Count == 0)
{
    Console.WriteLine($"No notes match \"{query}\".");
    return 0;
}

if (results[0].Hit.Fuzzy)
    Console.WriteLine("No exact matches; these are close spellings.");

foreach (var (result, rank) in results.Select((r, i) => (r, i + 1)))
    Console.WriteLine($"{rank}. {result.Hit.Title}  ({result.Path})  {result.Explain()}");

// Follow the links around the best match.
var top = results[0].Path;

var backlinks = graph.Backlinks(top).Select(l => l.Source).Distinct().ToList();
Console.WriteLine();
Console.WriteLine($"Linked from {top}: {(backlinks.Count == 0 ? "nothing yet" : string.Join(", ", backlinks))}");

var related = engine.Related(top, 3, corpus.IndexDir.Path).Select(h => h.Path).ToList();
Console.WriteLine($"Similar to {top}: {(related.Count == 0 ? "nothing yet" : string.Join(", ", related))}");

return 0;
