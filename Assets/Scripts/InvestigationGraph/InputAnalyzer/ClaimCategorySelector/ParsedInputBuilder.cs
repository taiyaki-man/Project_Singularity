using System.Collections.Generic;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public static class ParsedInputBuilder
    {
        private static readonly string[] InferenceConnectors =
        {
            "なら",
            "だから",
            "つまり",
            "ということは",
            "はず",
            "しかない"
        };

        private static readonly string[] ConfirmedMarkers =
        {
            "に違いない",
            "犯人だ",
            "殺した",
            "やった"
        };

        private static readonly string[] LikelyMarkers =
        {
            "はずだ",
            "はず",
            "だろう",
            "のでは"
        };

        private static readonly string[] PossibilityMarkers =
        {
            "かもしれない",
            "可能性"
        };

        public static ParsedInput Build(
            string rawText,
            InfoNodeDatabaseSO infoDb,
            IssueNodeDatabaseSO issueDb,
            float candidateThreshold = 3f)
        {
            var parsed = new ParsedInput
            {
                rawText = rawText,
                normalizedText = InputNormalizer.Normalize(rawText)
            };

            var clauses = ClaimSplitter.SplitToClauses(parsed.normalizedText);

            foreach (var clause in clauses)
            {
                var candidates = NodeResolver.ResolveCandidates(clause, infoDb, issueDb);
                var claim = BuildClaim(clause, candidates, candidateThreshold);

                parsed.claims.Add(claim);

                CollectMentionedNodes(parsed, claim);
            }

            parsed.inputTypeSummary = SummarizeIntent(parsed.claims);
            return parsed;
        }

        private static Claim BuildClaim(
            string clause,
            List<NodeCandidate> candidates,
            float candidateThreshold)
        {
            var claim = new Claim
            {
                rawText = clause,
                hasQuestionForm = clause.Contains("？") || clause.Contains("?") || clause.Contains("のか"),
                hasInferenceConnector = ContainsAny(clause, InferenceConnectors),
                conclusionStrength = DetectConclusionStrength(clause)
            };

            foreach (var candidate in candidates)
            {
                claim.candidateNodeIds.Add($"{candidate.nodeType}:{candidate.nodeId}");
            }

            var primary = GetPrimaryCandidate(candidates, candidateThreshold);
            if (primary != null)
            {
                claim.primaryNodeId = primary.nodeId;
                claim.primaryNodeType = primary.nodeType;
            }

            claim.intentType = DetectIntent(claim);
            return claim;
        }

        private static NodeCandidate GetPrimaryCandidate(List<NodeCandidate> candidates, float threshold)
        {
            if (candidates == null || candidates.Count == 0)
                return null;

            var top = candidates[0];    //　リストの最初の要素が最もスコアが高い（NodeResolver.ResolveCandidatesでソート済み）
            if (top.matchScore < threshold)
                return null;

            return top;
        }

        private static InputIntentType DetectIntent(Claim claim)
        {
            bool hasNode = !string.IsNullOrEmpty(claim.primaryNodeId);

            if (!hasNode)
                return InputIntentType.SmallTalk;

            if (claim.hasInferenceConnector || claim.conclusionStrength != ConclusionStrength.None)
                return InputIntentType.PursueIssue;

            if (claim.hasQuestionForm)
            {
                if (claim.primaryNodeType == NodeType.Info)
                    return InputIntentType.CollectInfo;

                if (claim.primaryNodeType == NodeType.Issue)
                    return InputIntentType.MentionIssue;
            }

            if (claim.primaryNodeType == NodeType.Info)
                return InputIntentType.CollectInfo;

            return InputIntentType.MentionIssue;
        }

        private static ConclusionStrength DetectConclusionStrength(string clause)
        {
            if (ContainsAny(clause, ConfirmedMarkers))
                return ConclusionStrength.Confirmed;

            if (ContainsAny(clause, LikelyMarkers))
                return ConclusionStrength.Likely;

            if (ContainsAny(clause, PossibilityMarkers))
                return ConclusionStrength.Possibility;

            return ConclusionStrength.None;
        }

        private static bool ContainsAny(string text, string[] patterns)
        {
            foreach (var pattern in patterns)
            {
                if (text.Contains(pattern))
                    return true;
            }
            return false;
        }

        private static void CollectMentionedNodes(ParsedInput parsed, Claim claim)
        {
            if (claim.primaryNodeType == NodeType.Info &&
                System.Enum.TryParse(claim.primaryNodeId, out InfoNodeId infoId))
            {
                if (!parsed.mentionedInfoNodeIds.Contains(infoId))
                    parsed.mentionedInfoNodeIds.Add(infoId);
            }

            if (claim.primaryNodeType == NodeType.Issue &&
                System.Enum.TryParse(claim.primaryNodeId, out IssueNodeId issueId))
            {
                if (!parsed.mentionedIssueNodeIds.Contains(issueId))
                    parsed.mentionedIssueNodeIds.Add(issueId);
            }
        }

        private static InputIntentType SummarizeIntent(List<Claim> claims)
        {
            bool hasPursue = false;
            bool hasMention = false;
            bool hasCollect = false;

            foreach (var claim in claims)
            {
                switch (claim.intentType)
                {
                    case InputIntentType.PursueIssue:
                        hasPursue = true;
                        break;
                    case InputIntentType.MentionIssue:
                        hasMention = true;
                        break;
                    case InputIntentType.CollectInfo:
                        hasCollect = true;
                        break;
                }
            }

            if (hasPursue) return InputIntentType.PursueIssue;
            if (hasMention) return InputIntentType.MentionIssue;
            if (hasCollect) return InputIntentType.CollectInfo;
            return InputIntentType.SmallTalk;
        }
    }
}