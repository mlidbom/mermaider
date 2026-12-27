using System.Runtime.CompilerServices;
using Mermaider.Models;

namespace Mermaider.Parsing;

/// <summary>
/// Subgraphs and composite states of the same id are one group, as in Mermaid: with the title of the first, inside the first parent
/// that any of them has, and with everything that is in any of them.
/// </summary>
internal static class SubgraphMerger
{
	private sealed class Group(MermaidSubgraph first)
	{
		internal MermaidSubgraph First { get; } = first;
		internal List<string> NodeIds { get; } = [];
		internal Direction? Direction { get; set; }
		internal Group? Parent { get; set; }

		internal bool IsWithin(Group other)
		{
			for (var group = this; group is not null; group = group.Parent)
			{
				if (group == other)
					return true;
			}
			return false;
		}
	}

	internal static List<MermaidSubgraph> Merge(List<MermaidSubgraph> subgraphs)
	{
		var groups = new Dictionary<string, Group>(StringComparer.Ordinal);
		if (!Collect(subgraphs, null, groups))
			return subgraphs;

		var children = groups.Values.ToLookup(g => g.Parent);
		return Build(null);

		List<MermaidSubgraph> Build(Group? parent)
		{
			RuntimeHelpers.EnsureSufficientExecutionStack();
			return children[parent].Select(g => g.First with { NodeIds = g.NodeIds, Children = Build(g), Direction = g.Direction }).ToList();
		}
	}

	/// <summary>Whether any id came up more than once.</summary>
	private static bool Collect(IReadOnlyList<MermaidSubgraph> subgraphs, Group? parent, Dictionary<string, Group> groups)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		var repeated = false;
		foreach (var sg in subgraphs)
		{
			if (groups.TryGetValue(sg.Id, out var group))
				repeated = true;
			else
				groups[sg.Id] = group = new Group(sg);

			group.NodeIds.AddRange(sg.NodeIds.Except(group.NodeIds).ToList());
			group.Direction ??= sg.Direction;
			if (parent is not null && !parent.IsWithin(group))
				group.Parent ??= parent;

			repeated |= Collect(sg.Children, group, groups);
		}
		return repeated;
	}
}
