using Mermaider.Models;

namespace Mermaider.Parsing;

/// <summary>
/// What is in which subgraph. A node that several subgraphs name is in the innermost of them, or else in the first, as that's where the
/// layout puts it. The id of a subgraph always means the subgraph, as in Mermaid, also where it stands among the nodes of another one.
/// </summary>
internal sealed class SubgraphContents
{
	private readonly Dictionary<string, string?> _parentOf = [with(StringComparer.Ordinal)];
	private readonly Dictionary<string, (string Subgraph, int Depth)> _subgraphOf = [with(StringComparer.Ordinal)];

	internal SubgraphContents(IReadOnlyList<MermaidSubgraph> subgraphs)
	{
		var open = new Stack<(MermaidSubgraph Subgraph, string? Parent, int Depth)>();
		Open(subgraphs, null, 1);
		while (open.Count > 0)
		{
			var (sg, parent, depth) = open.Pop();
			_parentOf[sg.Id] = parent;
			foreach (var id in sg.NodeIds)
			{
				if (!_subgraphOf.TryGetValue(id, out var known) || known.Depth < depth)
					_subgraphOf[id] = (sg.Id, depth);
			}
			Open(sg.Children, sg.Id, depth + 1);
		}

		// the first is popped first
		void Open(IReadOnlyList<MermaidSubgraph> children, string? parent, int depth)
		{
			for (var i = children.Count - 1; i >= 0; i--)
				open.Push((children[i], parent, depth));
		}
	}

	internal bool IsSubgraph(string id) => _parentOf.ContainsKey(id);

	/// <summary>Whether any subgraph has this id among its nodes, which it may also be that of a subgraph.</summary>
	internal bool IsNamedAsNode(string id) => _subgraphOf.ContainsKey(id);

	/// <summary>Whether a node or a subgraph is anywhere in <paramref name="subgraph"/>.</summary>
	internal bool Holds(string subgraph, string other)
	{
		var around = _parentOf.TryGetValue(other, out var parent) ? parent : _subgraphOf.GetValueOrDefault(other).Subgraph;
		while (around is not null)
		{
			if (around == subgraph)
				return true;
			around = _parentOf[around];
		}
		return false;
	}

	internal string? FirstNodeIn(string subgraph) => _subgraphOf.Keys.FirstOrDefault(id => !IsSubgraph(id) && Holds(subgraph, id));
}
