using Atomic.Core.IO;
using Atomic.Core.Links;

namespace Atomic.Core.Tests;

/// <summary>
/// `atomic watch` rewrites graph.json while other processes (the MCP server, `atomic links`)
/// read it. A reader must always see a whole graph, never an empty or half-written file.
/// </summary>
public sealed class LinkGraphStoreConcurrencyTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "atomic-graph-race", Guid.NewGuid().ToString("N"));

    public LinkGraphStoreConcurrencyTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public async Task Load_DuringRepeatedSaves_AlwaysSeesAWholeGraph()
    {
        var store = new LinkGraphStore(new FileSystem());
        var parser = new MarkdownParser();
        // Big enough that a non-atomic write is visibly in progress for a while.
        var graph = LinkGraphBuilder.Build(Enumerable.Range(0, 300).Select(i =>
            new AtomicDocument($"note-{i}.md", new AtomicDocumentContent($"# Note {i}\n\n[[note-{(i + 1) % 300}]]", parser))));
        store.Save(graph, _dir);

        using var stop = new CancellationTokenSource();
        var writer = Task.Run(() =>
        {
            for (var i = 0; i < 200 && !stop.IsCancellationRequested; i++)
                store.Save(graph, _dir);
        });

        var loads = 0;
        while (!writer.IsCompleted)
        {
            var loaded = store.Load(_dir);
            Assert.NotNull(loaded);
            Assert.Equal(300, loaded.Notes.Count);
            loads++;
        }

        await writer;
        Assert.True(loads > 0);
        // No temporary files are left behind.
        Assert.Equal([Constants.GraphFileName], Directory.GetFiles(_dir).Select(Path.GetFileName));
    }
}
