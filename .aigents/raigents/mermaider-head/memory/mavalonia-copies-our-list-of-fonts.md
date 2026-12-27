---
name: mavalonia-copies-our-list-of-fonts
description: Mavalonia has a copy of RenderConstants.SansStack, so tell mavalonia-head whenever that list changes, also through an upstream release
metadata:
  type: project
---

Mavalonia's `Diagrams.SvgTextMeasurer`, which it passes as `RenderOptions.MeasureText`, contains a copy of the list of fonts in Mermaider's `RenderConstants.SansStack`.

**Why:** when Svg.Skia doesn't find the font that a diagram asks for, it draws with the next one of that list. The function must measure with the same font, or text doesn't fit its label.

**How to apply:** before publishing a version, and above all when taking in an upstream release, check whether `RenderConstants.SansStack` has changed. If it has, say so to mavalonia-head along with the version.
