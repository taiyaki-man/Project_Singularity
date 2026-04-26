using System.Text;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public class GraphParsingDebugTester : MonoBehaviour
    {
        [TextArea(3, 10)]
        public string testInput;

        public InfoNodeDatabaseSO infoDb;
        public IssueNodeDatabaseSO issueDb;

        [Tooltip("主対象候補として採用する最低スコア")]
        public float candidateThreshold = 3f;

        [ContextMenu("Run Parse Test")]
        public void RunParseTest()
        {
            if (infoDb == null || issueDb == null)
            {
                Debug.LogWarning("[GraphParsingDebugTester] DB reference is missing.");
                return;
            }

            var parsed = ParsedInputBuilder_df.Build(testInput, infoDb, issueDb, candidateThreshold);

            var sb = new StringBuilder();

            sb.AppendLine("========== Parse Test ==========");
            sb.AppendLine($"[Raw]");
            sb.AppendLine(parsed.rawText);
            sb.AppendLine();

            sb.AppendLine($"[Normalized]");
            sb.AppendLine(parsed.normalizedText);
            sb.AppendLine();

            sb.AppendLine($"[InputSummary] {parsed.inputTypeSummary}");
            sb.AppendLine($"[MentionedInfo] {JoinEnumList(parsed.mentionedInfoNodeIds)}");
            sb.AppendLine($"[MentionedIssue] {JoinEnumList(parsed.mentionedIssueNodeIds)}");
            sb.AppendLine();

            sb.AppendLine("[Claims]");
            for (int i = 0; i < parsed.claims.Count; i++)
            {
                var c = parsed.claims[i];

                sb.AppendLine($"-- Claim {i} --------------------");
                sb.AppendLine($"rawText           : {c.rawText}");
                sb.AppendLine($"reasoningPattern  : {Safe(c.reasoningPattern)}");
                sb.AppendLine($"supportText       : {Safe(c.supportText)}");
                sb.AppendLine($"conclusionText    : {Safe(c.conclusionText)}");
                sb.AppendLine($"primaryNode       : {FormatPrimary(c)}");
                sb.AppendLine($"intentType        : {c.intentType}");
                sb.AppendLine($"conclusionStrength: {c.conclusionStrength}");
                sb.AppendLine($"hasInference      : {c.hasInferenceConnector}");
                sb.AppendLine($"hasQuestionForm   : {c.hasQuestionForm}");
                sb.AppendLine($"candidateNodeIds  : {JoinStringList(c.candidateNodeIds)}");
                sb.AppendLine($"targetNodeIds     : {JoinStringList(c.targetNodeIds)}");
                sb.AppendLine($"supportNodeIds    : {JoinStringList(c.supportNodeIds)}");
                sb.AppendLine();
            }

            sb.AppendLine("================================");

            Debug.Log(sb.ToString());
        }

        private static string Safe(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "(none)" : value;
        }

        private static string FormatPrimary(Claim claim)
        {
            if (string.IsNullOrWhiteSpace(claim.primaryNodeId) || claim.primaryNodeType == null)
                return "(none)";

            return $"{claim.primaryNodeType}:{claim.primaryNodeId}";
        }

        private static string JoinStringList(System.Collections.Generic.List<string> list)
        {
            if (list == null || list.Count == 0)
                return "(none)";

            return string.Join(", ", list);
        }

        private static string JoinEnumList<T>(System.Collections.Generic.List<T> list)
        {
            if (list == null || list.Count == 0)
                return "(none)";

            return string.Join(", ", list);
        }
    }
}