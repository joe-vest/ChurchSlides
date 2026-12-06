using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;

namespace ChurchSlides.Engine.Check;

/// <summary>
/// Actions naming a slide, Show or Timer that isn't there (ACT-041), at Service, Show-in-Service, Show and Slide level.
/// Slide Actions are read on displayable slides only (C6.2 decision 2). The target is where the Action is plus what it
/// names, so one Action naming the same thing twice gives one warning.
/// </summary>
internal sealed class ActionTargetRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        foreach (var w in Check(context, context.Service.Actions, "service", "Service", null, null)) yield return w;

        for (var n = 0; n < context.Service.Items.Length; n++)
        {
            var item = context.Service.Items[n];
            var name = context.ItemName(n);
            foreach (var w in Check(context, item.Actions, $"{item.Id}", name, item.Id, null)) yield return w;
            if (context.Sequence.Items[n].Show is { } show)
                foreach (var w in Check(context, show.Actions, $"{item.Id}/show", name, item.Id, null)) yield return w;
        }

        foreach (var slide in context.Slides)
        {
            foreach (var w in Check(context, slide.Slide.Actions, $"{slide.Ref.ItemId}/{slide.Ref.SlideId}",
                         context.SlideName(slide), slide.Ref.ItemId, slide.Ref.SlideId))
                yield return w;
        }
    }

    /// <summary><paramref name="itemId"/> is the item "this Show" means (null for the Service's own Actions).</summary>
    private static IEnumerable<CheckWarning> Check(CheckContext context, ImmutableArray<TriggeredAction> actions,
        string where, string name, Id<ServiceItem>? itemId, Id<Slide>? slideId)
    {
        foreach (var action in actions)
        {
            if (action.Trigger is TimerExpired t && !TimerExists(context, t.TimerName))
                yield return Warning($"timer:{t.TimerName.ToLowerInvariant()}", $"an Action waits for Timer {t.TimerName}, which isn't defined.");

            foreach (var command in action.Commands)
            {
                var problem = command switch
                {
                    GoToSlide go when (go.Target.ItemId ?? itemId) is { } item && !context.Sequence.Contains(new SlideRef(item, go.Target.SlideId)) =>
                        ($"slide:{item}/{go.Target.SlideId}", "an Action goes to a slide that no longer exists."),
                    GoToItem go when context.ItemIndex(go.ItemId) < 0 =>
                        ($"item:{go.ItemId}", "an Action goes to a Show that isn't in the Service."),
                    StartTimer s when !TimerExists(context, s.TimerName) =>
                        ($"timer:{s.TimerName.ToLowerInvariant()}", $"an Action starts Timer {s.TimerName}, which isn't defined."),
                    StopTimer s when !TimerExists(context, s.TimerName) =>
                        ($"timer:{s.TimerName.ToLowerInvariant()}", $"an Action stops Timer {s.TimerName}, which isn't defined."),
                    _ => default((string Key, string Text)?),
                };
                if (problem is { } p) yield return Warning(p.Key, p.Text);
            }
        }

        CheckWarning Warning(string what, string text) =>
            new(CheckRules.ActionTarget, $"{where}>{what}", $"{name}: {text}", itemId, slideId);
    }

    private static bool TimerExists(CheckContext context, string name) => TimerListEditing.Find(context.Input.Settings, name) is not null;
}

/// <summary>
/// Zero-delay Actions that change slides in a cycle, which would trip the loop guard (ACT-040, C6.2 decision 7). Nodes
/// are (slide, entered from another Show). From a node, every zero-delay Slide displayed Action, and Show started
/// Action when entered, at any level gives an edge to where its first move lands, searched as the session moves. Each
/// cycle (a strongly connected component of two or more nodes) is one warning, keyed by its slides in Service order and
/// pointing at the first. Delayed, Timer, audio and Slide ended Actions aren't followed.
/// </summary>
internal sealed class ActionCycleRule : ICheckRule
{
    private readonly record struct Node(SlideRef Slide, bool Entered);

    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        var seq = context.Sequence;
        var starts = context.Slides.SelectMany(s => new[] { new Node(s.Ref, false), new Node(s.Ref, true) });
        foreach (var component in StronglyConnected(starts, node => Edges(context, node)).Where(c => c.Count > 1))
        {
            var slides = component.Select(n => n.Slide).Distinct().OrderBy(s => seq.All.IndexOf(s)).ToList();
            var first = slides[0];
            var firstName = context.Slides.FirstOrDefault(s => s.Ref == first) is { } c ? context.SlideName(c)
                : $"{context.ItemName(context.ItemIndex(first.ItemId))}, a skipped slide";
            yield return new CheckWarning(CheckRules.ActionCycle, string.Join(",", slides.Select(s => $"{s.ItemId}/{s.SlideId}")),
                $"{firstName}: Actions with no delay change slides in a loop ({slides.Count} slides), which the loop guard would stop.",
                first.ItemId, first.SlideId);
        }
    }

    private static IEnumerable<Node> Edges(CheckContext context, Node node)
    {
        var index = context.ItemIndex(node.Slide.ItemId);
        if (index < 0 || context.Sequence.Items[index].Show is not { } show) yield break;

        var slide = show.Slides.FirstOrDefault(s => s.Id == node.Slide.SlideId);
        var levels = new[]
        {
            (context.Service.Actions, ActionLevel.Service),
            (context.Service.Items[index].Actions, ActionLevel.ServiceItem),
            (show.Actions, ActionLevel.Show),
            (slide?.Actions ?? [], ActionLevel.Slide),
        };
        foreach (var (actions, level) in levels)
        {
            foreach (var action in actions)
            {
                if (action.Delay > TimeSpan.Zero || !ActionRules.IsAllowed(action.Trigger, level)) continue;
                if (action.Trigger is not (SlideDisplayed or ShowStarted) || (action.Trigger is ShowStarted && !node.Entered)) continue;

                var move = action.Commands.FirstOrDefault(IsMove);
                if (move is not null && Landing(context.Sequence, node.Slide, move) is { } to && to != node.Slide)
                    yield return new Node(to, to.ItemId != node.Slide.ItemId);
            }
        }
    }

    private static bool IsMove(Command c) => c is NextSlide or PreviousSlide or NextItem or PreviousItem or GoToSlide or GoToItem;

    /// <summary>Where the session's move would land from <paramref name="from"/> (PresentationSession, ACT-022).</summary>
    private static SlideRef? Landing(ServiceSequence seq, SlideRef from, Command move) => move switch
    {
        NextSlide => seq.NextDisplayable(from),
        PreviousSlide => seq.PreviousDisplayable(from),
        NextItem => seq.NextItemWithDisplayable(from.ItemId),
        PreviousItem => seq.PreviousItemWithDisplayable(from.ItemId),
        GoToSlide go when new SlideRef(go.Target.ItemId ?? from.ItemId, go.Target.SlideId) is var to && seq.Contains(to) => to,
        GoToItem go => seq.FirstDisplayableOf(go.ItemId),
        _ => null,
    };

    /// <summary>Tarjan's strongly connected components over the nodes reachable from <paramref name="starts"/>.</summary>
    private static List<List<Node>> StronglyConnected(IEnumerable<Node> starts, Func<Node, IEnumerable<Node>> edges)
    {
        var index = new Dictionary<Node, int>();
        var low = new Dictionary<Node, int>();
        var stack = new Stack<Node>();
        var onStack = new HashSet<Node>();
        var components = new List<List<Node>>();

        void Visit(Node v)
        {
            index[v] = low[v] = index.Count;
            stack.Push(v);
            onStack.Add(v);
            foreach (var w in edges(v).Distinct())
            {
                if (!index.ContainsKey(w))
                {
                    Visit(w);
                    low[v] = Math.Min(low[v], low[w]);
                }
                else if (onStack.Contains(w))
                {
                    low[v] = Math.Min(low[v], index[w]);
                }
            }

            if (low[v] != index[v]) return;
            var component = new List<Node>();
            Node popped;
            do
            {
                popped = stack.Pop();
                onStack.Remove(popped);
                component.Add(popped);
            }
            while (popped != v);
            components.Add(component);
        }

        foreach (var start in starts)
        {
            if (!index.ContainsKey(start)) Visit(start);
        }

        return components;
    }
}
