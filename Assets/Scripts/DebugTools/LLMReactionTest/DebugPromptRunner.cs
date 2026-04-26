using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectSingularity.Dialogues.DebugTools
{
    public class DebugPromptRunner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ChatUIController chatUI;
        [SerializeField] private DialogueDirector director; 
        // ここは現行の LLM 呼び出し元に差し替え
        // 例: LLMCharacter, DialogueDirector など

        [Header("Debug Input")]
        [TextArea(8, 20)]
        [SerializeField] private string debugPrompt;

        [TextArea(2, 6)]
        [SerializeField] private string fakePlayerText = "……";

        [SerializeField] private bool showPlayerBubble = false;
        [SerializeField] private bool runOnStart = false;

        [Header("Optional UI Button")]
        [SerializeField] private Button runButton;

        [Header("State")]
        [SerializeField] private bool isBusy = false;

        private void Awake()
        {
            if (runButton != null)
            {
                runButton.onClick.AddListener(RunFromUIButton);
            }
        }

        private void Start()
        {
            if (runOnStart)
            {
                RunDebugPrompt();
            }
        }

        [ContextMenu("Run Debug Prompt")]
        public void RunDebugPrompt()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DebugPromptRunner] Playモードで実行してください。");
                return;
            }

            if (isBusy)
            {
                Debug.LogWarning("[DebugPromptRunner] 実行中です。");
                return;
            }

            if (chatUI == null)
            {
                Debug.LogError("[DebugPromptRunner] ChatUIController が未設定です。");
                return;
            }

            if (string.IsNullOrWhiteSpace(debugPrompt))
            {
                Debug.LogWarning("[DebugPromptRunner] debugPrompt が空です。");
                return;
            }

            StartCoroutine(RunDebugPromptRoutine());
        }

        public void RunFromUIButton()
        {
            RunDebugPrompt();
        }

        private IEnumerator RunDebugPromptRoutine()
        {
            isBusy = true;

            // 1. 必要ならプレイヤー吹き出し演出
            if (showPlayerBubble)
            {
                // 既存 ChatUIController に合わせて差し替える
                yield return chatUI.DebugPlayPlayerLine(fakePlayerText);
            }

            // 2. Waiting 表示
            yield return chatUI.DebugEnterWaiting();

            // 3. LLM 実行
            string llmResponse = null;
            bool completed = false;
            string errorMessage = null;

            yield return StartCoroutine(RequestLLM(
                debugPrompt,
                onSuccess: response =>
                {
                    llmResponse = response;
                    completed = true;
                },
                onError: error =>
                {
                    errorMessage = error;
                    completed = true;
                }));

            if (!completed)
            {
                errorMessage = "[DebugPromptRunner] LLM request did not complete.";
            }

            if (!string.IsNullOrEmpty(errorMessage))
            {
                llmResponse = $"[LLM ERROR]\n{errorMessage}";
            }

            // 4. SigureTyping → AwaitDismiss
            yield return chatUI.DebugPlaySigureLine(llmResponse);

            isBusy = false;
        }

        private IEnumerator RequestLLM(
            string prompt,
            System.Action<string> onSuccess,
            System.Action<string> onError)
        {   
            if (director == null)
            {
                onError?.Invoke("（エラー：DialogueDirector が未設定です）");
                yield break;
            }

            var task = director.RunRawPromptForDebug(prompt);

            while (!task.IsCompleted)
            {
                yield return null;
            }

            if (task.IsFaulted)
            {
                onError?.Invoke(task.Exception?.GetBaseException().Message ?? "Unknown LLM error");
                yield break;
            }

            var (npcText, rawResponse) = task.Result;

            if (!string.IsNullOrEmpty(rawResponse))
            {
                Debug.Log($"[DebugPromptRunner] Raw LLM response:\n{rawResponse}");
            }

            onSuccess?.Invoke(npcText);
        }
    }
}