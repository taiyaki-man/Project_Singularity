using System.Collections.Generic;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [CreateAssetMenu(menuName = "ProjectSingularity/InvestigationGraph/Info Node Database")]
    public class InfoNodeDatabaseSO : ScriptableObject
    {
        public List<InfoNodeEntry> entries = new();

        public bool TryGet(InfoNodeId id, out InfoNodeEntry entry)
        {
            entry = entries.Find(x => x != null && x.id == id);
            return entry != null;
        }
    }
}