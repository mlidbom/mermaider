---
name: known-faults-with-long-text
description: Faults of upstream's with bold text that wraps and with long rows of emoji, that we know of and left alone
metadata:
  type: project
---

Known faults in how Mermaider draws text, found by the haigent measure-text on 2026-12-27 and not fixed:

- When bold text in a flowchart's box wraps, only its first line is bold.
- When a long word is broken in the middle of an emoji, the whole diagram comes out empty. Seen in C4 and requirement diagrams, with 99 emoji in a row.

**Why:** the fork deals only with what affects our own use of Mermaider, and nobody has run into these in our own diagrams.

**How to apply:** as for [[known-faults-in-sequence-diagrams]]. The first could well turn up, as aigents may write bold text in flowcharts. Then it's ours to fix.
