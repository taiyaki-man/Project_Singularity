using System;
using System.Collections.Generic;

namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    [Serializable]
    public class InfoNodeState
    {
        public List<InfoNodeId> openedInfoIds = new();

        public bool IsOpened(InfoNodeId id)
        {
            return openedInfoIds.Contains(id);
        }

        public void Open(InfoNodeId id)
        {
            if (!openedInfoIds.Contains(id))
            {
                openedInfoIds.Add(id);
            }
        }
    }
}