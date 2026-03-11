using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectSingularity.Dialogues.UI
{
    public class DossierRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] LayoutElement layoutElement;   // Rowに付ける
        [SerializeField] float verticalPadding = 12f;

        [Header("Fixed height (optional)")]
        [SerializeField] bool useFixedHeight = true;
        [SerializeField] float fixedHeight = 64f;

        [Header("Unread badge ")]
        [SerializeField] GameObject unreadBadge; //未読時に表示する「!」アイコン

        // データを参照して表示更新
        public void Bind(string title, string body)
        {
            if (titleText != null) titleText.text = title ?? "";

            bool hasBody = !string.IsNullOrWhiteSpace(body);

            if (bodyText != null)
            {
                bodyText.gameObject.SetActive(hasBody);
                bodyText.text = hasBody ? body : "";
            }

            if (layoutElement != null && useFixedHeight)
            {
                layoutElement.minHeight = fixedHeight;
                layoutElement.preferredHeight = fixedHeight;
            }

            // if (unreadBadge != null) unreadBadge.SetActive(showUnread);

            // UpdatePreferredHeight();
        }

        //　Rowの高さをテキスト内容に合わせて更新
        void UpdatePreferredHeight()
        {
            if (layoutElement == null) return;

            float h = 0f;
            if (titleText != null) h = Mathf.Max(h, titleText.preferredHeight);
            if (bodyText != null && bodyText.gameObject.activeSelf)
                h = Mathf.Max(h, bodyText.preferredHeight);

            layoutElement.preferredHeight = h + verticalPadding;
        }
    }
}
