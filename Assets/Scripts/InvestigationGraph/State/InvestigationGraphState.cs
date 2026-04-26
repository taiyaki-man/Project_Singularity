using System;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class InvestigationGraphState
    {
        public InfoNodeState info = new();
        public IssueNodeState issue = new();
    }
}