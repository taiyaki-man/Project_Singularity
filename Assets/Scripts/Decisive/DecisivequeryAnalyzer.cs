using System.Collections.Generic;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    public static class DecisiveQueryAnalyzer
    {
        // DicisiveTestimonyDatabaseで指定されたキーワードがプレイヤーテキストに含まれているかどうかをチェックし、該当するDicisiveTestimonyを返す
        public static List<KnowledgeId> GuessRequested(string playerText, DecisiveTestimonyDatabaseSO db)
        {
            var result = new List<KnowledgeId>();
            if (db == null) return result;

            var t = (playerText ?? "").ToLowerInvariant();

            foreach (var e in db.entries)
            {
                if (e == null || e.keywords == null || e.keywords.Count == 0) continue;

                if (e.keywordClauses != null && e.keywordClauses.Count > 0)
                {
                    if (MatchesAllClauses(t, e.keywordClauses))
                    {
                        result.Add(e.id);
                    }
                    continue;
                        
                }

                bool hit = false;
                foreach (var kw in e.keywords)
                {
                    if (string.IsNullOrWhiteSpace(kw)) continue;
                    if (t.Contains(kw.ToLowerInvariant()))
                    {
                        hit = true;
                        break;
                    }
                }

                if (hit) result.Add(e.id);
            }

            return result;
        }

        private static bool MatchesAllClauses(string loweredText, List<KeywordClause> clauses)
        {
            foreach (var clause in clauses)
            {
                if (clause == null || clause.anyOf == null || clause.anyOf.Count == 0)
                    return false; // 空clauseがあるなら成立させない（設定ミス検出）

                if (!MatchesAny(loweredText, clause.anyOf))
                    return false; // 1つでも欠けたら不成立
            }
            return true;
        }

        private static bool MatchesAny(string loweredText, List<string> keywords)
        {
            foreach (var kw in keywords)
            {
                if (string.IsNullOrWhiteSpace(kw)) continue;
                if (loweredText.Contains(kw.ToLowerInvariant()))
                    return true;
            }
            return false;
        }
    }

}
