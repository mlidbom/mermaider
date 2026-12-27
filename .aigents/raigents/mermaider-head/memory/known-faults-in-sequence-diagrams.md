---
name: known-faults-in-sequence-diagrams
description: "Faults of upstream's in how sequence diagrams are drawn, that we know of and left alone because none of our own diagrams ran into them"
metadata:
  node_type: memory
  type: project
  originSessionId: 8420ee9f-d95a-433b-8c08-5fd65865f4f2
  modified: 2026-12-27T17:12:44.119Z
---

Known faults in how Mermaider draws sequence diagrams, in `Layout.SequenceLayout`, found on 2026-12-27, mostly by the haigent notes-hide-messages, and not fixed:

- Of two frames that start at the same message (`loop` directly inside `loop`), the inner one covers the outer one's header.
- A message to oneself that is last in a frame touches the frame's bottom edge, and its label crosses the right border.
- A note directly after a message that creates a participant is partly covered by that participant's box.
- A frame with nothing in it is drawn around the message that follows it.
- There is an empty space of about 95 px between the last message and the lower row of participants: `MessageRowHeight` and `HeaderGap` added together. It hides nothing, and removing it would change every snapshot of a sequence diagram.
- A note's height is always that of one line. Two lines just fit. Three probably don't, which nobody has drawn.

**Why:** the fork deals only with what affects our own use of Mermaider. On 2026-12-27, none of the 5 different sequence diagrams in Cloyt's data folder ran into any of these, except for the empty space, which all of them have.

**How to apply:** when someone reports a sequence diagram that looks wrong, check this list first. Once one of our own diagrams runs into a fault here, it's ours to fix. Check that it still exists, as upstream may have fixed it.
