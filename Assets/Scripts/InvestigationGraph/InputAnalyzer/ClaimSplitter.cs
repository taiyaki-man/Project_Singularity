using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public static class ClaimSplitter
    {
        private static readonly string[] DirectSplitMarkers =
        {
            "ということは",
            "そうなると",
            "要するに",
            "つまり",
            "だから",
            "なので",
            "なら",
            "ゆえに"
        };

        private static readonly string[] ContrastMarkers =
        {
            "しかし",
            "でも",
            "だが",
            "なのに",
            "一方で",
            "ではなく"
        };

        public static List<string> SplitToClauses(string normalizedText)
        {
            var results = new List<string>();

            if (string.IsNullOrWhiteSpace(normalizedText))
                return results;

            string text = normalizedText.Trim();

            var roughParts = SplitByPunctuation(text);

            foreach (var part in roughParts)
            {
                if (string.IsNullOrWhiteSpace(part))
                    continue;

                SplitPartRecursively(part.Trim(), results);
            }

            return results;
        }

        private static List<string> SplitByPunctuation(string text)
        {
            text = text.Replace("。", "|");
            text = text.Replace("、", "|");

            var tokens = Regex.Split(text, @"\|+");
            var list = new List<string>();

            foreach (var token in tokens)
            {
                var t = token.Trim();
                if (!string.IsNullOrEmpty(t))
                    list.Add(t);
            }

            return list;
        }

        private static void SplitPartRecursively(string part, List<string> results)
        {
            if (string.IsNullOrWhiteSpace(part))
                return;

            // 語順逆転型はここで無理に分けない
            if (LooksLikeQuotedConclusionPattern(part))
            {
                results.Add(part);
                return;
            }

            if (TrySplitByDirectMarker(part, out var leftA, out var rightA))
            {
                SplitPartRecursively(leftA, results);
                SplitPartRecursively(rightA, results);
                return;
            }

            if (TrySplitByContrastMarker(part, out var leftB, out var rightB))
            {
                SplitPartRecursively(leftB, results);
                SplitPartRecursively(rightB, results);
                return;
            }

            results.Add(part);
        }

        private static bool TrySplitByDirectMarker(string text, out string leftClause, out string rightClause)
        {
            leftClause = null;
            rightClause = null;

            foreach (var marker in DirectSplitMarkers)
            {
                int index = text.IndexOf(marker);
                if (index <= 0) continue;

                string left = text.Substring(0, index).Trim();
                string right = text.Substring(index + marker.Length).Trim();

                if (left.Length < 2 || right.Length < 2)
                    continue;

                leftClause = left;
                rightClause = right;
                return true;
            }

            return false;
        }

        private static bool TrySplitByContrastMarker(string text, out string leftClause, out string rightClause)
        {
            leftClause = null;
            rightClause = null;

            foreach (var marker in ContrastMarkers)
            {
                int index = text.IndexOf(marker);
                if (index <= 0) continue;

                string left = text.Substring(0, index).Trim();
                string right = text.Substring(index + marker.Length).Trim();

                if (left.Length < 2 || right.Length < 2)
                    continue;

                leftClause = left;
                rightClause = right;
                return true;
            }

            return false;
        }

        private static bool LooksLikeQuotedConclusionPattern(string text)
        {
            // 例:
            // 「YだということをXは示している」
            // 「YということをXが意味している」
            if (!text.Contains("ということを"))
                return false;

            return text.Contains("示している")
                || text.Contains("意味する")
                || text.Contains("意味している")
                || text.Contains("裏付ける")
                || text.Contains("裏付けている")
                || text.Contains("証明する")
                || text.Contains("証明している");
        }
    }
}