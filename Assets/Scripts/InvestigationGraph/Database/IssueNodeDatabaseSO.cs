using System.Collections.Generic;
using UnityEngine;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [CreateAssetMenu(menuName = "ProjectSingularity/InvestigationGraph/Issue Node Database")]
    public class IssueNodeDatabaseSO : ScriptableObject
    {
        public List<IssueNodeEntry> entries = new();

        public bool TryGet(IssueNodeId id, out IssueNodeEntry entry)
        {
            entry = entries.Find(x => x != null && x.id == id);
            return entry != null;
        }
    }
}