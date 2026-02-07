using System.Text;
using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    public struct DecisiveDisclosureResult
    {
        public string promptBlock;
        public List<KnowledgeId> requestedIds;
        public List<KnowledgeId> disclosedIds;
        public List<KnowledgeId> withheldIds;
    }

    public static class DecisiveDisclosureGate
    {
        // リクエストされた「決定的な証言」の開示判定（QueryAnalyzer＋Trast、Phase、req.KnowledgID）と
        // プロンプトの組み立てを行う
        // 「決定的な証言」に関するプロンプトと要求、開示、秘匿知識リストを返す
        public static DecisiveDisclosureResult Build(
            string playerText,
            InvestigationStateSO state,
            DecisiveTestimonyDatabaseSO db)
        {
            var res = new DecisiveDisclosureResult
            {
                promptBlock = "",
                requestedIds = new List<KnowledgeId>(),
                disclosedIds = new List<KnowledgeId>(),
                withheldIds = new List<KnowledgeId>()
            };

            Debug.Log("[DecisiveDisclosureGate] Build v20260206");

            if (db == null || state == null) return res;

            var requested = DecisiveQueryAnalyzer.GuessRequested(playerText, db);
            res.requestedIds.AddRange(requested);
            if (requested.Count == 0) return res;

            var sb = new StringBuilder();

            if (requested.Count == 0)
            {
                res.promptBlock = "";
                return res;
            } 

            foreach (var id in requested)
            {
                // 
                if (!db.TryGet(id, out var entry) || entry == null)
                {
                    sb.AppendLine($"- {id}：（未開示：黙秘すること）");
                    res.withheldIds.Add(id);
                    continue;
                }


                // 既に開示済みなら常に開示扱い
                bool already = state.decisive != null && state.decisive.IsDisclosed(id);
                if (already)
                {
                    res.disclosedIds.Add(id);
                    sb.AppendLine($"- {id}：{entry.content}");
                    continue;
                }

                // 条件判定
                if (state.phase != entry.disclosePhase)
                {
                    res.withheldIds.Add(id);
                    sb.AppendLine($"- {id}：（未開示：黙秘すること）");
                    continue;
                }

                if (state.trust < entry.minTrust)
                {
                    res.withheldIds.Add(id);
                    sb.AppendLine($"- {id}：（未開示：黙秘すること）");
                    continue;
                }

                // 必須Knowledgeの開示状況判定
                if (entry.requiredKnowledgeIds != null && entry.requiredKnowledgeIds.Count > 0)
                {
                    bool ok = true;
                    foreach (var kid in entry.requiredKnowledgeIds)
                    {
                        if (state.discovery == null || !state.discovery.IsDiscovered(kid))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok)
                    {
                        res.withheldIds.Add(id);
                        sb.AppendLine($"- {id}：（未開示：黙秘すること）");
                        continue;
                    }
                }

                // 必要なら必須Decisiveも（最小では未使用でもOK）
                if (entry.requiredDecisiveIds != null && entry.requiredDecisiveIds.Count > 0)
                {
                    bool ok = true;
                    foreach (var did in entry.requiredDecisiveIds)
                    {
                        if (state.decisive == null || !state.decisive.IsDisclosed(did))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok)
                    {
                        res.withheldIds.Add(id);
                        sb.AppendLine($"- {id}：（未開示：黙秘すること）");
                        continue;
                    }
                }

                // 開示
                res.disclosedIds.Add(id);
                sb.AppendLine($"- {id}：{entry.content}");
            }

            res.promptBlock = sb.ToString().Trim();
            return res;
        }
    }
}
