using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public static class NodeResolver
    {
        private const float AliasScore = 5f;
        private const float KeywordScore = 2f;
        private const float NegativeScore = -4f;

        public static List<NodeCandidate> ResolveCandidates(
            string clause,
            InfoNodeDatabaseSO infoDb,
            IssueNodeDatabaseSO issueDb)
        {
            var results = new List<NodeCandidate>();

            if (string.IsNullOrWhiteSpace(clause))
                return results;

            if (infoDb != null)
            {
                foreach (var entry in infoDb.entries)
                {
                    if (entry == null) continue;

                    var candidate = BuildInfoCandidate(clause, entry);
                    if (candidate != null)
                    {
                        results.Add(candidate);
                    }
                }
            }

            if (issueDb != null)
            {
                foreach (var entry in issueDb.entries)
                {
                    if (entry == null) continue;

                    var candidate = BuildIssueCandidate(clause, entry);
                    if (candidate != null)
                    {
                        results.Add(candidate);
                    }
                }
            }

            results.Sort((a, b) => b.matchScore.CompareTo(a.matchScore));
            return results;
        }

        private static NodeCandidate BuildInfoCandidate(string clause, InfoNodeEntry entry)
        {
            float score = 0f;
            var matchedAliases = new List<string>();
            var matchedKeywords = new List<string>();
            var matchedNegative = new List<string>();

            MatchText(clause, entry.aliases, ref score, AliasScore, matchedAliases);
            MatchText(clause, entry.keywords, ref score, KeywordScore, matchedKeywords);
            MatchText(clause, entry.negativeKeywords, ref score, NegativeScore, matchedNegative);

            if (score <= 0f) return null;

            return new NodeCandidate
            {
                nodeId = entry.id.ToString(),
                nodeType = NodeType.Info,
                matchScore = score,
                matchedAliases = matchedAliases,
                matchedKeywords = matchedKeywords,
                matchedNegativeKeywords = matchedNegative
            };
        }

        private static NodeCandidate BuildIssueCandidate(string clause, IssueNodeEntry entry)
        {
            float score = 0f;
            var matchedAliases = new List<string>();
            var matchedKeywords = new List<string>();
            var matchedNegative = new List<string>();

            MatchText(clause, entry.aliases, ref score, AliasScore, matchedAliases);
            MatchText(clause, entry.keywords, ref score, KeywordScore, matchedKeywords);
            MatchText(clause, entry.negativeKeywords, ref score, NegativeScore, matchedNegative);

            if (score <= 0f) return null;

            return new NodeCandidate
            {
                nodeId = entry.id.ToString(),
                nodeType = NodeType.Issue,
                matchScore = score,
                matchedAliases = matchedAliases,
                matchedKeywords = matchedKeywords,
                matchedNegativeKeywords = matchedNegative
            };
        }

        private static void MatchText(
            string clause,
            List<string> patterns,
            ref float score,
            float delta,
            List<string> matchedList)
        {
            if (patterns == null) return;

            foreach (var p in patterns)
            {
                if (string.IsNullOrWhiteSpace(p)) continue;

                var normalizedPattern = InputNormalizer.Normalize(p);
                if (clause.Contains(normalizedPattern))
                {
                    score += delta;
                    matchedList.Add(p);
                }
            }
        }
    }
}