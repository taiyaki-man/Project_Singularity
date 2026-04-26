using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public static class InputNormalizer
    {
        public static string Normalize(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return string.Empty;

            string text = rawText.Trim().ToLowerInvariant();

            // 連続空白を1つに
            text = Regex.Replace(text, @"\s+", " ");

            foreach (var kvp in VerbNormalizationMap)
            {
                text = text.Replace(kvp.Key, kvp.Value);
            }

            return text;
        }

        private static readonly Dictionary<string, string> VerbNormalizationMap = new()
        {
            // 「セツ」の呼称
            { "セツ", "君" },
            { "きみ", "君" },
            { "あなた", "君" },
            { "あんた", "君" },
            { "お前", "君" },
            { "貴様", "君" },
            // 主人側の呼称
            { "主人", "被害者" },
            { "被害者", "被害者" },
            { "社長", "被害者" },

            //　動詞の簡易統一
            { "出来た", "できた" },
            { "出来る", "できる" },
            { "出来ない", "できない" },
            { "分かった", "わかった" },
            { "分かる", "わかる" },
            { "分からない", "わからない" },
            // 必要に応じて追加
        };
    }
}