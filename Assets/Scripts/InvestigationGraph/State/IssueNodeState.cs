using System;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class IssueNodeState
    {
        public List<IssueNodeId> discoveredIssueIds = new();
        public List<IssueNodeId> pursuableIssueIds = new();
        public List<IssueNodeId> resolvedIssueIds = new();

        public bool IsDiscovered(IssueNodeId id)
        {
            return discoveredIssueIds.Contains(id);
        }

        public bool IsPursuable(IssueNodeId id)
        {
            return pursuableIssueIds.Contains(id);
        }

        public bool IsResolved(IssueNodeId id)
        {
            return resolvedIssueIds.Contains(id);
        }

        public void Discover(IssueNodeId id)
        {
            if (!discoveredIssueIds.Contains(id))
            {
                discoveredIssueIds.Add(id);
            }
        }

        public void MarkPursuable(IssueNodeId id)
        {
            Discover(id);

            if (!pursuableIssueIds.Contains(id))
            {
                pursuableIssueIds.Add(id);
            }
        }

        public void Resolve(IssueNodeId id)
        {
            Discover(id);

            if (!resolvedIssueIds.Contains(id))
            {
                resolvedIssueIds.Add(id);
            }
        }
    }
}