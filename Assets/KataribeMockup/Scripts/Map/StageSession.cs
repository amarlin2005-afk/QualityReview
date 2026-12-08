using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// リズムゲームのシーン（Performer）に1つ置く。
/// 曲が最後まで終わったら、クリア回数を1増やし、リザルトを重ねて出し、A でマップへ戻す。
/// ポーズからマップへ戻ったときは、クリア回数は増えない。
/// </summary>
public class StageSession : MonoBehaviour
{
    public RhythmGame rhythmGame;
    public ResultOverlayUI resultUI;
    [Tooltip("（使っていません）マップから来たときは、必ず「Aボタンを押してスタート」で待つ")]
    public bool skipIntroCard = true;
    [Tooltip("マップのシーン名（このシーンだけを直接再生したときの戻り先）")]
    public string fallbackMapScene = "Map";
    [Tooltip("リザルトが出てから、A を受け付けるまでの秒数（連打で飛ばないように）")]
    public float acceptDelay = 1.0f;

    bool showing;
    readonly InputGate gate = new InputGate();

    void Awake()
    {
        if (rhythmGame == null) rhythmGame = FindFirstObjectByType<RhythmGame>();
        if (rhythmGame == null) { Debug.LogWarning("[StageSession] RhythmGame が見つかりません"); return; }
        bool fromMap = GameProgress.InFlow || !string.IsNullOrEmpty(GameProgress.ReturnScene);
        if (fromMap) rhythmGame.showIntroCard = true;   // マップから来たら「Aボタンを押してスタート」で待つ
        rhythmGame.StageFinished += OnStageFinished;
    }

    void OnDestroy()
    {
        if (rhythmGame != null) rhythmGame.StageFinished -= OnStageFinished;
    }

    void OnStageFinished(StageResult r)
    {
        int count = ClearCountStore.Increment(GameProgress.CurrentStageId);   // 最後まで終えたときだけ
        if (count == 1) MapReturnState.JustClearedStageId = GameProgress.CurrentStageId;   // 初めてのクリア：マップで色づく
        if (resultUI != null) resultUI.Show(r, count);
        else Debug.LogWarning("[StageSession] Result UI が設定されていません（A でマップに戻れます）");
        showing = true;
        gate.Wait(acceptDelay);
    }

    void Update()
    {
        if (!showing) return;
        bool ready = gate.Ready;
        if (resultUI != null) resultUI.ShowReturnPrompt(ready);
        if (ready && MapInput.Confirm())
        {
            showing = false;
            string scene = !string.IsNullOrEmpty(GameProgress.ReturnScene) ? GameProgress.ReturnScene : fallbackMapScene;
            SceneManager.LoadScene(scene);
        }
    }
}
