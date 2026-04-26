using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using LLMUnity;
using ProjectSingularity.Dialogues;

public class ChatUIController : MonoBehaviour
{
    private enum UiState
    {
        Connecting,
        Input,              // 1. プレイヤーが入力待ち
        PlayerTyping,       // 2. プレイヤー発言演出
        Waiting,            // 3. シグレ(LLM)の返答待ち
        SigureTyping,        // 4. シグレの返答演出
        AwaitDismiss       // 5. シグレの返答完了後、プレイヤーが次の入力をするまで待機
    }
    [Header("UI References")]

    [Header("Core References")]
    [SerializeField] private DialogueDirector director;

    [Header("Input UI (Stage1)")]
    [SerializeField] private GameObject inputRoot; // 入力UI全体
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;

    [Header("Bubble UI (Stage2-4)")]
    [SerializeField] private GameObject playerBubbleRoot;
    [SerializeField] private TMP_Text playerBubbleText;

    [SerializeField] private GameObject sigureBubbleRoot;
    [SerializeField] private TMP_Text sigureBubbleText;

    [Header("Screen Click Catcher (Full Screen Transparent Button)")]
    [SerializeField] private Button screenButton;          // onClick -> OnClickScreen()
    [SerializeField] private GameObject clickHintRoot;     // optional

    [Header("Typewriter Speeds (chars/sec)")]
    [SerializeField] private float playerCharsPerSec = 40f;
    [SerializeField] private float sigureCharsPerSec = 28f;

    [Header("Thinking (Stage 3)")]
    [SerializeField] private float thinkingDotInterval = 0.35f;
    [SerializeField] private float minThinkingSeconds = 0.15f; // “考えてる感”を最低限出す
    [SerializeField] private string thinkingDot = "…";

    [Header("Chat Log (Optional)")]
    [SerializeField] private TextMeshProUGUI chatLog;

    [Header("Typing SFX")]
    [SerializeField] private AudioSource playerTypeSource;
    [SerializeField] private AudioClip playerTypeClip;

    [SerializeField] private AudioSource sigureTypeSource;
    [SerializeField] private AudioClip sigureTypeClip;

    [SerializeField, Min(0f)] private float typeSfxMinInterval = 0.04f;
    [SerializeField] private bool typeSfxRandomPitch = true;
    [SerializeField] private Vector2 typeSfxPitchRange = new Vector2(0.95f, 1.05f);

    [Header("Sigure Mouth (Talking Animation)")]
    [SerializeField] private Animator sigureMouthAnimator;
    [SerializeField] private string sigureIsTalkingParam = "IsTalking";


    private UiState _state = UiState.Connecting;
    private bool _isBusy = false;

    // typewriter / waiting
    private bool _skipRequested = false;
    private Coroutine _typingCo;
    private Coroutine _thinkingCo;

    // SFX管理
    private float _nextTypeSfxTime = 0f;

    // LLM task cache
    private Task<DialogueTurn> _llmTask;
    private DialogueTurn _cachedTurn;
    private bool _responseReady = false;

    // Debug prompt runner から任意の返答文字列を直接流し込むための一時バッファ
    private string _debugInjectedNpcText;
    private bool _hasDebugInjectedNpcText = false;

    private void Awake()
    {
         // 安全側：未設定ならnullでも落ちないように
        if (clickHintRoot != null) clickHintRoot.SetActive(false);
        if (screenButton != null) screenButton.gameObject.SetActive(false);
    }

    private async void Start()
    {
        AppendSystemLine("シグレとの接続を開始しています…");
        // モデルの準備が終わるのを待つ
        await LLM.WaitUntilModelSetup();

        AppendSystemLine("シグレとの接続が完了しました。尋問を開始して下さい。");

        EnterInput();
    }

    // ボタンから呼ぶ用
    public async void OnClickSend()
    {
        // 既に処理中の場合は何もしない
        if (_isBusy) return;

        string message = inputField != null ? inputField.text : "";
        if (string.IsNullOrWhiteSpace(message)) return;

        // 入力欄をクリア
        inputField.text = "";
        inputField.ActivateInputField();

        BeginTurn(message);
    
        // 以降は別処理で行う予定
        // _isBusy = true;

        // try
        // {// 入力フィールドのテキストを取得
        // string message = inputField.text;

        // //　入力欄をクリア
        // inputField.text = "";

        // // 入力欄をアクティブにする
        // inputField.ActivateInputField();
        
        // // 入力が空の場合は何もしない
        // if (string.IsNullOrWhiteSpace(message)) return;

        // // プレイヤー文のログを表示
        // AppendPlayerLine(message);

        // //Directorにプレイヤー文を投げる
        // DialogueTurn turn = await director.ProcessPlayerUtterance(message);

        // // NPC文のログを表示
        // AppendNpcLine(turn.npcText);

        // }
        // finally
        // {
        //     _isBusy = false;
        // }
    }

    // 透明の全画面ボタンから呼ぶ（OnClick）
    public void OnClickScreen()
    {
        if (_state == UiState.PlayerTyping || _state == UiState.SigureTyping)
        {
            _skipRequested = true; // 全文表示スキップ
            return;
        }

        if (_state == UiState.AwaitDismiss)
        {
            // 1へ戻る
            EnterInput();
            return;
        }

        // Waiting 等は無視（仕様通り）
    }

    private void BeginTurn(string rawPlayerText)
    {
        _isBusy = true;
        _skipRequested = false;
        _responseReady = false;
        _cachedTurn = null;

        string playerText = EscapeRichText(rawPlayerText);

        AppendPlayerLine(playerText);

        // 2) プレイヤー吹き出しのタイプライター
        EnterPlayerTyping(playerText);

        // LLM呼び出しは並行で開始（2の間に返ってくる場合もある）
        _llmTask = RunLlmAsync(rawPlayerText);
    }

    private void EnterInput()
    {
        StopAllUiCoroutines();

        _state = UiState.Input;
        _isBusy = false;

        SetActiveSafe(inputRoot, true);
        SetActiveSafe(playerBubbleRoot, false);
        SetActiveSafe(sigureBubbleRoot, false);
        SetActiveSafe(clickHintRoot, false);

        if (sendButton != null) sendButton.interactable = true;
        if (inputField != null)
        {
            inputField.interactable = true;
            inputField.ActivateInputField();
        }

        if (screenButton != null) screenButton.gameObject.SetActive(false);
    }

    private async Task<DialogueTurn> RunLlmAsync(string rawPlayerText)
    {
        try
        {
            DialogueTurn turn = await director.ProcessPlayerUtterance(rawPlayerText);
            _cachedTurn = turn;
            _responseReady = true;

            // 既に Waiting に入っていたら、すぐ 4 へ移行できる
            TryStartSigureTypingIfReady();
            return turn;
        }
        catch (Exception e)
        {
            _cachedTurn = null;
            _responseReady = true;

            AppendSystemLine($"エラー: {e.Message}");
            TryStartSigureTypingIfReady();
            return null;
        }
    }

    private void TryStartSigureTypingIfReady()
    {
        if (_state != UiState.Waiting) return;
        if (!_responseReady) return;

        // 最低限の「考え中」表示時間を満たしてから 4 へ
        // ※ Waiting 入場時刻を使う方式もあるが、簡易にコルーチン内で制御する
        // ここでは Thinking コルーチン側で minThinkingSeconds を担保している想定
    }

    private void EnterConnecting()
    {
        _state = UiState.Connecting;

        SetActiveSafe(inputRoot, false);
        SetActiveSafe(playerBubbleRoot, false);
        SetActiveSafe(sigureBubbleRoot, true); // 接続中は中央に出してもOK
        SetActiveSafe(clickHintRoot, false);

        if (sendButton != null) sendButton.interactable = false;
        if (inputField != null) inputField.interactable = false;

        if (screenButton != null) screenButton.gameObject.SetActive(false);

        if (sigureBubbleText != null)
        {
            sigureBubbleText.text = "…";
            sigureBubbleText.maxVisibleCharacters = int.MaxValue;
        }
    }

    private void EnterPlayerTyping(string playerText)
    {
        StopAllUiCoroutines();

        _state = UiState.PlayerTyping;

        SetActiveSafe(inputRoot, false);
        SetActiveSafe(playerBubbleRoot, true);
        SetActiveSafe(sigureBubbleRoot, false);
        SetActiveSafe(clickHintRoot, false);

        if (screenButton != null) screenButton.gameObject.SetActive(true);

        _typingCo = StartCoroutine(Typewriter(playerBubbleText, playerText, playerCharsPerSec, onDone: () =>
        {
            // 2が終わったら自動で 3 へ
            EnterWaiting();
        }));
    }

    private void EnterWaiting()
    {
        StopTypingOnly();

        _state = UiState.Waiting;

        SetActiveSafe(playerBubbleRoot, true);
        SetActiveSafe(sigureBubbleRoot, true);
        SetActiveSafe(clickHintRoot, false);
        if (screenButton != null) screenButton.gameObject.SetActive(true);

        _thinkingCo = StartCoroutine(ThinkingAndThenStartAnswer());

        // もし既に返答が来てたら、ThinkingAndThenStartAnswer が minThinkingSeconds 後に拾う
    }

    private IEnumerator ThinkingAndThenStartAnswer()
    {
        float t0 = Time.unscaledTime;       //　この関数が呼ばれた時点を記録(絶対時間)

        int phase = 1;
        while (!_responseReady)
        {
            SetThinkingText(phase);         // 思考中の点の数を変える
            phase = (phase % 3) + 1;
            yield return new WaitForSecondsRealtime(thinkingDotInterval);
        }

        // 返答が来ていても、最低時間は待つ
        float dt = Time.unscaledTime - t0;
        if (dt < minThinkingSeconds)
            yield return new WaitForSecondsRealtime(minThinkingSeconds - dt);

        // 4へ
        EnterSigureTyping();
    }

    private void EnterSigureTyping()
    {
        StopAllUiCoroutines();

        _state = UiState.SigureTyping;
        _skipRequested = false;

        SetActiveSafe(playerBubbleRoot, true);
        SetActiveSafe(sigureBubbleRoot, true);
        SetActiveSafe(clickHintRoot, false);
        if (screenButton != null) screenButton.gameObject.SetActive(true);

        string npcText = "……";

        // DebugPromptRunner から直接注入された文を最優先で使う
        if (_hasDebugInjectedNpcText)
        {
            npcText = EscapeRichText(_debugInjectedNpcText ?? "");
            AppendNpcLine(npcText);

            _debugInjectedNpcText = null;
            _hasDebugInjectedNpcText = false;
        }
        else if (_cachedTurn != null)
        {
            npcText = EscapeRichText(_cachedTurn.npcText ?? "");
            AppendNpcLine(npcText);
        }
        else
        {
            npcText = "……（応答に失敗しました）";
        }

        _typingCo = StartCoroutine(Typewriter(sigureBubbleText, npcText, sigureCharsPerSec, onDone: () =>
        {
            // 4が全文表示されたら、クリック待ち
            _state = UiState.AwaitDismiss;
            SetActiveSafe(clickHintRoot, true);
        }));
    }


   // 処理：
    private IEnumerator Typewriter(TMP_Text target, string fullText, float charsPerSec, Action onDone)
    {
        // targetがnullなら即完了扱い（安全側）
        if (target == null)
        {
            onDone?.Invoke();
            yield break;
        }

        bool isSigure = (target == sigureBubbleText);
        bool isPlayer = (target == playerBubbleText);

        // タイピング開始前に口パクON（シグレのみ）
        if (isSigure) SetSigureTalking(true);

        target.text = fullText;
        target.maxVisibleCharacters = 0;
        target.ForceMeshUpdate();           // 即座にメッシュを計算し直して確実にtextInfo.characterCountを計算する

        int total = target.textInfo.characterCount;
        
        if (total <= 0)
        // 文字がないなら即完了扱い
        {
            target.maxVisibleCharacters = int.MaxValue;
            if (isSigure) SetSigureTalking(false); // タイピング終了前に口パクOFF（シグレのみ）
            onDone?.Invoke();
            yield break;
        }
        // charsPerSecが0以下なら一気に表示して即完了扱い
        if (charsPerSec <= 0f)
        {
            target.maxVisibleCharacters = int.MaxValue;
            if (isSigure) SetSigureTalking(false); // タイピング終了前に口パクOFF（シグレのみ）
            onDone?.Invoke();
            yield break;
        }

        float secPerChar = 1f / charsPerSec;
        int visible = 0;

        while (visible < total)
        {
            if (_skipRequested) break;      // スキップ要求があればループを抜けて一気に表示する

            visible++;
            target.maxVisibleCharacters = visible;

            // タイピング音を鳴らす
            int idx = visible - 1; // 表示された文字のインデックス
            if (idx >= 0 && idx < target.textInfo.characterCount)
            {
                char c = target.textInfo.characterInfo[idx].character;
                if (isSigure) PlayTypeSfx(true, c);
                else if (isPlayer) PlayTypeSfx(false, c);
            }

            yield return new WaitForSecondsRealtime(secPerChar);        // 引数分の時間だけ待つ
        }

        target.maxVisibleCharacters = int.MaxValue;
        _skipRequested = false;

        // タイピング終了後に口パクOFF（シグレのみ）
        if (isSigure) SetSigureTalking(false);

        onDone?.Invoke();
    }

    private void SetThinkingText(int dotCount)
    {
        if (sigureBubbleText == null) return;

        string s = thinkingDot;
        if (dotCount == 2) s = thinkingDot + thinkingDot;
        if (dotCount == 3) s = thinkingDot + thinkingDot + thinkingDot;

        sigureBubbleText.text = s;
        sigureBubbleText.maxVisibleCharacters = int.MaxValue;
    }

    private void StopAllUiCoroutines()
    {
        StopTypingOnly();

        if (_thinkingCo != null)
        {
            StopCoroutine(_thinkingCo);
            _thinkingCo = null;
        }
    }

        private void StopTypingOnly()
    {
        if (_typingCo != null)
        {
            StopCoroutine(_typingCo);
            _typingCo = null;
        }
        _skipRequested = false;

        SetSigureTalking(false); // タイピング中断時は口パクも止める
    }

    private void SetActiveSafe(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }

    private void SetSigureTalking(bool on)
    {
        if (!sigureMouthAnimator) return;
        sigureMouthAnimator.SetBool(sigureIsTalkingParam, on);
    }

    private bool ShouldPlayTypeSfx(char c)
    {
        if (char.IsWhiteSpace(c)) return false;

        // 日本語の句読点・記号は鳴らさない（好みで調整）
        switch (c)
        {
            case '、':
            case '。':
            case '…':
            case '・':
            case '「':
            case '」':
            case '（':
            case '）':
            case '　': // 全角スペース
                return false;
        }

        // ASCIIの記号も抑制したいなら追加
        // if (char.IsPunctuation(c)) return false;

        return true;
    }

    private void PlayTypeSfx(bool isSigure, char c)
    {
        if (!ShouldPlayTypeSfx(c)) return;

        float now = Time.unscaledTime;
        if (now < _nextTypeSfxTime) return;
        _nextTypeSfxTime = now + typeSfxMinInterval;

        AudioSource src = isSigure ? sigureTypeSource : playerTypeSource;
        AudioClip clip = isSigure ? sigureTypeClip : playerTypeClip;

        if (!src || !clip) return;

        if (typeSfxRandomPitch)
            src.pitch = UnityEngine.Random.Range(typeSfxPitchRange.x, typeSfxPitchRange.y);

        src.PlayOneShot(clip);
    }

    // ====== Chat Log用 ======

    // プレイヤー文のログを表示
    private void AppendPlayerLine(string text)
    {
        AppendLine($"<color=#00ffcc>YOU:</color> {EscapeRichText(text)}");
    }

    // NPC文のログを表示
    private void AppendNpcLine(string text)
    {
        AppendLine($"<color=#ffcc00>Sigure:</color> {EscapeRichText(text)}");
    }

    // システム文のログを表示
    private void AppendSystemLine(string text)
    {
        AppendLine($"<color=#888888>SYSTEM:</color> {EscapeRichText(text)}");
    }

    // ログを表示
    private void AppendLine(string line)
    {
        if (chatLog == null) return;

        if (string.IsNullOrEmpty(chatLog.text))
        {
            chatLog.text = line;
        }
        else
        {
            chatLog.text += "\n" + line;
        }
    }

    // ユーザー入力中に < > とかがあると RichText として解釈されるので簡易エスケープ
    private string EscapeRichText(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }

    // ====== Debug用API ======
        public IEnumerator DebugEnterWaiting()
    {
        // 既存の Waiting 遷移処理を呼ぶ
        EnterWaiting();
        yield return null;
    }

    public IEnumerator DebugPlayPlayerLine(string text)
    {
        // 既存の PlayerTyping 演出を呼ぶ
        EnterPlayerTyping(text);
        yield return null;
    }

    public IEnumerator DebugPlaySigureLine(string text)
    {
        // Debug 用に返答テキストを直接注入してから既存の SigureTyping 演出を使う
        _debugInjectedNpcText = text;
        _hasDebugInjectedNpcText = true;
        EnterSigureTyping();
        yield return null;
    }
}

