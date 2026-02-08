using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectSingularity.Dialogues.UI
{
    public class DossierPanelController : MonoBehaviour
    {
        [Header("Director")]
        [SerializeField] private DialogueDirector director;

        [Header("UI")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text dossierText;
        [SerializeField] private GameObject unreadBadge; // ボタン上の「!」

        private InvestigationStateSO investigationState;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            RefreshUnreadBadge();
        }

        private void Start()
        {
            if (director == null) director = FindObjectOfType<DialogueDirector>();
            investigationState = director != null ? director.RuntimeInvestigationState : null;
        }
        private void Update()
        {
            // 最小：毎フレーム更新（気になるならイベント化は後で）
            RefreshUnreadBadge();
        }

        public void TogglePanel()
        {
            if (panelRoot == null || investigationState == null || investigationState.dossier == null) return;

            bool next = !panelRoot.activeSelf;
            panelRoot.SetActive(next);

            if (next)
            {
                // 開いた瞬間に未読解除
                investigationState.dossier.MarkRead();
                RefreshUnreadBadge();

                // 一覧を描画
                Redraw();
            }
        }

        private void RefreshUnreadBadge()
        {
            if (unreadBadge == null || investigationState == null || investigationState.dossier == null) return;
            unreadBadge.SetActive(investigationState.dossier.HasUnreadUpdate);
        }

        private void Redraw()
        {
            if (dossierText == null) return;

            var sb = new StringBuilder();

            sb.AppendLine("【調書概要】");
            foreach (var item in investigationState.dossier.Decisive)
            {
                sb.AppendLine($"- {item.text}");             
                if (!string.IsNullOrWhiteSpace(item.body)) 
                sb.Append($"{item.body}");
            }
            sb.AppendLine();

            sb.AppendLine("【時系列調書】");
            foreach (var item in investigationState.dossier.Timeline)
            {
                sb.AppendLine($"- {item.text}");
                if (!string.IsNullOrWhiteSpace(item.body))
                sb.Append($"{item.body}");
            }
            sb.AppendLine();

            sb.AppendLine("【背景調書】");
            foreach (var item in investigationState.dossier.Background)
            {
                sb.AppendLine($"- {item.text}");
                if (!string.IsNullOrWhiteSpace(item.body))
                sb.Append($"{item.body}");
            }

            dossierText.text = sb.ToString();
        }
    }
}
