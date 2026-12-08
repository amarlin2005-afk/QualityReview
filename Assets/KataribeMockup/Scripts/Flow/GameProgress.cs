using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>1ステージぶんの結果。ゲーム画面 → リザルト画面へ渡す。</summary>
[System.Serializable]
public class StageResult
{
    public int stageIndex;
    public string stageTitle;
    public bool conductor;
    public int perfect, good, miss, maxCombo;
    public float accuracy;          // 0〜100
    public string extraLine;        // 指揮者モードなどの追加の一行
    public int expGained, expBefore, expAfter;
}

/// <summary>
/// 遊んでいる間の進み具合（どこまで解放したか・経験値・直前の結果）。シーンをまたいで残る。
/// 展示用に、ResetAll で最初からやり直せる。
/// </summary>
public static class GameProgress
{
    public static GameSetup Setup;
    public static int CurrentStage = -1;
    public static int Unlocked = 1;     // 遊べるステージの数
    public static int Exp;
    public static StageResult LastResult;

    // マップから直接ステージを始めたとき（StageConfig を直接指定する）
    public static StageConfig Override;
    public static string CurrentStageId = "stage01";
    public static string ReturnScene;   // ポーズの「もどる」やリザルトのあとに戻るシーン

    // エディタの「再生」をやり直したときに、前回の値が残らないように
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Setup = null;
        ResetAll();
        ClearStageLaunch();
    }

    public static StageConfig Current =>
        Override != null ? Override :
        Setup != null && CurrentStage >= 0 && CurrentStage < Setup.stages.Count ? Setup.stages[CurrentStage] : null;

    /// <summary>マップの音楽の断片からステージを始める</summary>
    public static void StartStageFromMap(StageConfig cfg, string stageId, string returnScene)
    {
        Override = cfg;
        CurrentStageId = string.IsNullOrEmpty(stageId) ? "stage01" : stageId;
        ReturnScene = returnScene;
    }

    public static void ClearStageLaunch()
    {
        Override = null;
        ReturnScene = null;
    }

    /// <summary>メニューから始めた流れの中にいるか（ゲーム画面だけを直接再生したときは false）</summary>
    public static bool InFlow => Current != null;

    public static bool IsLastStage(int i) => Setup != null && i >= Setup.stages.Count - 1;

    public static void ResetAll()
    {
        CurrentStage = -1;
        Unlocked = 1;
        Exp = 0;
        LastResult = null;
    }

    public static void StartStage(int i)
    {
        if (Setup == null || i < 0 || i >= Setup.stages.Count) return;
        CurrentStage = i;
        var cfg = Setup.stages[i];
        SceneManager.LoadScene(cfg.mode == StageConfig.Mode.Conductor ? Setup.conductorScene : Setup.performerScene);
    }

    /// <summary>ステージを終えた：経験値を足し、次を解放して、リザルト画面へ</summary>
    public static void Finish(StageResult r)
    {
        r.stageIndex = CurrentStage;
        r.expGained = CalcExp(r);
        r.expBefore = Exp;
        Exp += r.expGained;
        r.expAfter = Exp;
        Unlocked = Mathf.Max(Unlocked, CurrentStage + 2);   // 失敗しても次へ進める
        LastResult = r;
        if (Setup != null) SceneManager.LoadScene(Setup.resultScene);
    }

    /// <summary>経験値の計算（ここを変えれば配分を調整できる）</summary>
    public static int CalcExp(StageResult r) => r.perfect * 10 + r.good * 5 + r.maxCombo * 2 + 100;

    public static void GoMenu()
    {
        if (!string.IsNullOrEmpty(ReturnScene)) SceneManager.LoadScene(ReturnScene);
        else if (Setup != null) SceneManager.LoadScene(Setup.menuScene);
    }

    public static int RankIndex(int exp)
    {
        if (Setup == null || Setup.rankExp == null || Setup.rankExp.Length == 0) return 0;
        int idx = 0;
        for (int i = 0; i < Setup.rankExp.Length; i++) if (exp >= Setup.rankExp[i]) idx = i;
        return idx;
    }

    public static string RankName(int idx) =>
        Setup != null && Setup.rankNames != null && idx < Setup.rankNames.Length ? Setup.rankNames[idx] : "";
}
