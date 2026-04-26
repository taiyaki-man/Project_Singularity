using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class InfoNodeEntry
    {
        public InfoNodeId id;
        public string title;

        [TextArea]
        public string responseText;

        [Header("Query")]
        public List<string> aliases = new();
        public List<string> keywords = new();
        public List<string> negativeKeywords = new();

        [Header("Flags")]
        public bool isDecisive;
        public bool showInSummary;

        [TextArea]
        public string summaryText;
    }
}