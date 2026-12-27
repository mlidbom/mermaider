using AwesomeAssertions;
using Mermaider.Text;

namespace Mermaider.Tests.Text;

public class TextMetricsTests
{
	[Test]
	public void NarrowCharsAreSmallerThanAverage()
	{
		CharWidths.GetCharWidth('i').Should().BeLessThan(1.0);
		CharWidths.GetCharWidth('l').Should().BeLessThan(1.0);
	}

	[Test]
	public void WideCharsAreLargerThanAverage()
	{
		CharWidths.GetCharWidth('W').Should().BeGreaterThan(1.0);
		CharWidths.GetCharWidth('M').Should().BeGreaterThan(1.0);
	}

	[Test]
	public void MeasureTextWidthReturnsPositive()
	{
		var width = TextMetrics.MeasureTextWidth("Hello", 13, 500);
		width.Should().BeGreaterThan(0);
	}

	[Test]
	[Arguments("Hello, World", 12 * 13 * 0.6)]
	[Arguments("日本語", 3 * 13.0)]
	[Arguments("ID日本", (2 * 13 * 0.6) + (2 * 13.0))]
	[Arguments("e\u0301", 13 * 0.6)]
	[Arguments("", 0.0)]
	public void Mono_text_is_estimated_by_columns_with_full_width_characters_as_wide_as_high(string text, double expected) =>
		TextMetrics.EstimateMonoTextWidth(text, 13).Should().Be(expected);

	[Test]
	public void MultilineReturnsCorrectLineCount()
	{
		var metrics = TextMetrics.MeasureMultiline("Hello\nWorld\nFoo".AsSpan(), 13, 500);
		metrics.LineCount.Should().Be(3);
	}

	[Test]
	public void MultilineHeightScalesWithLines()
	{
		var single = TextMetrics.MeasureMultiline("Hello".AsSpan(), 13, 500);
		var triple = TextMetrics.MeasureMultiline("Hello\nWorld\nFoo".AsSpan(), 13, 500);
		triple.Height.Should().BeGreaterThan(single.Height);
	}
}
