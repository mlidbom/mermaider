using Mermaider.Models;
using Mermaider.Parsing;
using Sugiyama;
using Sugiyama.Internal;

namespace Mermaider.Layout;

/// <summary>
/// Edges that end on a subgraph itself, as no node in it can stand for it, such as <c>Group --> Inner</c> where Inner is in Group. Like
/// Mermaid, we draw that one from the subgraph's border to Inner. The layout can't end an edge on the inside of a border. So it gets a point in
/// the subgraph to end the edge on, which makes room for the line, and from there the line is drawn on to the border.
/// </summary>
internal sealed class SubgraphBorderEnds(MermaidGraph graph)
{
	private const string Prefix = "\u0001border:";
	private const double TitleHeight = 28;

	private readonly Dictionary<string, (string Subgraph, bool Inside)> _points = [with(StringComparer.Ordinal)];
	private readonly Dictionary<string, List<string>> _pointsIn = [with(StringComparer.Ordinal)];
	private SubgraphContents? _contents;

	/// <summary>
	/// What the layout ends an edge on: the node, or a new point when it's a subgraph. When the edge comes from outside, also the
	/// subgraph, at whose border the router ends it.
	/// </summary>
	internal (string Id, string? Group) EndFor(string id, string otherEnd, int edge, List<LayoutNode> layoutNodes)
	{
		if (graph.Nodes.ContainsKey(id) || !(_contents ??= new SubgraphContents(graph.Subgraphs)).IsSubgraph(id))
			return (id, null);

		var point = $"{Prefix}{edge}:{id}";
		var inside = _contents.Holds(id, otherEnd);
		if (!_points.ContainsKey(point))
		{
			if (!_pointsIn.TryGetValue(id, out var points))
				_pointsIn[id] = points = [];
			points.Add(point);
			layoutNodes.Add(new LayoutNode(point, 1, 1));
			_points[point] = (id, inside);
		}
		return (point, inside ? null : id);
	}

	internal IReadOnlyList<string> NodesAndPointsIn(MermaidSubgraph sg) =>
		_pointsIn.TryGetValue(sg.Id, out var points) ? [.. sg.NodeIds, .. points] : sg.NodeIds;

	/// <summary>The subgraph that an edge runs to from its inside, when <paramref name="end"/> is such a point.</summary>
	internal string? SubgraphAround(string end) => _points.TryGetValue(end, out var point) && point.Inside ? point.Subgraph : null;

	/// <summary>The result without the points, and with the lines that ended on them drawn on to the borders.</summary>
	internal LayoutResult DrawOnToBorders(LayoutResult result, IReadOnlyList<LayoutEdge> layoutEdges)
	{
		if (_points.Count == 0)
			return result;

		var groups = new Dictionary<string, LayoutGroupResult>(StringComparer.Ordinal);
		var open = new Stack<LayoutGroupResult>(result.Groups);
		while (open.Count > 0)
		{
			var group = open.Pop();
			groups[group.Id] = group;
			foreach (var child in group.Children)
				open.Push(child);
		}

		var nodes = result.Nodes.Where(n => !_points.ContainsKey(n.Id)).ToList();
		var edges = result
			.Edges
			.Select(e =>
			{
				var points = e.Points.ToList();
				if (SubgraphAround(layoutEdges[e.OriginalIndex].Source) is { } from && groups.TryGetValue(from, out var source))
					StartAtBorder(points, source, nodes);
				if (SubgraphAround(layoutEdges[e.OriginalIndex].Target) is { } to && groups.TryGetValue(to, out var target))
				{
					points.Reverse();
					StartAtBorder(points, target, nodes);
					points.Reverse();
				}
				return e with { Points = points };
			})
			.ToList();
		return result with { Nodes = nodes, Edges = edges };
	}

	// Straight on, or to one of the sides when a node, a subgraph or the title is in the way
	private static void StartAtBorder(List<LayoutPoint> points, LayoutGroupResult group, List<LayoutNodeResult> nodes)
	{
		if (points.Count < 2)
			return;

		var start = points[0];
		var left = new LayoutPoint(group.X, start.Y);
		var right = new LayoutPoint(group.X + group.Width, start.Y);
		var top = new LayoutPoint(start.X, group.Y);
		var bottom = new LayoutPoint(start.X, group.Y + group.Height);
		var horizontal = Math.Abs(points[1].X - start.X) > Math.Abs(points[1].Y - start.Y);
		var straight = horizontal ? (points[1].X > start.X ? left : right) : (points[1].Y > start.Y ? top : bottom);
		var (before, after) = horizontal ? (top, bottom) : (left, right);
		var nearer = Distance(start, before) <= Distance(start, after) ? before : after;

		if (IsFree(straight))
		{
			points[0] = straight;
			return;
		}

		if (IsFree(nearer))
			points.Insert(0, nearer);
		else if (IsFree(nearer == before ? after : before))
			points.Insert(0, nearer == before ? after : before);
		else
			points[0] = straight;

		bool IsFree(LayoutPoint end)
		{
			if (nodes.Exists(n => Passes(end, n.X, n.Y, n.Width, n.Height)) || group.Children.Any(c => Passes(end, c.X, c.Y, c.Width, c.Height)))
				return false;
			// the renderer moves the title to the other end when only that one is free
			var title = FlowEdgeRouter.TitleWidth(group.Label, group.Width);
			return !Passes(end, group.X, group.Y, title, TitleHeight) || !Passes(end, group.X + group.Width - title, group.Y, title, TitleHeight);
		}

		bool Passes(LayoutPoint end, double x, double y, double width, double height) =>
			Math.Max(start.X, end.X) > x && Math.Min(start.X, end.X) < x + width && Math.Max(start.Y, end.Y) > y && Math.Min(start.Y, end.Y) < y + height;
	}

	private static double Distance(LayoutPoint a, LayoutPoint b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
}
