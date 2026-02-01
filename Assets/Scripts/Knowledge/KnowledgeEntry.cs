using System;
using UnityEngine;

namespace ProjectSingularity.Dialogues.Knowledge
{
    [Serializable]
    public class KnowledgeEntry
    {
        public KnowledgeId id;

        [TextArea(2, 6)]
        public string content;     // LLMに渡す「事実テキスト」

        [Range(0, 100)]
        public int minTrust = 0;   // このtrust以上で開示

        [TextArea(2, 4)]
        public string dossierText; // 調書に載せる情報の見出し/要約/時間

        [TextArea(3, 12)]
        public string dossierBody; // 調書に載せる情報の本文

        public DossierPlacement placement; // 調書の配置

        public BackgroundTopic backgroundTopic;  // 調書のトピック

        public bool requirePhase1Plus = false; // Phase1以降で開示
        // public bool requirePhase2Plus = false; // Phase2以降で開示

    }
}
