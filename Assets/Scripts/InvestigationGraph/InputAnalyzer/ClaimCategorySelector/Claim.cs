using System;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class Claim
    {
        public string rawText;

        public string primaryNodeId;
        public NodeType? primaryNodeType;

        public List<string> candidateNodeIds = new();
        public List<string> targetNodeIds = new();
        public List<string> supportNodeIds = new();

        public string supportText;
        public string conclusionText;
        public string reasoningPattern;

        public InputIntentType intentType;
        public ConclusionStrength conclusionStrength;

        public bool hasInferenceConnector;
        public bool hasQuestionForm;

        public override string ToString()
        {
            return $"Claim(raw='{rawText}', primary={primaryNodeType}:{primaryNodeId}, intent={intentType}, strength={conclusionStrength}, pattern={reasoningPattern})";
        }
    }
}