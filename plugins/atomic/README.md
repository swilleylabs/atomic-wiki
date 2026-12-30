# Atomic plugin for Claude Code

Skills that let Claude Code work with your Atomic notes through the read-only `atomic mcp` server.

| Skill | Use it to | Changes files? |
|---|---|---|
| `/atomic:ask` | Answer "what do my notes say about X", citing note paths | No |
| `/atomic:suggest-links` | Find `[[links]]` a note is missing | Only the links you approve, in that one note |
| `/atomic:capture` | Save something from the conversation as a new, linked note | One new note, after you confirm |
| `/atomic:health` | Report broken and ambiguous links, orphan notes, and a stale index | No |

You don't have to type the slash commands: Claude picks a skill when your request matches it, e.g. "what did I write about retries?" uses `ask`.

Atomic calls no model and makes no network calls. The only place your note text goes is the Claude client that reads it through the MCP server.

## Setup

### 1. Install Atomic and index your notes

Install the `atomic` command as described in the [main README](../../README.md#getting-started). Then, in your notes folder:

```bash
atomic init
```

```bash
atomic index
```

Run `index` again whenever notes change, or leave `atomic watch` running in your notes folder to keep the index current as you edit. The skills tell you when the index looks out of date.

### 2. Register the MCP server as `atomic`

The skills expect the server to be named `atomic`, so their tools are `mcp__atomic__search` and so on.

```bash
claude mcp add --scope user atomic -- atomic mcp --root ~/knowledge
```

Check it with `claude mcp list`. If the server doesn't start, see the MCP notes in the [main README](../../README.md#using-atomic-with-claude-code). If you use a different name, the skills still work, but Claude Code will ask permission for each tool call instead of using the skills' pre-approved read-only tools.

### 3. Install the plugin

In Claude Code:

```
/plugin marketplace add swilleylabs/atomic-wiki
```

```
/plugin install atomic@atomic
```

**If plugin marketplaces aren't allowed in your environment,** copy the skills in as personal skills instead. They work the same, without the `atomic:` prefix (`/ask`, `/capture`, ...):

```bash
cp -R plugins/atomic/skills/* ~/.claude/skills/
```

Check with your Claude Code admin that local MCP servers are allowed before relying on this at work.

## What the skills are allowed to do

- `ask`, `suggest-links`, and `health` pre-approve only the atomic MCP tools, which are all read-only.
- `suggest-links` proposes links and edits the one note only after you pick which to add.
- `capture` shows you the new note and its path before writing, and never changes existing notes.
- Nothing runs `atomic index` for you, because indexing adds front matter to notes. The skills tell you when to run it.
