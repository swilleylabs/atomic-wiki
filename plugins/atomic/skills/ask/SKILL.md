---
name: ask
description: Answers questions from the user's own notes in their Atomic knowledge base, citing the notes it used. Use when the user asks what their notes say, what they know or decided about a topic, where they wrote something down, or to recall past work, e.g. "what do my notes say about event sourcing", "did I write anything about Orleans streams", "what did we decide about retries".
argument-hint: "[question]"
allowed-tools: mcp__atomic__search mcp__atomic__read_note mcp__atomic__links mcp__atomic__backlinks mcp__atomic__related_notes mcp__atomic__list_notes mcp__atomic__atomic_info
---

# Answer from the user's notes

Answer the question using the user's Atomic notes, read through the `atomic` MCP server's tools. The user's question: $ARGUMENTS

If the atomic tools aren't available, say so and point the user to `atomic mcp` setup in the plugin README. Don't answer from general knowledge as if it came from their notes.

## Find the notes

Search is keyword-based: it matches word forms (events, event) and close spellings, but not meaning. One search is rarely enough.

1. Run `search` with the user's own words, then 2-4 more searches with synonyms, narrower terms, and related terms the notes might use instead. For "how do we handle retries", also try "backoff", "idempotency", "transient failures".
2. Open the most promising matches with `read_note`. Judge relevance from the note itself, not the snippet alone.
3. Follow the trail from notes that matter: `backlinks` shows notes that build on this one, `links` shows what it depends on, and `related_notes` finds notes with similar wording that aren't linked. Notes with many backlinks tend to be central.
4. Stop when new searches keep returning notes you've already read, or after about 10 notes. Prefer depth on the few notes that matter over skimming many.

## Answer

- Lead with the answer, then the supporting detail.
- Cite every claim that comes from a note with its path, e.g. (notes/event-sourcing.md). Quote briefly when the exact wording matters, such as a decision or a number.
- Keep what the notes say separate from your own knowledge. If you add context the notes don't contain, label it as yours.
- If notes disagree, show both and their paths; a newer note or a decision record may supersede an older one, so say which looks current and why.
- If the notes don't cover the question, say so plainly and list what you searched for, so the user knows the gap is real. Offer to save the answer as a new note with the `capture` skill if it came from elsewhere in the conversation.

If `atomic_info` shows notes changed since the last index, or results look stale, mention that running `atomic index` may surface more.
