using AwesomeAssertions;
using Mermaider.Models;
using Mermaider.Parsing;

namespace Mermaider.Tests.Rendering;

/// <summary>
/// The same id twice: Mermaid (12.3) draws subgraphs, composite states and namespaces of the same id as one, and so do we, instead of
/// crashing or never finishing.
/// </summary>
public class RepeatedIdTests
{
	[Test]
	[Arguments("flowchart LR\n  subgraph one\n    A\n  end\n  subgraph one\n    B\n  end\n  one --> C\n")]
	[Arguments("flowchart LR\n  subgraph one\n  end\n  subgraph one\n  end\n  A\n")]
	[Arguments("flowchart LR\n  subgraph one\n    A\n    subgraph one\n      B\n    end\n  end\n")]
	[Arguments("flowchart LR\n  subgraph p\n    subgraph q\n      A\n    end\n  end\n  subgraph q\n    subgraph p\n      B\n    end\n  end\n")]
	[Arguments("stateDiagram-v2\n  state one {\n    [*] --> a\n  }\n  state one {\n    [*] --> b\n  }\n")]
	[Arguments("stateDiagram-v2\n  [*] --> one\n  state one {\n    a --> b\n  }\n  one --> two\n  state one {\n    c --> d\n  }\n")]
	[Arguments("classDiagram\n  namespace N {\n    class A\n  }\n  namespace N {\n    class A\n    class B\n  }\n")]
	[Arguments("classDiagram\n  namespace N {\n    class A\n    class A\n  }\n")]
	public void Renders(string source) => MermaidRenderer.RenderSvg(source).Should().StartWith("<svg");

	[Test]
	[Arguments("flowchart LR\n  subgraph one\n    one\n  end\n  X --> one\n")]
	[Arguments("flowchart LR\n  subgraph one\n    two\n  end\n  subgraph two\n    one\n  end\n  X --> one\n")]
	[Arguments("flowchart LR\n  subgraph one\n    subgraph two\n      one --> two\n    end\n  end\n")]
	[Timeout(10_000)]
	public async Task An_edge_to_a_subgraph_with_a_node_of_its_own_id_in_it_finishes(string source, CancellationToken cancellationToken)
	{
		var svg = await Task.Run(() => MermaidRenderer.RenderSvg(source), cancellationToken).WaitAsync(cancellationToken);

		svg.Should().StartWith("<svg");
	}

	[Test]
	public void Subgraphs_of_the_same_id_are_one_with_the_title_of_the_first()
	{
		var graph = FlowchartParser.Parse(["flowchart LR", "subgraph one [First]", "A", "end", "subgraph one [Second]", "direction TB", "B", "end",]);

		var subgraph = graph.Subgraphs.Should().ContainSingle().Which;
		subgraph.Label.Should().Be("First");
		subgraph.NodeIds.Should().Equal("A", "B");
		subgraph.Direction.Should().Be(Direction.TB);
	}

	[Test]
	public void Subgraphs_of_the_same_id_are_one_wherever_they_are()
	{
		var graph = FlowchartParser.Parse(["flowchart LR", "subgraph one", "A", "end", "subgraph p", "C", "subgraph one", "B", "end", "end",]);

		var parent = graph.Subgraphs.Should().ContainSingle().Which;
		parent.Id.Should().Be("p");
		parent.Children.Should().ContainSingle().Which.NodeIds.Should().Equal("A", "B");
	}

	[Test]
	[Arguments("One two", "One two")]
	[Arguments("A-1", "A.1")]
	public void Subgraphs_with_a_space_in_the_title_or_with_different_titles_stay_apart(string first, string second)
	{
		var graph = FlowchartParser.Parse(["flowchart LR", $"subgraph {first}", "A", "end", $"subgraph {second}", "B", "end",]);

		graph.Subgraphs.Select(s => s.Label).Should().Equal(first, second);
		graph.Subgraphs.Select(s => s.Id).Should().OnlyHaveUniqueItems();
	}
}
