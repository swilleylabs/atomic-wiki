using Atomic.Cli;
using Atomic.Cli.Commands;
using Atomic.Core;
using Atomic.Core.IO;
using Atomic.Engine.Lucene;
using Console = Atomic.Core.IO.Console;

var console = new Console();
var fileSystem = new FileSystem();
var engine = new LuceneEngine(fileSystem);
var markdownParser = new MarkdownParser();

var commands = new List<ICommand>
{
    new InitCommand(console, fileSystem, new AtomicInitializer()),
    new IndexCommand(console, fileSystem, engine, markdownParser),
    new SearchCommand(console, fileSystem, engine),
    new OpenCommand(console, fileSystem),
    new NewCommand(console, fileSystem, engine, markdownParser),
    new WatchCommand(console, fileSystem, engine, markdownParser),
    new LinksCommand(console, fileSystem),
    new BacklinksCommand(console, fileSystem),
    new RelatedCommand(console, fileSystem, engine),
    new DoctorCommand(console, fileSystem, engine, markdownParser),
    new StatsCommand(console, fileSystem, engine, markdownParser),
    new SiteCommand(console, fileSystem, engine, markdownParser),
    new McpCommand(fileSystem)
};

var commandParser = new CommandParser(commands, console);
return commandParser.Parse(args);
