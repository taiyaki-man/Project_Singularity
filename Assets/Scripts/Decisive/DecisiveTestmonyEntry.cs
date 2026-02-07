using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    [Serializable]
    public class DecisiveTestimonyEntry
    {
        public KnowledgeId id; // DT_... を想定

        [Header("Trigger (keyword)")]
        public List<string> keywords = new(); 

        public List<KeywordClause> keywordClauses = new();

        [Header("Disclosure Conditions")]
        public InvestigationPhase disclosePhase = InvestigationPhase.Phase0;
        [Range(0, 100)] public int minTrust = 0;

        // 「特定知識が開示されているか？」条件
        public List<KnowledgeId> requiredKnowledgeIds = new();

        // 将来拡張（必要なら）
        public List<KnowledgeId> requiredDecisiveIds = new();

        [Header("LLM Content (truth)")]
        [TextArea(2, 6)]
        public string content; // LLMに渡す“答えるべき事実”

        [Header("Dossier Text")]
        [TextArea(2, 6)]
        public string dossierText; // 調書に載せる要約

        [Header("Dossier Body")]
        [TextArea(3, 12)]
        public string dossierBody; // 調書に載せる本文

        public DossierPlacement placement = DossierPlacement.Timeline;
        public BackgroundTopic backgroundTopic = BackgroundTopic.Other;
    }

    [Serializable]
    public class KeywordClause
    {
        public List<string> anyOf = new(); // いずれかを含む
    }
}
