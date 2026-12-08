using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// マップ画面の進行を一元管理する（Map → StagePopup → 読み込み中）。
/// 入力を読むのはこのスクリプトだけなので、複数の画面が同時に動くことはない。
/// </summary>
public class MapFlow : MonoBehaviour
{
    enum State { Map, Popup, Loading }

    [Header("参照")]
    public MapPlayer player;
    public MapCameraFollow cameraFollow;
    public StagePopupUI popup;
    [Tooltip("空ならシーン内の MusicFragment を自動で集める")]
    public MusicFragment[] fragments;

    [Header("画面の文字（任意）")]
    [Tooltip("クリア回数の表示")]
    public Text clearCountText;
    public string clearCountFormat = "STAGE 01　クリア回数　{0}";
    [Tooltip("クリア回数を表示するステージ")]
    public string clearCountStageId = "stage01";
    [Tooltip("断片に近づいたときの操作案内")]
    public Text promptText;
    [Tooltip("「A：しらべる」と下敷きの水彩をまとめた親。あれば、これごと出し入れする")]
    public GameObject promptRoot;
    public string promptLabel = "A：しらべる";
    [Tooltip("お知らせ（クリア回数を消したときなど）")]
    public Text toastText;

    [Header("シーン")]
    [Tooltip("リズムゲームのシーン名（Build Profiles の Scene List に入れること）")]
    public string rhythmScene = "Performer";

    [Header("展示用")]
    [Tooltip("View（Select）と Start を同時に何秒長押しするとクリア回数を消すか（キーボードは F12）")]
    public float resetHoldSeconds = 3f;

    State state = State.Map;
    MusicFragment focused, opened;
    readonly InputGate gate = new InputGate();
    readonly MenuNav nav = new MenuNav();
    float resetHeld, toastUntil;

    GameObject PromptObject => promptRoot != null ? promptRoot : promptText.gameObject;

    void Start()
    {
        if (fragments == null || fragments.Length == 0)
            fragments = FindObjectsByType<MusicFragment>(FindObjectsSortMode.None);

        // ステージから戻ってきたら、出発した場所に立たせる
        if (MapReturnState.HasPosition && player != null)
        {
            player.Teleport(MapReturnState.Position);
            if (cameraFollow != null) cameraFollow.SnapToTarget();
        }
        GameProgress.ClearStageLaunch();

        if (promptText != null) PromptObject.SetActive(false);
        if (toastText != null) toastText.gameObject.SetActive(false);
        if (player == null) Debug.LogWarning("[MapFlow] Player が設定されていません");
        if (popup == null) Debug.LogWarning("[MapFlow] Popup が設定されていません");
        gate.Wait(0.3f);   // 戻ってきた直後の押しっぱなしを無視
        RefreshClearCount();
    }

    void Update()
    {
        nav.Read();
        HandleResetHold();

        switch (state)
        {
            case State.Map: UpdateMap(); break;
            case State.Popup: UpdatePopup(); break;
            case State.Loading: if (player != null) player.SetMove(Vector2.zero); break;
        }

        if (toastText != null && toastText.gameObject.activeSelf && Time.unscaledTime > toastUntil)
            toastText.gameObject.SetActive(false);
    }

    void UpdateMap()
    {
        if (player != null) player.SetMove(MapInput.Move());

        // いちばん近い、範囲内の断片
        MusicFragment near = null;
        float best = float.MaxValue;
        if (player != null && fragments != null)
            foreach (var f in fragments)
            {
                if (f == null || !f.isActiveAndEnabled) continue;
                float d = Vector2.Distance(player.Position, f.transform.position);
                if (d <= f.interactRadius && d < best) { best = d; near = f; }
            }
        SetFocused(near);

        if (focused != null && gate.Ready && MapInput.Confirm()) OpenPopup(focused);
    }

    void UpdatePopup()
    {
        if (player != null) player.SetMove(Vector2.zero);   // ポップアップ中は動かない
        if (!gate.Ready) return;                            // 開いたときの A をそのまま使わない
        if (popup == null) { ClosePopup(); return; }

        if (nav.Move != 0) popup.Select(popup.Selected == 0 ? 1 : 0);
        if (MapInput.Back()) { ClosePopup(); return; }
        if (!MapInput.Confirm()) return;

        if (popup.Selected == 0 && !popup.Locked && opened != null && !opened.locked) Launch(opened);
        else ClosePopup();
    }

    void SetFocused(MusicFragment f)
    {
        if (f == focused) return;
        if (focused != null) focused.SetFocused(false);
        focused = f;
        if (focused != null) focused.SetFocused(true);
        if (promptText != null)
        {
            promptText.text = promptLabel;
            PromptObject.SetActive(focused != null);
        }
    }

    void OpenPopup(MusicFragment f)
    {
        opened = f;
        f.onInteract.Invoke();
        if (player != null) player.SetMove(Vector2.zero);
        if (promptText != null) PromptObject.SetActive(false);
        if (popup != null) popup.Open(f);
        state = State.Popup;
        gate.Wait();
    }

    void ClosePopup()
    {
        if (popup != null) popup.Close();
        opened = null;
        state = State.Map;
        gate.Wait();
        if (promptText != null) PromptObject.SetActive(focused != null);
    }

    void Launch(MusicFragment f)
    {
        if (f == null) { ClosePopup(); return; }
        if (f.stage == null)
            Debug.Log("[MapFlow] 音楽の断片の Stage が空なので、リズムゲームのシーン（RhythmGame）の設定のまま遊びます");
        if (player != null)
        {
            MapReturnState.HasPosition = true;
            MapReturnState.Position = player.Position;
        }
        GameProgress.StartStageFromMap(f.stage, f.stageId, SceneManager.GetActiveScene().name);
        state = State.Loading;
        SceneManager.LoadScene(rhythmScene);
    }

    void RefreshClearCount()
    {
        if (clearCountText != null)
            clearCountText.text = string.Format(clearCountFormat, ClearCountStore.Get(clearCountStageId));
    }

    void HandleResetHold()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        bool held = gp != null && gp.selectButton.isPressed && gp.startButton.isPressed;
        if (kb != null && kb.f12Key.wasPressedThisFrame) resetHeld = resetHoldSeconds;
        resetHeld = held ? resetHeld + Time.unscaledDeltaTime : (resetHeld >= resetHoldSeconds ? resetHeld : 0f);
        if (resetHeld >= resetHoldSeconds)
        {
            resetHeld = 0f;
            ClearCountStore.Reset(clearCountStageId);
            RefreshClearCount();
            if (toastText != null)
            {
                toastText.text = "クリア回数を消しました";
                toastText.gameObject.SetActive(true);
                toastUntil = Time.unscaledTime + 2f;
            }
        }
    }
}
