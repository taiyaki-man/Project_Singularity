using System;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class NodeCandidate
    {
        public string nodeId;
        public NodeType nodeType;
        public float matchScore;

        public List<string> matchedAliases = new();
        public List<string> matchedKeywords = new();
        public List<string> matchedNegativeKeywords = new();

        public override string ToString()
        {
            return $"{nodeType}:{nodeId} score={matchScore}";
        }
    }
}