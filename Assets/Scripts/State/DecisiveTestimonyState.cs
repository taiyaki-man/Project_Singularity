using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    [Serializable]
    public class DecisiveTestimonyState
    {
        [SerializeField] private List<KnowledgeId> disclosed = new();
        [SerializeField] private List<KnowledgeId> withheld = new();

        [NonSerialized] private HashSet<KnowledgeId> disclosedSet;
        [NonSerialized] private HashSet<KnowledgeId> withheldSet;

        private void EnsureCache()
        {
            disclosedSet ??= new HashSet<KnowledgeId>(disclosed);
            withheldSet ??= new HashSet<KnowledgeId>(withheld);
        }

        public bool IsDisclosed(KnowledgeId id)
        {
            EnsureCache();
            return disclosedSet.Contains(id);
        }

        public bool IsWithheld(KnowledgeId id)
        {
            EnsureCache();
            return withheldSet.Contains(id);
        }

        public bool MarkDisclosed(KnowledgeId id)
        {
            EnsureCache();
            if (disclosedSet.Add(id))
            {
                disclosed.Add(id);
                // 一度開示したら黙秘扱いを解除（最小）
                if (withheldSet.Remove(id))
                    withheld.Remove(id);
                return true;
            }
            return false;
        }

        public bool MarkWithheld(KnowledgeId id)
        {
            EnsureCache();
            if (IsDisclosed(id)) return false; // 開示済みなら黙秘にはしない
            if (withheldSet.Add(id))
            {
                withheld.Add(id);
                return true;
            }
            return false;
        }

        public IReadOnlyList<KnowledgeId> Disclosed => disclosed;
        public IReadOnlyList<KnowledgeId> Withheld => withheld;

        public void Clear()
        {
            disclosed.Clear();
            withheld.Clear();
            disclosedSet = null;
            withheldSet = null;
        }
    }
}