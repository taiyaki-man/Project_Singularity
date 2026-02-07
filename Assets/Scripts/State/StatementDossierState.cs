using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;
using ProjectSingularity.Dialogues.Decisive;

namespace ProjectSingularity.Dialogues
{
    public enum DossierPlacement { Timeline, Background, Both, Decisive }

    public enum BackgroundTopic 
    { 
        Person, 
        Company, 
        Japan, 
        ForeignCountry, 
        Other
    }

    [Serializable]
    public class DossierItem
    {
        public KnowledgeId id;
        public DossierPlacement placement;   // 実際に格納されている側（Timeline/Background）
        public BackgroundTopic topic;        // Background用
        public bool disclosed;
        public string text;                  // 表示テキスト（開示/黙秘で差し替え）
        public string body;                  // 任意（将来拡張用）
        public int firstSeenTurn;            // 任意（デバッグ用）
    }

    [Serializable]
    public class StatementDossierState
    {
        [SerializeField] private List<DossierItem> timeline = new();
        [SerializeField] private List<DossierItem> background = new();
        [SerializeField] private List<DossierItem> decisive = new();
        [SerializeField] private bool hasUnreadUpdate;

        public IReadOnlyList<DossierItem> Timeline => timeline;
        public IReadOnlyList<DossierItem> Background => background;
        public IReadOnlyList<DossierItem> Decisive => decisive;
        public bool HasUnreadUpdate => hasUnreadUpdate;

        public void MarkRead() => hasUnreadUpdate = false;

        /// <summary>
        /// StepBのDisclosure結果（disclosedIds / withheldIds）から調書を更新する。
        /// - 1:1対応：KnowledgeDBに存在するIDだけ載せる
        /// - 黙秘でも載せる（ヒント）
        /// - 後から開示されたら同じ行を更新する
        /// </summary>

        // -------------------------------
        // 通常知識の調書更新
        // -------------------------------
        public bool ApplyDisclosure(
            SigureKnowledgeDatabaseSO db,
            IReadOnlyList<KnowledgeId> disclosedIds,
            IReadOnlyList<KnowledgeId> withheldIds,
            int turnIndex = -1)
        {
            bool changed = false;

            if (db == null) return false;

            // まず黙秘（未開示）を反映
            if (withheldIds != null)
            {
                foreach (var id in withheldIds)
                {
                    if (!db.TryGet(id, out var entry) || entry == null) continue;
                    changed |= UpsertFromEntry(entry, disclosed: false, turnIndex);
                }
            }

            // 次に開示（開示は黙秘より強いので後から上書きされる）
            if (disclosedIds != null)
            {
                foreach (var id in disclosedIds)
                {
                    if (!db.TryGet(id, out var entry) || entry == null) continue;
                    changed |= UpsertFromEntry(entry, disclosed: true, turnIndex);
                }
            }

            if (changed) hasUnreadUpdate = true;
            return changed;
        }

        // KnowledgeEntryからDossierItemを追加・更新するヘルパー
        private bool UpsertFromEntry(KnowledgeEntry entry, bool disclosed, int turnIndex)
        {
            bool changed = false;

            // 表示テキスト生成（最小）
            string newText = disclosed
                ? entry.dossierText
                : $"【{entry.dossierText}：これについては黙秘している】";

            // ★本文（将来拡張用）：開示時のみ保持
            string newBody = null;
            if (disclosed)
            {
                newBody = string.IsNullOrWhiteSpace(entry.dossierBody) ? entry.content : entry.dossierBody;
            }
            
            // Timeline / Background / Both に応じて更新
            switch (entry.placement)
            {
                case DossierPlacement.Timeline:
                    changed |= UpsertList(timeline, entry.id, DossierPlacement.Timeline, BackgroundTopic.Other, disclosed, newText, newBody, turnIndex);
                    break;

                case DossierPlacement.Background:
                    changed |= UpsertList(background, entry.id, DossierPlacement.Background, entry.backgroundTopic, disclosed, newText, newBody, turnIndex);
                    break;

                case DossierPlacement.Both:
                    changed |= UpsertList(timeline, entry.id, DossierPlacement.Timeline, BackgroundTopic.Other, disclosed, newText, newBody, turnIndex);
                    changed |= UpsertList(background, entry.id, DossierPlacement.Background, entry.backgroundTopic, disclosed, newText, newBody, turnIndex);
                    break;
            }

            return changed;
        }

        // -------------------------------
        // 決定的証言の調書更新
        // -------------------------------
        public bool ApplyDecisiveDisclosure(
            DecisiveTestimonyDatabaseSO db,
            IReadOnlyList<KnowledgeId> disclosedIds,
            IReadOnlyList<KnowledgeId> withheldIds,
            int turnIndex = -1)
        {
            bool changed = false;
            if (db == null) return false;

            // 黙秘（未開示）
            if (withheldIds != null)
            {
                foreach (var id in withheldIds)
                {
                    if (!db.TryGet(id, out var entry) || entry == null) continue;
                    changed |= UpsertFromDecisiveEntry(entry, disclosed: false, turnIndex);
                }
            }

            // 開示（黙秘より強いので上書き）
            if (disclosedIds != null)
            {
                foreach (var id in disclosedIds)
                {
                    if (!db.TryGet(id, out var entry) || entry == null) continue;
                    changed |= UpsertFromDecisiveEntry(entry, disclosed: true, turnIndex);
                }
            }

            if (changed) hasUnreadUpdate = true;
            return changed;
        }

        private bool UpsertFromDecisiveEntry(DecisiveTestimonyEntry entry, bool disclosed, int turnIndex)
        {
            // 一覧用
            string newText = disclosed
                ? entry.dossierText
                : $"【{entry.dossierText}：これについては黙秘している】";

            // 本文（将来拡張用）：開示時のみ保持
            string newBody = null;
            if (disclosed)
                newBody = string.IsNullOrWhiteSpace(entry.dossierBody) ? entry.content : entry.dossierBody;

            bool changed = false;

            // 1) 調書概要（決定的証言）に必ず載せる（ここは section=Decisive で固定）
            changed |= UpsertList(decisive, entry.id, DossierPlacement.Decisive, BackgroundTopic.Other, disclosed, newText, newBody, turnIndex);

            // 2) entryの placement に応じて Timeline / Background にも載せる
            switch (entry.placement)
            {
                case DossierPlacement.Timeline:
                    changed |= UpsertList(timeline, entry.id, DossierPlacement.Timeline, BackgroundTopic.Other, disclosed, newText, newBody, turnIndex);
                    break;

                case DossierPlacement.Background:
                    changed |= UpsertList(background, entry.id, DossierPlacement.Background, entry.backgroundTopic, disclosed, newText, newBody, turnIndex);
                    break;

                case DossierPlacement.Both:
                    changed |= UpsertList(timeline, entry.id, DossierPlacement.Timeline, BackgroundTopic.Other, disclosed, newText, newBody, turnIndex);
                    changed |= UpsertList(background, entry.id, DossierPlacement.Background, entry.backgroundTopic, disclosed, newText, newBody, turnIndex);
                    break;
            }

            return changed;
        }

        // -------------------------------
        // 共通ヘルパー
        // -------------------------------
        // 指定リストにDossierItemを追加・更新するヘルパー
        //
        private bool UpsertList(
            List<DossierItem> list,
            KnowledgeId id,
            DossierPlacement placement,
            BackgroundTopic topic,
            bool disclosed,
            string text,
            string body,
            int turnIndex)
        {
            // 最小：線形探索（件数が小さい間は十分）
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item.id.Equals(id) && item.placement == placement)
                {
                    // 既にある：内容が変わる場合のみ更新
                    if (item.disclosed != disclosed || item.text != text || item.body != body)
                    {
                        item.disclosed = disclosed;
                        item.text = text;
                        item.body = body;
                        // firstSeenTurnは維持
                        list[i] = item;
                        return true;
                    }
                    return false;
                }
            }

            // 新規追加
            list.Add(new DossierItem
            {
                id = id,
                placement = placement,
                topic = topic,
                disclosed = disclosed,
                text = text,
                body = body,
                firstSeenTurn = turnIndex
            });
            return true;
        }

        public void ClearAll()
        {
            timeline.Clear();
            background.Clear();
            decisive.Clear();
            hasUnreadUpdate = false;
        }
    }
}
