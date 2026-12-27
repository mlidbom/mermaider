using System.Text;
using AwesomeAssertions;
using Mermaider.Layout;
using Mermaider.Models;

namespace Mermaider.Tests.Rendering;

/// <summary>
/// An edge between a subgraph and something in it runs from or to the subgraph's border, as Mermaid (12.3) draws it. It never becomes an
/// edge between two nodes that nobody linked.
/// </summary>
public class SubgraphBorderEdgeTests
{
	[Test]
	[Arguments("flowchart TD\n  Start --> Group\n  subgraph Group[A subgraph with a node of its own id]\n    Group --> Inner\n  end\n", "Group", "Inner")]
	[Arguments("flowchart LR\n  subgraph one\n    A --> B --> C\n  end\n  one --> C\n", "one", "C")]
	[Arguments("flowchart TD\n  subgraph one\n    A --> B --> C\n    one --> C\n  end\n", "one", "C")]
	[Arguments("flowchart TD\n  subgraph one\n    subgraph two\n      A --> B\n    end\n    C\n  end\n  one -->|deep| B\n", "one", "B")]
	[Arguments("stateDiagram-v2\n  Start --> Group\n  state Group {\n    Group --> Inner\n  }\n", "Group", "Inner")]
	public void Runs_from_the_border_to_the_node(string source, string subgraph, string node)
	{
		var graph = Layout(source);

		var points = Edge(graph, subgraph, node).Points;
		OnBorder(points[0], Group(graph, subgraph)).Should().BeTrue();
		OnBorder(points[^1], Node(graph, node)).Should().BeTrue();
		graph.Nodes.Should().NotContain(n => n.Id == subgraph);
	}

	[Test]
	[Arguments("flowchart LR\n  subgraph one\n    A --> B\n  end\n  B --> one\n", "B", "one")]
	[Arguments("stateDiagram-v2\n  state one {\n    [*] --> A\n    A --> one : retry\n  }\n", "A", "one")]
	public void Runs_from_the_node_to_the_border(string source, string node, string subgraph)
	{
		var graph = Layout(source);

		var points = Edge(graph, node, subgraph).Points;
		OnBorder(points[0], Node(graph, node)).Should().BeTrue();
		OnBorder(points[^1], Group(graph, subgraph)).Should().BeTrue();
	}

	[Test]
	public void Runs_from_the_border_to_a_subgraph_in_it()
	{
		var graph = Layout("flowchart TD\n  subgraph one\n    subgraph two\n      A\n    end\n  end\n  one --> two\n");

		var points = graph.Edges.Should().ContainSingle().Which.Points;
		OnBorder(points[0], Group(graph, "one")).Should().BeTrue();
		OnBorder(points[^1], Group(graph, "two")).Should().BeTrue();
	}

	[Test]
	public void A_subgraph_linked_to_itself_loops_at_its_border()
	{
		var graph = Layout("flowchart LR\n  subgraph one\n    A\n  end\n  one --> one\n");

		var points = graph.Edges.Should().ContainSingle().Which.Points;
		OnBorder(points[0], Group(graph, "one")).Should().BeTrue();
		OnBorder(points[^1], Group(graph, "one")).Should().BeTrue();
	}

	/// <summary>The id of a subgraph always means the subgraph: a node of that id is never drawn beside it.</summary>
	[Test]
	[Arguments("flowchart LR\n  subgraph one\n    one\n  end\n  X --> one\n", "X", "one")]
	[Arguments("flowchart LR\n  subgraph one\n    two\n  end\n  subgraph two\n    one\n  end\n  X --> one\n", "X", "one")]
	[Arguments("flowchart LR\n  subgraph one\n    subgraph two\n      one --> two\n    end\n  end\n", "one", "two")]
	[Arguments("stateDiagram-v2\n  state one {\n    state two {\n      one --> two\n    }\n  }\n", "one", "two")]
	public void A_subgraph_that_only_names_subgraphs_is_the_end_itself(string source, string from, string to)
	{
		var graph = Layout(source);

		var points = Edge(graph, from, to).Points;
		IsAt(graph, points[0], from).Should().BeTrue();
		OnBorder(points[^1], Group(graph, to)).Should().BeTrue();
		graph.Nodes.Should().NotContain(n => n.Id != "X");
	}

	/// <summary>The redirected <c>A --> Q</c> has the same two ends as <c>A --> P</c>, which was cut off at Q's border for it.</summary>
	[Test]
	public void An_edge_to_a_node_is_not_taken_for_one_to_the_subgraph_around_it()
	{
		var graph = Layout("flowchart TD\n  A --> Q\n  A --> P\n  subgraph Q\n    P --> R\n  end\n");

		OnBorder(graph.Edges[0].Points[^1], Group(graph, "Q")).Should().BeTrue();
		OnBorder(graph.Edges[1].Points[^1], Node(graph, "P")).Should().BeTrue();
	}

	/// <summary>Whatever is nested in or linked to whatever: every edge begins and ends at the node or the subgraph that it names.</summary>
	[Test]
	[Arguments(DiagramType.Flowchart)]
	[Arguments(DiagramType.State)]
	public void Every_edge_joins_what_it_names(DiagramType type)
	{
		for (var seed = 0; seed < 1_000; seed++)
		{
			var (source, edges) = RandomGroups(type, new Random(seed));
			var graph = Layout(source);

			graph.Edges.Should().HaveCount(edges.Count);
			for (var i = 0; i < edges.Count; i++)
			{
				var points = graph.Edges[i].Points;
				IsAt(graph, points[0], edges[i].From).Should().BeTrue($"edge {edges[i]} begins at {edges[i].From}:\n{source}");
				IsAt(graph, points[^1], edges[i].To).Should().BeTrue($"edge {edges[i]} ends at {edges[i].To}:\n{source}");
			}
		}
	}

	private static bool IsAt(PositionedGraph graph, Point point, string id) =>
		graph.Nodes.Any(n => n.Id == id && OnBorder(point, (n.X, n.Y, n.Width, n.Height))) || All(graph.Groups).Any(g => g.Id == id && OnBorder(point, g));

	private static (string Source, List<(string From, string To)> Edges) RandomGroups(DiagramType type, Random random)
	{
		var flowchart = type == DiagramType.Flowchart;
		var sb = new StringBuilder(flowchart ? "flowchart TD\n" : "stateDiagram-v2\n");
		var edges = new List<(string, string)>();
		Append(0);
		return (sb.ToString(), edges);

		string Id() => "ABCPQR"[random.Next(6)].ToString();

		void Append(int depth)
		{
			for (var n = random.Next(1, 5); n > 0; n--)
			{
				if (depth < 3 && random.Next(3) == 0)
				{
					_ = sb.Append(flowchart ? $"subgraph {"PQR"[random.Next(3)]}\n" : $"state {"PQR"[random.Next(3)]} {{\n");
					Append(depth + 1);
					_ = sb.Append(flowchart ? "end\n" : "}\n");
					continue;
				}

				var edge = (Id(), Id());
				edges.Add(edge);
				_ = sb.Append($"{edge.Item1} --> {edge.Item2}\n");
			}
		}
	}

	private static PositionedGraph Layout(string source) => LightweightLayoutEngine.Layout(MermaidRenderer.Parse(source));

	private static PositionedEdge Edge(PositionedGraph graph, string from, string to) =>
		graph.Edges.Should().ContainSingle(e => e.Source == from && e.Target == to).Which;

	private static (double X, double Y, double W, double H) Node(PositionedGraph graph, string id)
	{
		var node = graph.Nodes.Single(n => n.Id == id);
		return (node.X, node.Y, node.Width, node.Height);
	}

	private static PositionedGroup Group(PositionedGraph graph, string id) => All(graph.Groups).Single(g => g.Id == id);

	private static IEnumerable<PositionedGroup> All(IEnumerable<PositionedGroup> groups) => groups.SelectMany(g => All(g.Children).Prepend(g));

	private static bool OnBorder(Point point, PositionedGroup group) => OnBorder(point, (group.X, group.Y, group.Width, group.Height));

	private static bool OnBorder(Point point, (double X, double Y, double W, double H) box)
	{
		var (dx, dy) =
			(Math.Min(Math.Abs(point.X - box.X), Math.Abs(point.X - box.X - box.W)), Math.Min(Math.Abs(point.Y - box.Y), Math.Abs(point.Y - box.Y - box.H)));
		var within = point.X >= box.X - 1 && point.X <= box.X + box.W + 1 && point.Y >= box.Y - 1 && point.Y <= box.Y + box.H + 1;
		return within && Math.Min(dx, dy) < 1;
	}
}
