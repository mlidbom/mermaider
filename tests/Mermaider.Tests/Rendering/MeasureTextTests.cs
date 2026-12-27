using System.Text;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Mermaider.Models;

namespace Mermaider.Tests.Rendering;

/// <summary><see cref="RenderOptions.MeasureText"/>: the caller measures the text instead of <see cref="Mermaider.Text.TextMetrics"/> estimating it.</summary>
public partial class MeasureTextTests
{
	private const string Label = "a list of its memories";
	private const string Sequence = $"sequenceDiagram\nA->>B: {Label}";

	[GeneratedRegex("<rect x=\"[^\"]*\" y=\"[^\"]*\" width=\"([^\"]*)\" height=\"[^\"]*\" rx=\"10[.0-9]*\"", RegexOptions.None, 2000)]
	private static partial Regex Pill();

	public static IEnumerable<string> Diagrams() =>
		[
			"flowchart TD\nA[Some node<br/>on two lines] -->|a label| B{Another}\nsubgraph S [A group]\nB\nend",
			"stateDiagram-v2\n[*] --> Asleep\nAsleep --> Awake: a message\nnote right of Awake\nA note\nend note",
			"sequenceDiagram\nparticipant A as Some name<br/>on two lines\nA->>B: hello<br/>there\nNote over A,B: a note<br/>on two lines\nalt a case\nB-->>A: bye\nend",
			"classDiagram\nclass A[\"A label\"]\nA --> B : uses\nnote for A \"a note<br/>on two lines\"",
			"erDiagram\nA ||--o{ B : \"has<br/>many\"",
			"pie title Pets\n\"Dogs\" : 3\n\"Cats\" : 2",
			"timeline\ntitle History\n2025 : An event",
			"mindmap\n  root((Root))\n    An idea<br/>on two lines",
			"gantt\ntitle Plan\ndateFormat YYYY-MM-DD\nsection One\nA task :a, 2026-01-01, 3d",
			"journey\ntitle A day\nsection Morning\nGet up: 3: Me",
			"C4Context\nPerson(user, \"A user\", \"Does things\")\nSystem(system, \"A system\")\nRel(user, system, \"Uses\", \"HTTPS\")",
			"requirementDiagram\nrequirement r {\nid: 1\ntext: Some text that is long enough to be wrapped somewhere\n}",
			"kanban\n  todo[To do]\n    a[A task]",
			"architecture-beta\nservice a(server)[A server]",
			"block-beta\na[\"A block\"] --> b[\"Another\"]",
			"treeView-beta\n    \"src\"\n        \"a file\"",
		];

	[Test]
	public void A_label_is_as_wide_as_the_caller_measures() =>
		PillWidth(new RenderOptions { MeasureText = (_, _, _) => 321 }).Should().Be("337", "the text has 8 px on each side");

	[Test]
	public void The_caller_gets_the_text_with_the_size_and_weight_it_is_drawn_in()
	{
		var measured = new List<(string, double, int)>();
		_ = MermaidRenderer.RenderSvg(Sequence, new RenderOptions { MeasureText = Recording(measured) });

		measured.Should().Contain((Label, 12, 500)).And.Contain(("A", 14, 500));
	}

	[Test]
	public void Bold_text_is_measured_bold_and_without_its_markup()
	{
		var measured = new List<(string, double, int)>();
		_ = MermaidRenderer.RenderSvg("sequenceDiagram\nA->>B: a **bold** word", new RenderOptions { MeasureText = Recording(measured) });

		measured.Should().Contain(("a bold word", 12, 700));
	}

	[Test]
	[MethodDataSource(nameof(Diagrams))]
	public void Every_diagram_type_is_measured_by_the_caller_one_line_at_a_time(string source)
	{
		var measured = new List<(string Text, double, int)>();
		var svg = MermaidRenderer.RenderSvg(source, new RenderOptions { MeasureText = Recording(measured, 300) });

		svg.Should().NotBe(MermaidRenderer.RenderSvg(source));
		measured.Should().NotBeEmpty().And.NotContain(m => m.Text.Contains('\n'));
	}

	[Test]
	[MethodDataSource(nameof(Diagrams))]
	public void The_caller_measures_only_on_the_thread_that_draws(string source)
	{
		var threads = new System.Collections.Concurrent.ConcurrentBag<int>();
		_ = MermaidRenderer.RenderSvg(
			source,
			new RenderOptions
			{
				MeasureText = (text, fontSize, _) =>
				{
					threads.Add(Environment.CurrentManagedThreadId);
					return text.Length * fontSize * 0.5;
				},
			}
		);

		threads.Should().NotBeEmpty().And.OnlyContain(thread => thread == Environment.CurrentManagedThreadId);
	}

	[Test]
	[Arguments(double.NaN)]
	[Arguments(double.PositiveInfinity)]
	[Arguments(double.NegativeInfinity)]
	[Arguments(-1)]
	public void The_width_is_estimated_when_the_caller_returns_something_that_is_not_a_width(double result) =>
		MermaidRenderer.RenderSvg(Sequence, new RenderOptions { MeasureText = (_, _, _) => result }).Should().Be(MermaidRenderer.RenderSvg(Sequence));

	[Test]
	public void An_exception_of_the_caller_surfaces_and_the_next_diagram_is_estimated_again()
	{
		var estimated = MermaidRenderer.RenderSvg(Sequence);
		var act =
			() => MermaidRenderer.RenderSvg(Sequence, new RenderOptions { MeasureText = (_, _, _) => throw new InvalidOperationException("no such font") });

		act.Should().Throw<MermaidRenderException>().WithInnerException<InvalidOperationException>();
		MermaidRenderer.RenderSvg(Sequence).Should().Be(estimated);
	}

	[Test]
	public void A_diagram_drawn_while_measuring_does_not_change_how_the_outer_one_is_measured()
	{
		var estimated = MermaidRenderer.RenderSvg(Sequence);
		var expected = MermaidRenderer.RenderSvg(Sequence, new RenderOptions { MeasureText = (_, _, _) => 321 });
		var inner = new List<string>();

		var outer = MermaidRenderer.RenderSvg(
			Sequence,
			new RenderOptions
			{
				MeasureText = (_, _, _) =>
				{
					inner.Add(MermaidRenderer.RenderSvg(Sequence));
					return 321;
				},
			}
		);

		outer.Should().Be(expected);
		inner.Should().NotBeEmpty().And.OnlyContain(svg => svg == estimated);
	}

	[Test]
	public async Task Diagrams_drawn_at_the_same_time_are_each_measured_by_their_own_caller()
	{
		var together = new Barrier(4);
		var drawn = await Task.WhenAll(
			Enumerable.Range(1, 4).Select(
				i => Task.Factory.StartNew(
					() =>
					{
						var first = true;
						return PillWidth(new RenderOptions
						{
							MeasureText = (_, _, _) =>
							{
								// each has begun to measure before any goes on
								if (first)
									_ = together.SignalAndWait(TimeSpan.FromSeconds(10));
								first = false;
								return i * 100;
							},
						});
					},
					TaskCreationOptions.LongRunning
				)
			)
		);

		drawn.Should().Equal("116", "216", "316", "416");
	}

	[Test]
	public async Task RenderSvgAsync_measures_with_the_caller_too()
	{
		var options = new RenderOptions { MeasureText = (_, _, _) => 321 };
		using var stream = new MemoryStream();
		await MermaidRenderer.RenderSvgAsync(Sequence, stream, options);

		Encoding.UTF8.GetString(stream.ToArray()).Should().Be(MermaidRenderer.RenderSvg(Sequence, options));
	}

	[Test]
	[Arguments("C4Context\nPerson(user, \"{0}\")")]
	[Arguments("architecture-beta\nservice a(server)[{0}]")]
	[Arguments("requirementDiagram\nrequirement r {{\nid: 1\ntext: {0}\n}}")]
	public void The_caller_never_gets_half_an_emoji_when_a_long_word_is_broken(string source)
	{
		var word = string.Concat(Enumerable.Repeat("a" + char.ConvertFromUtf32(0x1F600), 40));
		var measured = new List<(string Text, double, int)>();
		_ = MermaidRenderer.RenderSvg(string.Format(null, source, word), new RenderOptions { MeasureText = Recording(measured) });

		// a lone surrogate does not survive the way to UTF-8 and back
		measured.Should().NotBeEmpty().And.OnlyContain(m => Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(m.Text)) == m.Text);
	}

	[Test]
	[Arguments("C4Context\nPerson(user, \"{0}\")")]
	[Arguments("architecture-beta\nservice a(server)[{0}]")]
	public void A_very_long_word_is_broken_without_measuring_all_of_it_again_and_again(string source)
	{
		var characters = 0L;
		_ = MermaidRenderer.RenderSvg(
			string.Format(null, source, new string('a', 4000)),
			new RenderOptions
			{
				MeasureText = (text, fontSize, _) =>
				{
					characters += text.Length;
					return text.Length * fontSize * 0.5;
				},
			}
		);

		characters.Should().BeLessThan(4000 * 100);
	}

	private static TextMeasurer Recording(List<(string, double, int)> measured, double? width = null) =>
		(text, fontSize, fontWeight) =>
		{
			measured.Add((text.ToString(), fontSize, fontWeight));
			return width ?? (text.Length * fontSize * 0.5);
		};

	private static string PillWidth(RenderOptions options) => Pill().Match(MermaidRenderer.RenderSvg(Sequence, options)).Groups[1].Value;
}
