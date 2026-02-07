using System.Collections.Generic;
using UnityEngine;
using ProjectSingularity.Dialogues.Knowledge;

namespace ProjectSingularity.Dialogues.Decisive
{
    [CreateAssetMenu(
        menuName = "ProjectSingularity/Dialogue/Decisive Phase Rule Set",
        fileName = "DecisivePhaseRuleSet")]
    public class DecisivePhaseRuleSetSO : ScriptableObject
    {
        [Header("Required decisive IDs for each phase")]
        public List<KnowledgeId> phase1Required = new();
        public List<KnowledgeId> phase2Required = new();
        public List<KnowledgeId> phase3Required = new();

        public InvestigationPhase Evaluate(DecisiveTestimonyState state)
        {
            if (state == null) return InvestigationPhase.Phase0;

            if (IsAllDisclosed(state, phase3Required)) return InvestigationPhase.Phase3;
            if (IsAllDisclosed(state, phase2Required)) return InvestigationPhase.Phase2;
            if (IsAllDisclosed(state, phase1Required)) return InvestigationPhase.Phase1;

            return InvestigationPhase.Phase0;
        }

        private static bool IsAllDisclosed(DecisiveTestimonyState state, List<KnowledgeId> required)
        {
            if (required == null || required.Count == 0) return false;

            foreach (var id in required)
            {
                if (!state.IsDisclosed(id))
                    return false;
            }
            return true;
        }
    }
}
