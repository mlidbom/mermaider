using AwesomeAssertions;
using Mermaider.Layout;
using Mermaider.Models;
using Mermaider.Parsing;
using Mermaider.Rendering;
using Mermaider.Text;

namespace Mermaider.Tests.Rendering;

public class SequenceRendererTests
{
	private const string SimpleSequence =
		"""
		sequenceDiagram
		participant A as Alice
		participant B as Bob
		A->>B: Hello Bob
		B-->>A: Hi Alice
		""";

	[Test]
	public void Renders_valid_svg()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		svg.Should().StartWith("<svg");
		svg.Should().EndWith("</svg>");
	}

	[Test]
	public void Contains_actor_boxes()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		svg.Should().Contain("class=\"actor\"");
		svg.Should().Contain("data-id=\"A\"");
		svg.Should().Contain("data-id=\"B\"");
	}

	[Test]
	public void Contains_lifelines()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		svg.Should().Contain("class=\"lifeline\"");
	}

	[Test]
	public void Contains_messages()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		svg.Should().Contain("class=\"message\"");
		svg.Should().Contain("data-from=\"A\"");
		svg.Should().Contain("data-to=\"B\"");
	}

	[Test]
	public void Contains_arrow_markers()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		// messages use the shared markers: filled for sync, open for async replies
		svg.Should().MatchRegex("id=\"m[0-9a-f]{8}-mk-arrow\"");
		MermaidRenderer.RenderSvg("sequenceDiagram\nA->B: open").Should().MatchRegex("id=\"m[0-9a-f]{8}-mk-open\"");
	}

	[Test]
	public void Renders_with_activation()
	{
		var svg = MermaidRenderer.RenderSvg("""
			sequenceDiagram
			A->>+B: Request
			B-->>-A: Response
			""");

		svg.Should().Contain("class=\"activation\"");
	}

	[Test]
	public void Renders_with_loop_block()
	{
		var svg = MermaidRenderer.RenderSvg(
			"""
			sequenceDiagram
			loop Every minute
			A->>B: Ping
			end
			"""
		);

		svg.Should().Contain("class=\"block\"");
		svg.Should().Contain("data-type=\"loop\"");
	}

	[Test]
	public void Renders_with_note()
	{
		var svg = MermaidRenderer.RenderSvg(
			"""
			sequenceDiagram
			participant A
			participant B
			A->>B: Hello
			Note right of B: Important
			"""
		);

		svg.Should().Contain("class=\"note\"");
		svg.Should().Contain("data-position=\"right\"");
	}

	[Test]
	public void Note_after_self_message_sits_below_the_loop_and_its_label()
	{
		var diagram = Mermaider
			.Parsing
			.SequenceParser
			.Parse(["sequenceDiagram", "A->>J: hi", "J->>J: Fight against hypochondria", "Note right of J: Rational thoughts", "J-->>A: Great",]);

		var positioned = Mermaider.Layout.SequenceLayout.Layout(diagram);

		var self = positioned.Messages[1];
		var next = positioned.Messages[2];
		var note = positioned.Notes.Should().ContainSingle().Subject;
		self.IsSelf.Should().BeTrue();
		// the loop drops 20px and its label pill is centred on the loop, so its bottom edge is past the loop
		note.Y.Should().BeGreaterThanOrEqualTo(self.Y + 30, "the note must clear the self-message loop and its label");
		(note.Y + note.Height).Should().BeLessThan(next.Y, "the note stays above the next message");
	}

	[Test]
	public void Renders_alt_block_with_dividers()
	{
		var svg = MermaidRenderer.RenderSvg(
			"""
			sequenceDiagram
			alt Valid
			A->>B: OK
			else Invalid
			A->>B: Error
			end
			"""
		);

		svg.Should().Contain("data-type=\"alt\"");
		svg.Should().Contain($"stroke-dasharray=\"{Mermaider.Rendering.DesignSystem.DashArray}\"", "else separators use the dashed edge language");
		svg.Should().Contain(">Invalid</text>", "the separator carries its condition as a subsection header");
		svg.Should().NotContain("[Invalid]", "conditions are shown without brackets");
	}

	[Test]
	public void Renders_actor_stick_figure()
	{
		var svg = MermaidRenderer.RenderSvg(
			"""
			sequenceDiagram
			actor U as User
			participant S as Server
			U->>S: Request
			"""
		);

		svg.Should().Contain("data-type=\"actor\"");
		svg.Should().Contain("data-type=\"participant\"");
	}

	[Test]
	public void Renders_self_message_loop()
	{
		var svg = MermaidRenderer.RenderSvg("""
			sequenceDiagram
			A->>A: Self call
			""");

		svg.Should().Contain("data-self=\"true\"");
		svg.Should().Contain("<polyline");
	}

	[Test]
	public void Contains_style_block()
	{
		var svg = MermaidRenderer.RenderSvg(SimpleSequence);

		svg.Should().Contain("<style>");
		svg.Should().Contain("--_text:");
		svg.Should().Contain("--_line:");
	}

	[Test]
	public void Renders_lost_messages_with_a_cross()
	{
		var svg = MermaidRenderer.RenderSvg("""
			sequenceDiagram
			A--xB: async lost
			A-xB: sync lost
			""");

		svg.Should().Contain("data-arrow-head=\"cross\"");
		svg.Should().NotContain("data-arrow-head=\"filled\"");
		svg.Should().NotContain("marker-end=");
		svg.Should().MatchRegex("data-label=\"async lost\"[^\\n]*\\n[^\\n]*<line[^>]*/>\\n\\s*<path d=\"M[^\"]* M[^\"]*\"");
	}

	private const string LongLabel = "At the start: its rules, a list of its skills, a list of its memories";

	[Test]
	[Arguments("A->>B: " + LongLabel, "a message to the next participant")]
	[Arguments("B-->>A: " + LongLabel, "a message to the previous participant")]
	[Arguments("A->>C: " + LongLabel + ", and then " + LongLabel, "a message past a participant")]
	[Arguments("autonumber\nA->>B: " + LongLabel, "a numbered message")]
	[Arguments("A->>B: short\ncreate participant D\nC->>D: " + LongLabel, "a message that creates a participant and ends at its box")]
	public void Long_messages_fit_between_their_participants(string messages, string what)
	{
		var positioned = Layout("participant A\nparticipant B\nparticipant C\n" + messages);

		var message = positioned.Messages[^1];
		LabelWidth(message).Should().BeLessThan(Math.Abs(message.X2 - message.X1), $"{what} is not cut off or drawn over a lifeline");
	}

	[Test]
	public void Only_the_participants_of_a_long_message_move_apart()
	{
		var withShort = Layout("A->>B: Hi\nB->>C: Hi");
		var withLong = Layout("A->>B: Hi\nB->>C: " + LongLabel);

		Distance(withLong, 0, 1).Should().Be(Distance(withShort, 0, 1));
		Distance(withLong, 1, 2).Should().BeGreaterThan(Distance(withShort, 1, 2));
	}

	[Test]
	public void Short_messages_leave_the_participants_where_they_are() => Distance(Layout("A->>B: Hello Bob"), 0, 1).Should().Be(140);

	[Test]
	[Arguments("Note over A,B: n\nA->>B: m", "a note before the first message")]
	[Arguments("Note over A,B: n\nNote over A,B: n\nA->>B: m\nNote over A,B: n\nNote right of B: n\nNote left of A: n\nA->>B: m", "notes in a row")]
	[Arguments("A->>A: m\nNote over A: n\nNote right of A: n\nA->>B: m", "notes after a message to oneself")]
	[Arguments("loop L\nNote over A,B: n\nA->>B: m\nNote over A,B: n\nend\nNote over A,B: n\nA->>B: m", "notes first, last and after a frame")]
	[Arguments("A->>B: m\nNote over A,B: n\nloop L\nNote over A,B: n\nA->>B: m\nend", "notes on both sides of the start of a frame")]
	[Arguments("loop L\nA->>B: m\nend\nNote over A,B: n\nA->>B: m", "a note after a frame that ends with a message")]
	[Arguments("loop L\nA->>B: m\nB->>B: m\nend\nNote over A,B: n\nA->>B: m", "a note after a frame that ends with a message to oneself")]
	[Arguments("alt L\nA->>B: m\nNote over A,B: n\nelse L\nNote over A,B: n\nA->>B: m\nelse\nNote over A,B: n\nend\nA->>B: m", "notes at the edges of sections")]
	[Arguments("A->>B: m\nopt L\nNote over A,B: n\nend\nA->>B: m\nopt L\nNote over B: n\nend", "frames with only a note")]
	[Arguments("loop L\nNote over A,B: n\nalt L\nNote over A,B: n\nA->>B: m\nNote over A,B: n\nend\nNote over A,B: n\nend\nNote over A,B: n", "notes in nested frames")]
	public void Notes_cover_no_message_frame_edge_or_other_note(string body, string what)
	{
		var positioned = Layout("participant A\nparticipant B\n" + body);

		var bands = positioned.Notes.Select(n => (Top: n.Y, Bottom: n.Y + n.Height)).ToList();
		// a message has its label pill above its line, and one to oneself has its loop below it
		bands.AddRange(positioned.Messages.Select(m => m.IsSelf ? (m.Y, m.Y + 20) : (m.Y - 24, m.Y)));
		foreach (var block in positioned.Blocks)
		{
			bands.Add((block.Y, block.Y + DesignSystem.FrameTabHeight));
			bands.AddRange(block.Dividers.Select(d => (d.Y, d.Y + (d.Label.Length > 0 ? DesignSystem.FrameTabHeight : 0))));
			bands.Add((block.Y + block.Height, block.Y + block.Height));
		}

		var sorted = bands.OrderBy(b => b.Top).ThenBy(b => b.Bottom).ToList();
		for (var i = 1; i < sorted.Count; i++)
			sorted[i].Top.Should().BeGreaterThanOrEqualTo(sorted[i - 1].Bottom, $"nothing overlaps with {what}");
	}

	[Test]
	public void Notes_are_inside_the_frame_they_are_written_in()
	{
		var positioned = Layout(
			"""
			participant A
			participant B
			A->>B: Before
			Note over A,B: out
			loop Every minute
			Note over A,B: in
			A->>B: Ping
			Note over A,B: in
			end
			Note over A,B: out
			opt Only a note
			Note over A,B: in
			end
			Note over A,B: out
			"""
		);

		foreach (var note in positioned.Notes)
		{
			var isInside = positioned.Blocks.Any(b => note.Y > b.Y && note.Y + note.Height < b.Y + b.Height);
			isInside.Should().Be(note.Text == "in");
		}
	}

	[Test]
	[Arguments("Note over B: A note that is wider than its participant\nA->>B: m", "a wide note")]
	[Arguments("A->>B: m\nNote over B: A note that is wider than its participant\nA->>B: m", "a wide note between messages")]
	[Arguments("A->>B: m\nNote right of B: n", "a note to the right of the last participant")]
	[Arguments("Note left of A: n\nA->>B: m", "a note to the left of the first participant")]
	[Arguments("Note over B: n", "a note alone in the frame")]
	public void Frames_go_around_their_notes(string body, string what)
	{
		var positioned = Layout("participant A\nparticipant B\nloop Outer\nA->>B: m\nloop L\n" + body + "\nend\nend");

		var note = positioned.Notes.Should().ContainSingle().Subject;
		foreach (var block in positioned.Blocks)
		{
			block.X.Should().BeLessThan(note.X, $"the frame goes around {what}");
			(block.X + block.Width).Should().BeGreaterThan(note.X + note.Width, $"the frame goes around {what}");
		}
	}

	[Test]
	public void A_frame_with_only_a_note_leaves_the_next_message_outside()
	{
		var positioned = Layout("A->>B: Before\nopt Only a note\nNote over A,B: n\nend\nA->>B: After");

		var block = positioned.Blocks.Should().ContainSingle().Subject;
		block.Y.Should().BeGreaterThan(positioned.Messages[0].Y);
		(block.Y + block.Height).Should().BeLessThan(positioned.Messages[1].Y - 24, "the frame ends above the label pill of the next message");
	}

	private static PositionedSequenceDiagram Layout(string body) => SequenceLayout.Layout(SequenceParser.Parse(("sequenceDiagram\n" + body).Split('\n')));

	private static double Distance(PositionedSequenceDiagram diagram, int first, int second) => diagram.Actors[second].X - diagram.Actors[first].X;

	private static double LabelWidth(PositionedSequenceMessage message) =>
		DesignSystem.LabelBoxWidth(TextMetrics.MeasureMultiline(message.Label.AsSpan(), DesignSystem.Px(TypeRole.Caption), 500).Width);
}
