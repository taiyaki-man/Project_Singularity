using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ProjectSingularity.Dialogues.Decisive;

namespace ProjectSingularity.Dialogues.UI
{
    public class DossierPanelController : MonoBehaviour
    {
        [Header("Director")]
        [SerializeField] private DialogueDirector director;

        [Header("UI")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject unreadBadge; // ボタン上の「!」

        [Header("Pages (Optional)")]
        [SerializeField] private GameObject pageSummary;
        [SerializeField] private GameObject pageTimeline;
        [SerializeField] private GameObject pageBackground;

        [Header("Summary Page (Row Prefab)")]
        [SerializeField] private DecisiveTestimonyDatabaseSO decisiveDb;
        [SerializeField] private Transform summaryRowsRoot; // ScrollView/Viewport/Content
        [SerializeField] private DossierRowView rowPrefab;
        [SerializeField] private string withheldText = "これについては黙秘している";

        [Header("Timeline/Background (temporary text)")]
        [SerializeField] private TMP_Text timelineText;
        [SerializeField] private TMP_Text backgroundText;

        private TMP_Text dossierText;

        private InvestigationStateSO investigationState;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            RefreshUnreadBadge();
            ShowPageSummary();
        }

        private void Start()
        {
            // IvestigationState(Runtime)取得:IDズレ防止のためStartで取得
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

                // 表示中ページの再描画
                ReadrawCurrentPage();
            }
        }

        public void ShowPageSummary()
        {
            SetActivePage(pageSummary);
            RedrawSummary(); 
        }

        public void ShowPageTimeline()
        {
            SetActivePage(pageTimeline);
            RedrawTimeline();
        }

        public void ShowPageBackground()
        {
            SetActivePage(pageBackground);
            RedrawBackground();
        }



        // 指定ページ以外を非表示にする
        private void SetActivePage(GameObject pageToShow)
        {
            if (pageSummary != null)
            {
                pageSummary.SetActive(pageToShow == pageSummary);
                Debug.Log("Called SetActivePage for Summary");
            }

            if (pageTimeline != null) 
            {
                pageTimeline.SetActive(pageToShow == pageTimeline);
                Debug.Log("Called SetActivePage for Timeline");
            }

            if (pageBackground != null)
            {
                pageBackground.SetActive(pageToShow == pageBackground);
                Debug.Log("Called SetActivePage for Background");
            }
        }

        private void ReadrawCurrentPage()
        {
            if (pageSummary != null && pageSummary.activeSelf) RedrawSummary();
        }

        private void RedrawSummary()
        {
            if (summaryRowsRoot == null || rowPrefab == null || decisiveDb == null) return;
            if (investigationState == null) return;

            // Contentの子のDossierRowViewを全削除（prefabで再生成するため）
            for (int i = summaryRowsRoot.childCount - 1; i >= 0; i--)
            {
                var child = summaryRowsRoot.GetChild(i);
                if (child.GetComponent<DossierRowView>() != null)
                {
                    Destroy(child.gameObject);
                }
            }
            
            foreach (var entry in decisiveDb.entries)
            {
                if (entry == null) continue;

                // 見出しを設定
                string title = string.IsNullOrWhiteSpace(entry.dossierText)
                    ? $"{entry.id.ToString()} dossierText missing"
                    : entry.dossierText;

                // 取得状態に応じて本文を設定
                string body = null;

                // 決定的証言の取得状態を確認して、本文を表示/伏せ字/非表示に切り替え
                if (investigationState.decisive != null && investigationState.decisive.IsDisclosed(entry.id))
                {
                    body = string.IsNullOrWhiteSpace(entry.dossierBody) ? "dossierBody missing": entry.dossierBody;
                }
                else if (investigationState.decisive != null && investigationState.decisive.IsWithheld(entry.id))
                {
                    body = withheldText;
                }

                var row = Instantiate(rowPrefab, summaryRowsRoot);
                row.Bind(title, body);
            }
        }

        private void RedrawTimeline()
        {
            if (timelineText == null || investigationState == null || investigationState.dossier == null) return;

            var sb = new StringBuilder();
            foreach (var item in investigationState.dossier.Timeline)
                sb.AppendLine($"- {item.text}");

            timelineText.text = sb.ToString();
        }

        private void RedrawBackground()
        {
            if (backgroundText == null || investigationState == null || investigationState.dossier == null) return;

            var sb = new StringBuilder();
            foreach (var item in investigationState.dossier.Background)
                sb.AppendLine($"- {item.text}");

            backgroundText.text = sb.ToString();
        }

        private void RefreshUnreadBadge()
        {
            if (unreadBadge == null || investigationState == null || investigationState.dossier == null) return;
            unreadBadge.SetActive(investigationState.dossier.HasUnreadUpdate);
        }

    }
}
