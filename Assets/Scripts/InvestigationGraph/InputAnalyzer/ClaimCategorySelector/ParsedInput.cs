using System;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class ParsedInput
    {
        public string rawText;
        public string normalizedText;

        public List<Claim> claims = new();

        public List<InfoNodeId> mentionedInfoNodeIds = new();
        public List<IssueNodeId> mentionedIssueNodeIds = new();

        public InputIntentType inputTypeSummary;

        public override string ToString()
        {
            return $"ParsedInput(intent={inputTypeSummary}, claims={claims.Count})";
        }
    }
}