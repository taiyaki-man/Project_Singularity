using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public static class ParsedInputBuilder_df
    {
        private enum ReasoningPatternType
        {
            None,
            IfThen,
            TopicConclusion,
            QuotedConclusionBySupport
        }

        private static readonly string[] InferenceConnectors =
        {
            "ということは",
            "そうなると",
            "要するに",
            "つまり",
            "だから",
            "なので",
            "なら",
            "ゆえに",
            "示している",
            "意味する",
            "意味している",
            "裏付ける",
            "裏付けている",
            "証明する",
            "証明している"
        };

        private static readonly string[] PossibilityMarkers =
        {
            "かもしれない",
            "可能性がある",
            "ありうる",
            "否定できない",
            "考えられる"
        };

        private static readonly string[] LikelyMarkers =
        {
            "はずだ",
            "はず",
            "だろう",
            "のでは",
            "と言える",
            "と考えられる",
            "とみていい"
        };

        private static readonly string[] ConfirmedMarkers =
        {
            "に違いない",
            "しかない",
            "以外ありえない",
            "犯人だ",
            "殺した",
            "やった",
            "断定できる"
        };

        private static readonly string[] TopicConclusionPredicates =
        {
            "示している",
            "意味する",
            "意味している",
            "裏付ける",
            "裏付けている",
            "証明する",
            "証明している"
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
                var claim = BuildClaim(clause, infoDb, issueDb, candidateThreshold);
                parsed.claims.Add(claim);
                CollectMentionedNodes(parsed, claim);
            }

            parsed.inputTypeSummary = SummarizeIntent(parsed.claims);
            return parsed;
        }

        private static Claim BuildClaim(
            string clause,
            InfoNodeDatabaseSO infoDb,
            IssueNodeDatabaseSO issueDb,
            float candidateThreshold)
        {
            var claim = new Claim
            {
                rawText = clause,
                hasQuestionForm = clause.Contains("？") || clause.Contains("?") || clause.Contains("のか"),
                hasInferenceConnector = ContainsAny(clause, InferenceConnectors),
                conclusionStrength = DetectConclusionStrength(clause)
            };

            // まず全文候補を取る
            var allCandidates = NodeResolver.ResolveCandidates(clause, infoDb, issueDb);
            foreach (var candidate in allCandidates)
            {
                claim.candidateNodeIds.Add($"{candidate.nodeType}:{candidate.nodeId}");
            }

            // 特殊構文を解釈
            if (TryParseReasoningStructure(clause, out var supportText, out var conclusionText, out var patternType))
            {
                claim.supportText = supportText;
                claim.conclusionText = conclusionText;
                claim.reasoningPattern = patternType.ToString();

                // 更にsupportとconclusionのnode候補を取る
                var supportCandidates = NodeResolver.ResolveCandidates(supportText, infoDb, issueDb);
                var conclusionCandidates = NodeResolver.ResolveCandidates(conclusionText, infoDb, issueDb);

                // support は複数保持
                foreach (var supportCandidate in supportCandidates)
                {
                    if (supportCandidate.matchScore >= candidateThreshold)
                    {
                        string key = $"{supportCandidate.nodeType}:{supportCandidate.nodeId}";
                        if (!claim.supportNodeIds.Contains(key))
                            claim.supportNodeIds.Add(key);
                    }
                }

                // target は conclusion 側優先
                // 【改善案】精度を上げるためにInputIntentTypeを判定した後にtargetNodeIdsを取得するでもいいかも
                foreach (var conclusionCandidate in conclusionCandidates)
                {
                    if (conclusionCandidate.matchScore >= candidateThreshold)
                    {
                        string key = $"{conclusionCandidate.nodeType}:{conclusionCandidate.nodeId}";
                        if (!claim.targetNodeIds.Contains(key))
                            claim.targetNodeIds.Add(key);
                    }
                }

                // 現段階ではConclusion側を優先してPrimaryを取得
                var primary = GetPrimaryCandidate(conclusionCandidates, candidateThreshold)
                           ?? GetPrimaryCandidate(allCandidates, candidateThreshold);

                if (primary != null)
                {
                    claim.primaryNodeId = primary.nodeId;
                    claim.primaryNodeType = primary.nodeType;
                }

                claim.intentType = DetectIntent(claim);
                claim.conclusionStrength = DetectConclusionStrength(conclusionText);
                return claim;
            }

            // 通常処理
            var fallbackPrimary = GetPrimaryCandidate(allCandidates, candidateThreshold);
            if (fallbackPrimary != null)
            {
                claim.primaryNodeId = fallbackPrimary.nodeId;
                claim.primaryNodeType = fallbackPrimary.nodeType;
            }

            claim.reasoningPattern = ReasoningPatternType.None.ToString();
            claim.intentType = DetectIntent(claim);
            return claim;
        }

        private static bool TryParseReasoningStructure(
            string clause,
            out string supportText,
            out string conclusionText,
            out ReasoningPatternType patternType)
        {
            supportText = null;
            conclusionText = null;
            patternType = ReasoningPatternType.None;

            // 1. XならY / XだからY / XなのでY
            if (TrySplitByIfThen(clause, out supportText, out conclusionText))
            {
                patternType = ReasoningPatternType.IfThen;
                return true;
            }

            // 2. XはYを示している
            if (TrySplitByTopicConclusion(clause, out supportText, out conclusionText))
            {
                patternType = ReasoningPatternType.TopicConclusion;
                return true;
            }

            // 3. YということをXは示している
            if (TrySplitByQuotedConclusion(clause, out supportText, out conclusionText))
            {
                patternType = ReasoningPatternType.QuotedConclusionBySupport;
                return true;
            }

            return false;
        }

        private static bool TrySplitByIfThen(
            string clause,
            out string supportText,
            out string conclusionText)
        {
            supportText = null;
            conclusionText = null;

            string[] markers =
            {
                "ということは",
                "だから",
                "なので",
                "なら",
                "つまり"
            };

            foreach (var marker in markers)
            {
                int index = clause.IndexOf(marker);
                if (index <= 0) continue;

                string left = clause.Substring(0, index).Trim();
                string right = clause.Substring(index + marker.Length).Trim();

                if (left.Length < 2 || right.Length < 2)
                    continue;

                supportText = left;
                conclusionText = right;
                return true;
            }

            return false;
        }

        private static bool TrySplitByTopicConclusion(
            string clause,
            out string supportText,
            out string conclusionText)
        {
            supportText = null;
            conclusionText = null;

            foreach (var predicate in TopicConclusionPredicates)
            {
                int predicateIndex = clause.IndexOf(predicate);
                if (predicateIndex < 0) continue;

                int splitIndex = FindTopicParticleBeforePredicate(clause, predicateIndex);
                if (splitIndex <= 0) continue;

                string left = clause.Substring(0, splitIndex + 1).Trim();
                string right = clause.Substring(splitIndex + 1).Trim();

                if (left.Length < 2 || right.Length < 2)
                    continue;

                supportText = left;
                conclusionText = right;
                return true;
            }

            return false;
        }

        private static bool TrySplitByQuotedConclusion(
            string clause,
            out string supportText,
            out string conclusionText)
        {
            supportText = null;
            conclusionText = null;

            int quoteIndex = clause.IndexOf("ということを");
            if (quoteIndex <= 0)
                return false;

            foreach (var predicate in TopicConclusionPredicates)
            {
                int predicateIndex = clause.IndexOf(predicate);
                if (predicateIndex < 0 || predicateIndex <= quoteIndex)
                    continue;

                int topicIndex = FindTopicParticleBetween(clause, quoteIndex, predicateIndex);
                if (topicIndex <= quoteIndex)
                    continue;

                string conclusion = clause.Substring(0, quoteIndex).Trim();
                string support = clause.Substring(quoteIndex + "ということを".Length,
                    predicateIndex - (quoteIndex + "ということを".Length)).Trim();

                if (string.IsNullOrWhiteSpace(conclusion) || string.IsNullOrWhiteSpace(support))
                    continue;

                // support は「Xは」まで整形
                supportText = support;
                conclusionText = conclusion;
                return true;
            }

            return false;
        }

        private static int FindTopicParticleBeforePredicate(string text, int predicateIndex)
        {
            int lastHa = text.LastIndexOf("は", predicateIndex);
            int lastGa = text.LastIndexOf("が", predicateIndex);

            int splitIndex = -1;
            if (lastHa > 0) splitIndex = lastHa;
            if (lastGa > splitIndex) splitIndex = lastGa;

            return splitIndex < 1 ? -1 : splitIndex;
        }

        private static int FindTopicParticleBetween(string text, int startIndex, int endIndex)
        {
            int lastHa = text.LastIndexOf("は", endIndex);
            int lastGa = text.LastIndexOf("が", endIndex);

            int candidate = -1;

            if (lastHa > startIndex) candidate = lastHa;
            if (lastGa > candidate && lastGa > startIndex) candidate = lastGa;

            return candidate;
        }

        private static NodeCandidate GetPrimaryCandidate(List<NodeCandidate> candidates, float threshold)
        {
            if (candidates == null || candidates.Count == 0)
                return null;

            var top = candidates[0];
            if (top.matchScore < threshold)
                return null;

            return top;
        }

        private static InputIntentType DetectIntent(Claim claim)
        {
            bool hasNode = !string.IsNullOrEmpty(claim.primaryNodeId);

            if (!hasNode)
                return InputIntentType.SmallTalk;

            // support と target が取れているなら、かなり PursueIssue 寄り
            if (claim.supportNodeIds.Count > 0 || claim.targetNodeIds.Count > 0)
                return InputIntentType.PursueIssue;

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
            if (string.IsNullOrWhiteSpace(clause))
                return ConclusionStrength.None;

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