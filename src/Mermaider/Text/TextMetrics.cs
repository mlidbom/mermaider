using System.Text.RegularExpressions;
using Mermaider.Models;

namespace Mermaider.Text;

/// <summary>Metrics for a multi-line text block.</summary>
internal readonly record struct MultilineMetrics(double Width, double Height, int LineCount, double LineHeight);

/// <summary>
/// Font-agnostic text width estimation using character-class buckets, unless the caller measures (<see cref="RenderOptions.MeasureText"/>).
/// All measurement operates on <see cref="ReadOnlySpan{T}"/> to avoid allocations.
/// </summary>
internal static partial class TextMetrics
{
	internal const double LineHeightRatio = 1.3;

	private const int TimeoutMs = 2000;

	/// <summary>
	/// <see cref="RenderOptions.MeasureText"/> of the diagram this thread is drawing. A diagram is drawn on one thread from start to end,
	/// so this reaches every measurement without passing it through each layout and renderer.
	/// </summary>
	[ThreadStatic]
	internal static TextMeasurer? Measurer;

	[GeneratedRegex(@"</?(?:b|strong|i|em|u|s|del)\s*>", RegexOptions.IgnoreCase, TimeoutMs)]
	private static partial Regex FormattingTagPattern();

	[GeneratedRegex(@"<(?:b|strong)\s*>", RegexOptions.IgnoreCase, TimeoutMs)]
	private static partial Regex BoldTagPattern();

	internal static double MeasureTextWidth(ReadOnlySpan<char> text, double fontSize, int fontWeight)
	{
		// a word broken between any two chars can end in half a surrogate pair, which text engines may refuse
		if (Measurer is { } measure && !HasLoneSurrogate(text))
		{
			// some callers measure a label with line breaks as if it were one line
			var width = measure(text.Contains('\n') ? text.ToString().Replace('\n', ' ') : text, fontSize, fontWeight);
			if (double.IsFinite(width) && width >= 0)
				return width;
		}

		var baseRatio = fontWeight >= 600 ? 0.60 : fontWeight >= 500 ? 0.57 : 0.54;

		var totalWidth = 0.0;
		foreach (var c in text)
			totalWidth += CharWidths.GetCharWidth(c);

		var minPadding = fontSize * 0.15;
		return (totalWidth * fontSize * baseRatio) + minPadding;
	}

	private static bool HasLoneSurrogate(ReadOnlySpan<char> text)
	{
		for (var i = 0; i < text.Length; i++)
		{
			if (!char.IsSurrogate(text[i]))
				continue;
			if (i + 1 == text.Length || !char.IsSurrogatePair(text[i], text[i + 1]))
				return true;
			i++;
		}

		return false;
	}

	internal static double MeasurePlainWidth(ReadOnlySpan<char> line, double fontSize, int fontWeight)
	{
		if (!line.Contains('<'))
			return MeasureTextWidth(line, fontSize, fontWeight);

		var text = line.ToString();
		// bold parts are drawn wider than the rest of the line; the estimate leaves that out
		if (Measurer is not null && BoldTagPattern().IsMatch(text))
			fontWeight = Math.Max(fontWeight, 700);

		var plain = FormattingTagPattern().Replace(text, "");
		return MeasureTextWidth(plain, fontSize, fontWeight);
	}

	internal static MultilineMetrics MeasureMultiline(ReadOnlySpan<char> text, double fontSize, int fontWeight)
	{
		var lineHeight = fontSize * LineHeightRatio;
		var lineCount = 0;
		var maxWidth = 0.0;

		foreach (var line in text.EnumerateLines())
		{
			lineCount++;
			var w = MeasurePlainWidth(line, fontSize, fontWeight);
			if (w > maxWidth)
				maxWidth = w;
		}

		if (lineCount == 0)
			lineCount = 1;

		return new MultilineMetrics(maxWidth, lineCount * lineHeight, lineCount, lineHeight);
	}

	/// <summary>Monospace fonts lack full-width characters, so another font draws them, at the width they have there: as wide as the text is high.</summary>
	internal static double EstimateMonoTextWidth(ReadOnlySpan<char> text, double fontSize)
	{
		var columns = 0;
		var fullwidth = 0;
		foreach (var c in text)
		{
			if (CharWidths.IsFullwidth(c))
				fullwidth++;
			else if (!CharWidths.IsCombiningMark(c))
				columns++;
		}

		return (columns * fontSize * 0.6) + (fullwidth * fontSize);
	}
}
