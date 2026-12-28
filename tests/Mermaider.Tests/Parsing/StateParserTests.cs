using AwesomeAssertions;
using Mermaider.Models;

namespace Mermaider.Tests.Parsing;

public class StateParserTests
{
	[Test]
	public void ParsesClassDef()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef badEvent fill:#f00,color:white
			[*] --> Crash
			Crash --> [*]
			"""
		);

		graph.ClassDefs.Should().ContainKey("badEvent");
		graph.ClassDefs["badEvent"].Should().ContainKey("fill");
		graph.ClassDefs["badEvent"]["fill"].Should().Be("#f00");
		graph.ClassDefs["badEvent"]["color"].Should().Be("white");
	}

	[Test]
	public void ParsesClassAssignment()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef badEvent fill:#f00,color:white
			[*] --> Crash
			Crash --> [*]
			class Crash badEvent
			"""
		);

		graph.ClassAssignments.Should().ContainKey("Crash");
		graph.ClassAssignments["Crash"].Should().Be("badEvent");
	}

	[Test]
	public void ParsesMultipleClassAssignments()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef highlight fill:#ff0
			[*] --> A
			A --> B
			B --> [*]
			class A,B highlight
			"""
		);

		graph.ClassAssignments.Should().ContainKey("A");
		graph.ClassAssignments.Should().ContainKey("B");
		graph.ClassAssignments["A"].Should().Be("highlight");
		graph.ClassAssignments["B"].Should().Be("highlight");
	}

	[Test]
	public void ParsesClassShorthandStandalone()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef movement font-style:italic
			[*] --> Moving
			Moving --> [*]
			Moving:::movement
			"""
		);

		graph.ClassAssignments.Should().ContainKey("Moving");
		graph.ClassAssignments["Moving"].Should().Be("movement");
	}

	[Test]
	public void ParsesClassShorthandInTransitionSource()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef movement font-style:italic
			[*] --> Moving
			Moving:::movement --> Still
			"""
		);

		graph.ClassAssignments.Should().ContainKey("Moving");
		graph.ClassAssignments["Moving"].Should().Be("movement");
		graph.Edges.Should().HaveCount(2);
	}

	[Test]
	public void ParsesClassShorthandInTransitionTarget()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef badEvent fill:#f00
			Moving --> Crash:::badEvent
			"""
		);

		graph.ClassAssignments.Should().ContainKey("Crash");
		graph.ClassAssignments["Crash"].Should().Be("badEvent");
	}

	[Test]
	public void ParsesStyleDirective()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			[*] --> Active
			Active --> [*]
			style Active fill:#0f0,stroke:#333
			"""
		);

		graph.NodeStyles.Should().ContainKey("Active");
		graph.NodeStyles["Active"]["fill"].Should().Be("#0f0");
		graph.NodeStyles["Active"]["stroke"].Should().Be("#333");
	}

	[Test]
	public void ParsesClassDefDefault()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef default fill:#ddd
			[*] --> Still
			Still --> Moving
			Moving --> [*]
			"""
		);

		graph.ClassDefs.Should().ContainKey("default");
		graph.ClassAssignments.Should().ContainKey("Still");
		graph.ClassAssignments.Should().ContainKey("Moving");
		graph.ClassAssignments["Still"].Should().Be("default");
		graph.ClassAssignments["Moving"].Should().Be("default");
	}

	[Test]
	public void ClassDefDefaultDoesNotOverrideExplicit()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef default fill:#ddd
			classDef special fill:#f00
			[*] --> Still
			Still --> Moving
			Moving --> [*]
			class Moving special
			"""
		);

		graph.ClassAssignments["Still"].Should().Be("default");
		graph.ClassAssignments["Moving"].Should().Be("special");
	}

	[Test]
	public void ParsesFullExample()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef badBadEvent fill:#f00,color:white,font-weight:bold,stroke-width:2px,stroke:yellow
			classDef movement font-style:italic
			classDef default fill:#ddd
			[*] --> Still
			Still --> [*]
			Still --> Moving
			Moving --> Still
			Moving --> Crash
			Crash --> [*]
			class Still default
			class Moving movement
			class Crash badBadEvent
			SomeState:::movement
			"""
		);

		graph.ClassDefs.Should().HaveCount(3);
		graph.ClassDefs.Should().ContainKey("badBadEvent");
		graph.ClassDefs.Should().ContainKey("movement");
		graph.ClassDefs.Should().ContainKey("default");

		graph.ClassAssignments["Still"].Should().Be("default");
		graph.ClassAssignments["Moving"].Should().Be("movement");
		graph.ClassAssignments["Crash"].Should().Be("badBadEvent");
		graph.ClassAssignments["SomeState"].Should().Be("movement");

		graph.Nodes.Should().ContainKey("SomeState");
	}

	[Test]
	public void TransitionWithClassPreservesLabel()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			classDef highlight fill:#ff0
			[*] --> Active
			Active:::highlight --> Done : finished
			"""
		);

		graph.ClassAssignments["Active"].Should().Be("highlight");
		var edge = graph.Edges[1];
		edge.Source.Should().Be("Active");
		edge.Target.Should().Be("Done");
		edge.Label.Should().Be("finished");
	}

	[Test]
	public void StyleDirectiveMultipleNodes()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			[*] --> A
			A --> B
			B --> [*]
			style A,B fill:#0f0
			"""
		);

		graph.NodeStyles.Should().ContainKey("A");
		graph.NodeStyles.Should().ContainKey("B");
		graph.NodeStyles["A"]["fill"].Should().Be("#0f0");
		graph.NodeStyles["B"]["fill"].Should().Be("#0f0");
	}

	[Test]
	public void ExistingTransitionsStillWork()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			[*] --> Still
			Still --> [*]
			Still --> Moving
			Moving --> Still
			Moving --> Crash
			Crash --> [*]
			"""
		);

		graph.Edges.Should().HaveCount(6);
		graph.Nodes.Should().ContainKey("Still");
		graph.Nodes.Should().ContainKey("Moving");
		graph.Nodes.Should().ContainKey("Crash");
	}

	[Test]
	public void TransitionWithLabelStillWorks()
	{
		var graph = MermaidRenderer.Parse("""
			stateDiagram-v2
			[*] --> Active
			Active --> Done : task complete
			""");

		graph.Edges.Should().HaveCount(2);
		graph.Edges[1].Label.Should().Be("task complete");
	}

	// #81: a transition naming a composite nested in another composite, or a composite that holds only composites
	[Test]
	[Arguments("stateDiagram-v2\nstate P {\n  a --> R\n  state R {\n    [*] --> f\n  }\n}")]
	[Arguments("stateDiagram-v2\nstate P {\n  state R {\n    [*] --> f\n  }\n  a --> R\n}")]
	[Arguments("stateDiagram-v2\nstate P {\n  a\n  state R {\n    [*] --> f\n  }\n}\nR --> a")]
	[Arguments("stateDiagram-v2\nstate P {\n  state R {\n    [*] --> f\n  }\n}\na --> P")]
	[Arguments("stateDiagram-v2\nstate P {\n  state R {\n    [*] --> f\n  }\n}\nP --> a")]
	public void Edges_to_nested_composites_resolve_to_states_inside_them(string source)
	{
		var graph = MermaidRenderer.Parse(source);

		foreach (var edge in graph.Edges)
		{
			graph.Nodes.Should().ContainKey(edge.Source, "every edge endpoint must be a laid-out node");
			graph.Nodes.Should().ContainKey(edge.Target, "every edge endpoint must be a laid-out node");
		}
		AllNodeIds(graph.Subgraphs).Should().OnlyContain(id => graph.Nodes.ContainsKey(id), "a composite is not a node of its parent");

		var svg = MermaidRenderer.RenderSvg(source);
		svg.Should().Contain("<svg");
	}

	[Test]
	public void Edge_to_nested_composite_enters_at_its_start_state()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			state P {
				a --> R
				state R {
					[*] --> f
				}
			}
			"""
		);

		var edge = graph.Edges.Single(e => e.Source == "a");
		graph.Nodes[edge.Target].Shape.Should().Be(NodeShape.StateStart);
		graph.SubgraphEdgeRedirections.Values.Should().Contain(r => r.TargetSubgraph == "R");
		graph.Subgraphs.Single().NodeIds.Should().Equal("a");
	}

	[Test]
	public void Edge_to_composite_holding_only_composites_enters_through_its_first_child()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			state P {
				state R {
					[*] --> f
				}
			}
			a --> P
			"""
		);

		var edge = graph.Edges.Single(e => e.Source == "a");
		graph.Nodes[edge.Target].Shape.Should().Be(NodeShape.StateStart);
		graph.SubgraphEdgeRedirections.Values.Should().Contain(r => r.TargetSubgraph == "P");
	}

	[Test]
	[Arguments("B : Later")]
	[Arguments("state \"Later\" as B")]
	[Arguments("state S {\nB : Later\n}")]
	public void A_description_after_the_first_mention_of_a_state_is_its_label(string statement)
	{
		var graph = MermaidRenderer.Parse($"stateDiagram-v2\nA --> B\n{statement}");

		graph.Nodes["B"].Label.Should().Be("Later");
		graph.NodeOrder.Should().Equal("A", "B");
	}

	[Test]
	public void Descriptions_of_the_same_state_are_collected()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			A --> B
			state "One" as B
			B : Two
			B : Three
			"""
		);

		graph.Nodes["B"].Label.Should().Be("One\nTwo\nThree");
	}

	[Test]
	public void A_choice_that_is_described_is_a_state_but_a_state_does_not_become_a_choice()
	{
		var graph = MermaidRenderer.Parse(
			"""
			stateDiagram-v2
			state C <<choice>>
			A --> C
			C : Described
			state A <<choice>>
			"""
		);

		graph.Nodes["C"].Should().Be(new MermaidNode("C", "Described", NodeShape.Rounded));
		graph.Nodes["A"].Should().Be(new MermaidNode("A", "A", NodeShape.Rounded));
	}

	[Test]
	[Arguments("C : Described\nstate C {\nX --> Y\n}")]
	[Arguments("state C {\nX --> Y\n}\nC : Described")]
	[Arguments("state C {\nC : Described\nX --> Y\n}")]
	[Arguments("state \"Described\" as C\nstate C {\nX --> Y\n}")]
	[Arguments("state C {\nX --> Y\n}\nstate \"Described\" as C")]
	[Arguments("state \"Described\" as C {\nX --> Y\n}")]
	[Arguments("state C {\nX\n}\nC : Described\nstate C {\nX --> Y\n}")]
	[Arguments("state C {\nX\n}\nstate \"Described\" as C {\nX --> Y\n}")]
	public void The_description_of_a_composite_is_its_title_and_makes_no_state_of_it(string statements)
	{
		var graph = MermaidRenderer.Parse($"stateDiagram-v2\nA --> C\n{statements}");

		graph.Nodes.Keys.Should().BeEquivalentTo("A", "X", "Y");
		var composite = graph.Subgraphs.Should().ContainSingle().Which;
		composite.Id.Should().Be("C");
		composite.Label.Should().Be("Described");
	}

	[Test]
	[Arguments("state P {\nC : Described\nstate C {\nX --> Y\n}\n}")]
	[Arguments("state P {\nstate C {\nX --> Y\n}\nstate \"Described\" as C\n}")]
	[Arguments("state P {\nstate C {\nX --> Y\n}\n}\nC : Described")]
	public void The_description_of_a_nested_composite_is_its_title(string statements)
	{
		var graph = MermaidRenderer.Parse($"stateDiagram-v2\nA --> C\n{statements}");

		graph.Nodes.Keys.Should().BeEquivalentTo("A", "X", "Y");
		var parent = graph.Subgraphs.Should().ContainSingle().Which;
		parent.Label.Should().Be("P");
		parent.Children.Should().ContainSingle().Which.Label.Should().Be("Described");
	}

	[Test]
	[Arguments("C : One\nC : Two\nstate C {\nX --> Y\n}", "One")]
	[Arguments("C : One\nstate C {\nX --> Y\n}\nC : Two", "One")]
	[Arguments("C : One\nstate \"Two\" as C {\nX --> Y\n}", "Two")]
	[Arguments("state \"One\" as C {\nX --> Y\n}\nC : Two", "One")]
	[Arguments("state \"One\" as C {\nX\n}\nstate \"Two\" as C {\nX --> Y\n}", "One")]
	public void A_composite_with_several_titles_is_drawn_with_that_of_its_block_or_else_the_first(string statements, string title)
	{
		foreach (var mode in new[] { ParseMode.Strict, ParseMode.Lenient })
		{
			var graph = MermaidRenderer.Parse($"stateDiagram-v2\nA --> C\n{statements}", mode);

			graph.Nodes.Keys.Should().BeEquivalentTo("A", "X", "Y");
			graph.Subgraphs.Should().ContainSingle().Which.Label.Should().Be(title);
		}
	}

	private static IEnumerable<string> AllNodeIds(IReadOnlyList<MermaidSubgraph> subgraphs) =>
		subgraphs.SelectMany(sg => sg.NodeIds.Concat(AllNodeIds(sg.Children)));
}
