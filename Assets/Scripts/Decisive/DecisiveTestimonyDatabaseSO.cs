using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    [CreateAssetMenu(
        menuName = "ProjectSingularity/Dialogue/Decisive Testimony Database",
        fileName = "DecisiveTestimonyDatabase")]
    public class DecisiveTestimonyDatabaseSO : ScriptableObject
    {
        public List<DecisiveTestimonyEntry> entries = new();

        // DecisiveTestimonyEntry型のDB（SO）に、該当IDのエントリがあるかどうか調べて取得。なければnull。
        public bool TryGet(KnowledgeId id, out DecisiveTestimonyEntry entry)
        {
            foreach (var e in entries)
            {
                if (e != null && e.id == id)
                {
                    entry = e;
                    return true;
                }
            }
            entry = null;
            return false;
        }
    }
}
