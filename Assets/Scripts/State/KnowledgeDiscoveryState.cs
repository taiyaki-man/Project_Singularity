using System;
using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues
{
    /// <summary>
    /// 「開示済みKnowledgeId」の保存・判定を担当。
    /// 保存：List（Unityシリアライズ向け）
    /// 実行時：HashSetキャッシュ（高速判定）
    /// </summary>
    [Serializable]
    public class KnowledgeDiscoveryState
    {
        [SerializeField] private List<KnowledgeId> discoveredIds = new();

        [NonSerialized] private HashSet<KnowledgeId> cache;
        [NonSerialized] private bool cacheDirty = true;

        // キャッシュが古ければ再構築
        private void EnsureCache()
        {
            if (cache != null && !cacheDirty) return;
            cache = new HashSet<KnowledgeId>(discoveredIds);
            cacheDirty = false;
        }

        // 指定IDが開示済みかどうか
        public bool IsDiscovered(KnowledgeId id)
        {
            EnsureCache();
            return cache.Contains(id);
        }

        /// <summary>
        /// 新規追加できたら true、既にあれば false
        /// </summary>
        public bool MarkDiscovered(KnowledgeId id)
        {
            EnsureCache();
            if (!cache.Add(id)) return false;

            discoveredIds.Add(id);
            return true;
        }

        public IReadOnlyList<KnowledgeId> GetAll() => discoveredIds;

        /// <summary>
        /// Listを外部から差し替えた時用（ロード後など）
        /// </summary>
        public void MarkCacheDirty() => cacheDirty = true;
    }
}
