# Atomic

**Turn a folder of plain Markdown into a deterministic knowledge graph and local MCP server for AI agents.**

No vector database. No cloud sync. No proprietary lock-in.

[atomic.wiki](https://atomic.wiki) · [Quickstart](#getting-started) · [MCP & Claude Code](#using-atomic-with-claude-code) · [CLI Reference](#commands)

---

## Why Atomic?

Most AI knowledge tools chop your notes into arbitrary chunks, stuff them into a vector database, and rely on probabilistic guessing to retrieve context.

**Atomic treats your Markdown files as structured infrastructure.** You write plain `.md` files with standard `[[wiki-links]]` in any editor. Atomic builds a deterministic, link-aware search index and exposes it to **Claude Code, Cursor, and your terminal** via a fast, read-only MCP server.

- **Built for AI Agents:** Connect `atomic mcp` to Claude Code or Cursor so your agent can traverse links, check backlinks, and read exact context—without hallucinating over noisy vector chunks.
- **Deterministic & Explainable:** Keyword matching (with stemming and typo tolerance) combined with link-authority ranking (`score = text × (1 + 0.3 × ln(1 + backlinks))`). The same query always produces the same result.
- **Files Over Databases:** Your Markdown files are the single source of truth. Everything in `.atomic/` except your settings is derived and can be deleted and rebuilt from scratch at any time.
- **Zero Network Calls:** Runs 100% locally. Atomic calls no external APIs, uses no embeddings, and never sends your notes off your machine.
- **Instant Static Wiki:** Compile your graph into clean, browsable HTML pages straight from disk (`atomic site --open`) with broken-link and orphan detection.

## What Atomic Is Not

Atomic is **not**:

- A replacement for your text editor (keep using VS Code, Neovim, or Obsidian)
- A cloud note-taking app or collaborative SaaS
- A probabilistic RAG / vector-embedding pipeline

If you want a heavy Electron app with themes and community plugins, Obsidian already does that well. **Atomic is for developers who want a fast, deterministic context engine that outlives any app.**

## Basic Workflow

1. **Write** plain Markdown notes in your favorite editor using `[[wiki-links]]`
2. **Index** the folder locally with `atomic index` (or `atomic watch`)
3. **Query** from your terminal (`atomic search`) or let your AI agent traverse the graph via `atomic mcp`

---

## Getting Started

> ⚠️ Atomic is under active development.

Atomic is a single `atomic` command. These installs need nothing else on your machine, not even .NET.

**macOS and Linux:**

```bash
curl -fsSL https://atomic.wiki/install.sh | sh
```

This installs to `~/.local/bin`; set `ATOMIC_INSTALL_DIR` to use another folder. If `atomic` isn't found afterwards, add that folder to your `PATH`. The script tells you how.

**Windows** (PowerShell):

```powershell
irm https://atomic.wiki/install.ps1 | iex
```

This installs to `%LOCALAPPDATA%\Programs\atomic` and adds it to your `PATH`.

Both scripts download the latest release and verify its checksum. Run them again to upgrade.

**Homebrew** (coming soon):

```bash
brew install swilleylabs/tap/atomic
```

**Direct download:** get the archive for your platform from [GitHub Releases](https://github.com/swilleylabs/atomic-wiki/releases/latest) and put `atomic` somewhere on your `PATH`. `checksums.txt` lists the SHA-256 of each one. The binaries aren't notarized by Apple, so if you download with a browser on macOS, run `xattr -d com.apple.quarantine atomic` once before using it.

| Platform | Archive |
|---|---|
| macOS, Apple silicon | `atomic-osx-arm64.tar.gz` |
| macOS, Intel | `atomic-osx-x64.tar.gz` |
| Linux, x64 | `atomic-linux-x64.tar.gz` |
| Linux, ARM64 | `atomic-linux-arm64.tar.gz` |
| Windows, x64 | `atomic-win-x64.zip` |

The Linux binaries need glibc, so they don't run on Alpine.

Check it worked:

```bash
atomic --version
```

### Installing with .NET

If you have the [.NET 10 SDK](https://dotnet.microsoft.com/download), you can install Atomic as a [.NET tool](https://learn.microsoft.com/dotnet/core/tools/global-tools) instead.

**From NuGet**, once a release has been published there:

```bash
dotnet tool install --global SwilleyLabs.Atomic
```

Upgrade with `dotnet tool update --global SwilleyLabs.Atomic` and remove with `dotnet tool uninstall --global SwilleyLabs.Atomic`.

**From source:**

```bash
git clone https://github.com/swilleylabs/atomic-wiki.git
cd atomic-wiki
scripts/install.sh
```

On Windows, run `pwsh scripts/install.ps1`. Run the script again to upgrade.

If `atomic` isn't found, add `~/.dotnet/tools` to your `PATH`. If it says *You must install .NET to run this application* and you installed .NET with Homebrew, add `export DOTNET_ROOT="$(brew --prefix dotnet)/libexec"` to your shell profile. `scripts/install.sh` checks both and tells you what to add.

### Example

```bash
cd ~/knowledge
atomic init

atomic new "Event Sourcing"
atomic new "Use Event Hub"

atomic index

atomic search "event sourcing"
atomic open 1

atomic backlinks event-sourcing
atomic related event-sourcing
```

`atomic init` sets up the current folder. `atomic help` lists every command. `atomic open` opens a result in the editor named by `default_editor` in `.atomic/config.toml` (`code` by default).

---

## Commands

| Command | What it does |
|---|---|
| `atomic init` | Make the current folder a corpus (creates `.atomic/`) |
| `atomic new ["Title"]` | Create a note in the current folder, named after its title, and add it to search. Links and backlinks update on the next `atomic index` |
| `atomic index [--force]` | Index new and changed notes, remove deleted ones, and rebuild the link graph. `--force` rebuilds everything |
| `atomic search "query" [--explain]` | Top 5 matches. `--explain` shows how each score was calculated |
| `atomic open <n>` | Open result `n` from the last list in your editor |
| `atomic links <note \| n>` | A note's outgoing links, with broken and ambiguous ones flagged |
| `atomic backlinks <note \| n>` | Notes that link to a note |
| `atomic related <note \| n>` | Notes whose wording is most similar to a note |
| `atomic watch [--site] [--limit <n>]` | Keep the index and link graph up to date as notes change. `--site` also rebuilds the `atomic site` pages. Never modifies notes |
| `atomic doctor` | Check for problems (stale index, broken or ambiguous links, untitled notes, editor setup) and say how to fix each. Exits 1 if it finds any |
| `atomic stats` | Overview: notes, words, tags, links, orphans, most-linked notes, and index status |
| `atomic site [--open]` | Render your notes as web pages in `.atomic/site/` to browse. `--open` opens them in your browser |
| `atomic mcp [--root <folder>]` | Run the read-only MCP server over stdio |

`<note>` can be a path, filename, title, or alias, matched the same way as `[[links]]`. A number picks from the last list printed by `search`, `links`, `backlinks`, or `related`, so `atomic open <n>` works after any of them.

---

## Notes and Links

A note is any `.md` file under the corpus folder, except in `.atomic/` and `.git/`. Its title is its first `# Heading`.

### Front matter

The first time `atomic index` sees a note without front matter, it adds some:

```yaml
---
permanentId: 9da88e3e-b056-4061-a2cf-bf77976b92be
type: default
tags: []
pinned: false
createdAt: 2026-11-25T15:36:14-06:00
extra: {}
---
```

Apart from creating notes with `atomic new`, this is the only time Atomic writes to your notes. `atomic watch` never does this, so it can't change a file while you're editing it; it indexes the note as it is, and the next `atomic index` adds the front matter. You can also add:

* `tags: [architecture, Event Sourcing]` to make notes findable by tag
* `aliases: [ES]` to give a note other names that links and commands can use

### Links

Atomic supports wiki-style links:

```md
See [[event-sourcing]] for background.
Related: [[orleans-streams#ordering]]
Short label: [[event-sourcing|ES]]
```

Links inside code blocks and inline code are ignored.

Links are resolved deterministically. The first rule with a match wins:

1. Stable note ID (`permanentId`)
2. Alias
3. Path (`[[work/index]]`) or filename (`[[event-sourcing]]` matches `Event Sourcing.md`)
4. Title

Names match loosely: case, spaces, dashes, and underscores don't matter. If more than one note matches under the winning rule, the link is **ambiguous**: Atomic lists every candidate and never picks one for you. If nothing matches, the link is **broken**. `atomic index` reports both.

The link graph is rebuilt from every note on each `atomic index`, so adding a note can fix a broken link in a note that didn't change.

---

## Search and Ranking

Search is keyword-based and runs entirely on your machine:

* **Word forms:** `events` finds notes that say `event`, and `replaying` finds `replay`. Notes with your exact words still rank higher.
* **Titles, headings, and tags count extra.** Section headings (`##` and below) and tags are searchable on their own.
* **Typos:** when nothing matches, Atomic shows close spellings instead (`orleens` finds Orleans) and says so.
* **Query syntax:** quoted phrases, `AND` / `OR`, and field prefixes `Title:`, `Headings:`, `Tags:`, and `Body:` (capitalized, e.g. `Title:orleans`).

Results are ranked by:

* **Text relevance**
* **Link authority:** notes that many other notes link to rank a little higher among similar matches

```
score = text score × (1 + 0.3 × ln(1 + backlinks))
```

Backlinks count distinct linking notes and only reorder notes that already match, so a strong text match still wins. To see how each score was calculated, add `--explain`:

```bash
atomic search "projections" --explain
# [1] Read Models  (0.14 · 5 backlinks)
#     text 0.09 × links 1.54 (5 backlinks) = 0.14
```

`atomic related <note>` finds notes that share a note's distinctive words, whether or not they link to it.

The goal is simple:

> *Find the note you meant.*

---

## Browsing Your Notes

`atomic site` turns your notes into a set of web pages for reading in a browser:

```bash
atomic site --open
```

* **A page per note**, with `[[links]]` that work (including `[[note#heading]]`), plus the notes that link to it, related notes, and its tags
* **An index page** with every note by folder, your tags, the most-linked notes, and what changed recently
* **Tag pages** and a **health page** listing broken and ambiguous links, untitled notes, and orphans

Broken and ambiguous links are marked in red; hover one to see why. Images and other files your notes link to load from where they are.

The pages are plain HTML files in `.atomic/site/`, opened straight from disk with no server, in light or dark mode to match your system. They're for your own reading, so notes render as written, raw HTML included. `atomic site` only reads your notes and the index; run it again after `atomic index` to refresh the pages. Or run `atomic watch --site`, which rebuilds them each time you save a note, so refreshing the browser shows your latest edits.

---

## Using Atomic with Claude Code

`atomic mcp` runs a local, read-only MCP server, so Claude Code and Claude Desktop can search and read your notes:

```bash
claude mcp add --scope user atomic -- atomic mcp --root ~/knowledge
```

MCP clients don't always load your shell profile. If the server doesn't start, use the full path to the command:

```bash
claude mcp add --scope user atomic -- ~/.local/bin/atomic mcp --root ~/knowledge
```

If you installed Atomic as a .NET tool and .NET with Homebrew, pass `DOTNET_ROOT` too:

```bash
claude mcp add --scope user --env DOTNET_ROOT="$(brew --prefix dotnet)/libexec" atomic -- ~/.dotnet/tools/atomic mcp --root ~/knowledge
```

Its tools never write anything: `search`, `read_note`, `links`, `backlinks`, `related_notes`, `list_notes`, and `atomic_info` (link health and whether the index is out of date). They read the existing index, so keep it current: run `atomic watch` alongside the server, or `atomic index` after editing.

Atomic itself makes no network calls, but the AI client you connect reads the notes it asks for and may send their text to its model provider.

The [Atomic plugin for Claude Code](plugins/atomic/README.md) adds skills on top of it:

* `/atomic:ask` answers questions from your notes, citing them
* `/atomic:suggest-links` finds `[[links]]` a note is missing
* `/atomic:capture` saves part of a conversation as a new, linked note
* `/atomic:health` reports broken links, orphan notes, and a stale index

---

## What Atomic Stores

Everything Atomic derives lives in `.atomic/` and can be deleted and rebuilt with `atomic index --force`:

| Path | Contents |
|---|---|
| `.atomic/config.toml` | Settings (`default_editor`). Safe to edit |
| `.atomic/index/` | The search index, `graph.json` (the link graph), and `format.txt` (index version) |
| `.atomic/cache/` | The last result list, for `atomic open <n>` |

When a new version of Atomic changes the index format, `atomic index` rebuilds it automatically.

---

## Why Atomic Exists

Most note tools optimize for **writing**.

Atomic optimizes for:

* Recall after weeks or months
* Re-entering a problem you already solved
* Understanding what’s central vs peripheral
* Reducing knowledge loss over time

It treats personal knowledge as **infrastructure**, not content.

---

## Roadmap (High-Level)

Done:

* Core CLI (`init`, `new`, `index`, `search`, `open`)
* Fast incremental indexing
* Deleted and renamed notes drop out of search on the next index
* `atomic watch` re-indexes as you edit
* Health checks and an overview in the CLI (`doctor`, `stats`)
* Standalone binaries for macOS, Linux, and Windows, also installable as a .NET tool
* Browse your notes as web pages (`atomic site`), kept current by `atomic watch --site`
* Link graph with backlinks, broken and ambiguous link reporting
* Search that handles word forms and typos
* Deterministic ranking with explainability
* Related notes
* Read-only MCP server and Claude Code plugin

Next:

* Note type and recency in ranking

---

## Development

```bash
dotnet build
dotnet test
```

From the repository root, these build the whole solution and run every test project. All you need is the .NET 10 SDK.

To use the Atomic libraries from your own code, see [`examples/FileBasedApp`](examples/FileBasedApp/README.md): a single C# file that searches a corpus and follows its links.

**Releasing:** push a tag like `v1.1.0`. That runs the tests, builds the standalone binaries, creates the GitHub release with them attached, and publishes the libraries and the `atomic` tool to NuGet at the tag's version. Then update the Homebrew tap from [`packaging/homebrew/atomic.rb`](packaging/homebrew/atomic.rb).

---

## Philosophy

Atomic is built on a simple idea:

> **Notes are inert.
> Knowledge emerges only when indexed, linked, and queried.**

---

## License

Atomic is released under the [MIT License](LICENSE).

---

### Final note (important)

Atomic is intentionally opinionated.

If you want infinite customization, this may frustrate you.
If you want something that still works years later, it may not.

That tradeoff is deliberate.
