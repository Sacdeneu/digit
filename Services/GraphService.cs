using System.Collections.Generic;
using System.Linq;
using System;

namespace Digit.Services;

public class GraphNode
{
    public CommitItem Commit { get; set; }
    public int Lane { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int ColorIndex { get; set; }
}

public class GraphEdge
{
    public GraphNode From { get; set; }
    public GraphNode To { get; set; }
    public int ColorIndex { get; set; }
}

public class GraphData
{
    public List<GraphNode> Nodes { get; set; } = new();
    public List<GraphEdge> Edges { get; set; } = new();
    public int MaxLanes { get; set; }
}

public interface IGraphService
{
    GraphData CalculateGraph(IEnumerable<CommitItem> commits);
}

public class GraphService : IGraphService
{
    public GraphData CalculateGraph(IEnumerable<CommitItem> commits)
    {
        var data = new GraphData();
        var nodes = new List<GraphNode>();
        var lookup = new Dictionary<string, GraphNode>();
        
        // 1. Create Nodes
        int index = 0;
        foreach (var c in commits)
        {
            var node = new GraphNode 
            { 
                Commit = c, 
                Y = index++ // Y is just the row index
            };
            nodes.Add(node);
            lookup[c.Sha] = node;
        }

        // 2. Assign Lanes (Greedy)
        // Map: Sha -> Lane
        // We need to track which lanes are currently "occupied" by a parent waiting for a child
        // But here we iterate from Child (Latest) to Parent (Oldest) usually in Git log order.
        
        // Active "Flows": A flow is a connection from a child to a parent. 
        // When we encounter a node, it consumes flow(s) from its children and emits flow(s) to its parents.
        
        var lanes = new List<string>(); // List of Child SHAs that are "occupying" a lane, waiting for their parent.
        // Actually, it's better to track "Next Expected Parent SHA" for a lane?
        // Or simply: A lane follows a branch.
        
        // Simplest algo:
        // Iterate commits.
        // If commit is the first parent of a previous commit in Lane L, it takes Lane L.
        // Else, it takes a new empty Lane.
        // If commit is a merge (has multiple parents), it continues the lane of the first parent. Other parents are "branched off" or "merged in".

        // Let's try to track "Lane Allocations".
        // `activePaths` maps a ParentSHA to a LaneIndex.
        var activePaths = new Dictionary<string, int>();
        int nextFreeLane = 0;

        foreach (var node in nodes)
        {
            // Have we been assigned a lane by a child?
            if (activePaths.TryGetValue(node.Commit.Sha, out int assignedLane))
            {
                node.Lane = assignedLane;
                activePaths.Remove(node.Commit.Sha); // Concluded this segment
            }
            else
            {
                // New tip or untracked head
                // Find a free lane index? 
                // For simplicity, just increment. A smarter algo would reuse freed lanes.
                node.Lane = nextFreeLane++;
            }
            
            // Assign color based on branch (use first branch ref if available)
            var branchRef = node.Commit.Refs.FirstOrDefault(r => r.Type == RefType.Branch || r.Type == RefType.RemoteBranch);
            if (branchRef != null)
            {
                // Use hash of branch name for consistent color
                node.ColorIndex = Math.Abs(branchRef.Name.GetHashCode()) % 6;
            }
            else
            {
                // Fallback to lane-based color
                node.ColorIndex = node.Lane % 6;
            }

            // Propagate to parents
            var parents = node.Commit.ParentShas;
            if (parents.Count > 0)
            {
                // First parent continues the lane (usually)
                var p1 = parents[0];
                if (!activePaths.ContainsKey(p1))
                {
                    activePaths[p1] = node.Lane;
                }
                
                // Other parents (Merge)
                for (int i = 1; i < parents.Count; i++)
                {
                    var pOther = parents[i];
                    if (!activePaths.ContainsKey(pOther))
                    {
                         // They need a new lane if they don't have one
                         // BUT, we don't assign it here, we let the loop reach them.
                         // But we reserve it? 
                         // Issue: If we don't reserve, the next node might take a random lane.
                         // Let's strictly reserve lanes for known parents.
                         // If pOther is not in activePaths, it implies it's a "base" of a merge that hasn't been seen yet.
                         // We should give it a NEW lane to signify it's a different branch coming in.
                         activePaths[pOther] = nextFreeLane++;
                    }
                }
                
                // Create Edges
                foreach (var p in parents)
                {
                    // validation: check if parent exists in our loaded commits
                    // Note: p might be a full SHA or truncated, but lookup uses truncated SHA from commits
                    // Try exact match first, then try with full SHA if needed
                    if (lookup.TryGetValue(p, out var pNode))
                    {
                        // Edge color follows the child node's branch color
                        data.Edges.Add(new GraphEdge 
                        { 
                            From = node, 
                            To = pNode,
                            ColorIndex = node.ColorIndex // Edge color matches child branch
                        });
                    }
                    else if (p.Length > 7)
                    {
                        // Try with truncated SHA
                        var truncated = p.Substring(0, 7);
                        if (lookup.TryGetValue(truncated, out var pNodeTrunc))
                        {
                            data.Edges.Add(new GraphEdge 
                            { 
                                From = node, 
                                To = pNodeTrunc,
                                ColorIndex = node.ColorIndex
                            });
                        }
                    }
                }
            }
        }
        
        // Reuse lanes optimization could go here (if activePaths doesn't contain a lane, mark it free).
        
        data.Nodes = nodes;
        data.MaxLanes = nextFreeLane;
        
        // Assign X based on Lane
        foreach(var n in nodes) n.X = n.Lane;

        return data;
    }
}
