using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class IssueNodeEntry
    {
        public IssueNodeId id;
        public string title;

        [TextArea]
        public string description;

        [Header("Prerequisites")]
        public List<InfoNodeId> requiredInfoIds = new();
        public List<IssueNodeId> requiredIssueIds = new();

        [Tooltip("どれか1つ満たせばよい情報ノード")]
        public List<InfoNodeId> optionalInfoIds = new();

        [Tooltip("どれか1つ満たせばよい論点ノード")]
        public List<IssueNodeId> optionalIssueIds = new();

        [Header("Query")]

        [Tooltip("強い一致。このノードをほぼ直接指すような語")]
        public List<string> aliases = new();
        [Tooltip("弱い一致。このノードに関連する語")]
        public List<string> keywords = new();
        [Tooltip("減点語。別のノードを指す可能性が高い語")]
        public List<string> negativeKeywords = new();

        [Header("Reasoning")]
        public ConclusionStrength maxAllowedConclusion = ConclusionStrength.Likely;
        public List<InfoNodeId> preferredSupportInfoIds = new();
        public List<IssueNodeId> preferredSupportIssueIds = new();

        [Header("On Resolve")]
        [TextArea]
        public string resolvedResponse;

        [TextArea]
        public string summaryText;

        public List<IssueNodeId> parentIssueIds = new();
        public List<IssueNodeId> siblingHintIssueIds = new();
        public List<InfoNodeId> revealInfoOnResolve = new();

        [Header("Flags")]
        public bool isDecisive;
        public bool isPhaseGate;
        public bool showInSummary;
    }
}