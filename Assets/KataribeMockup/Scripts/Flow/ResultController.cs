using UnityEngine;

/// <summary>
/// リザルト画面（Result シーン）。数字が順番に出て、マエストロランクの経験値がたまり、解放のことばが出る。
/// 最後のステージのあとは、完成曲が流れる。空の GameObject に付ける。
/// </summary>
public class ResultController : MonoBehaviour
{
    [Tooltip("このシーンだけを直接再生して確かめるとき用（ふだんは空でよい）")]
    public GameSetup testSetup;

    StageResult r;
    float t0;
    bool skipped;
    readonly MenuNav nav = new MenuNav();
    StemPlayer song;
    int shownRank;
    float rankUpAt = -10f;
    float shownExp;

    // 演出のタイミング（秒）
    const float LinesStart = 0.4f, LineGap = 0.3f;
    const float GaugeStart = 2.6f, GaugeDur = 1.8f;
    const float UnlockAt = 4.7f, PromptAt = 5.2f;

    float T => skipped ? 999f : Time.unscaledTime - t0;
    bool IsFinal => GameProgress.Setup != null && GameProgress.IsLastStage(r.stageIndex);
    StageConfig Cfg => GameProgress.Setup != null && r.stageIndex >= 0 && r.stageIndex < GameProgress.Setup.stages.Count
        ? GameProgress.Setup.stages[r.stageIndex] : null;

    void Start()
    {
        if (GameProgress.Setup == null && testSetup != null) GameProgress.Setup = testSetup;
        PaperCamera.Setup();
        r = GameProgress.LastResult ?? new StageResult
        {
            stageTitle = "（確認用）STAGE 1", perfect = 20, good = 6, miss = 3, maxCombo = 14, accuracy = 79.3f,
            expGained = 362, expBefore = 0, expAfter = 362
        };
        t0 = Time.unscaledTime;
        shownExp = r.expBefore;
        shownRank = GameProgress.RankIndex(r.expBefore);

        // 最後のステージのあとは、完成曲（全部のパート）を流す
        if (IsFinal && GameProgress.Setup.completedSong.Count > 0)
        {
            song = new StemPlayer(gameObject, GameProgress.Setup.completedSong, GameProgress.Setup.completedSongVolume);
            song.Play(0.5);
        }
    }

    void Update()
    {
        nav.Read();

        // 経験値のゲージ：はじめ速く、だんだんゆっくりたまる。ランクの境目を越えたら演出
        float k = Mathf.Clamp01((T - GaugeStart) / GaugeDur);
        k = 1f - (1f - k) * (1f - k);
        shownExp = Mathf.Lerp(r.expBefore, r.expAfter, k);
        int rank = GameProgress.RankIndex(Mathf.FloorToInt(shownExp));
        if (rank > shownRank)
        {
            shownRank = rank;
            rankUpAt = Time.unscaledTime;
        }

        if (nav.Confirm)
        {
            if (T < PromptAt) skipped = true;   // 演出を飛ばす
            else Next();
        }
        else if (nav.Back && T >= PromptAt && !IsFinal) GameProgress.GoMenu();
    }

    void Next()
    {
        if (song != null) song.Stop();
        if (GameProgress.Setup == null) { t0 = Time.unscaledTime; skipped = false; return; }
        if (IsFinal)
        {
            GameProgress.ResetAll();   // 展示：次の人のために、はじめから
            GameProgress.GoMenu();
        }
        else GameProgress.StartStage(r.stageIndex + 1);
    }

    void OnGUI()
    {
        MelomonyFonts.ApplyToGUI();   // 文字を EB Garamond ＋ しっぽり明朝に
        UIKit.Fill(UIKit.Full, UIKit.Paper);
        var ink = UIKit.Ink;

        UIKit.Label(UIKit.R(160, 60, 1600, 90), "RESULT", 34, UIKit.Sub, TextAnchor.MiddleLeft);
        UIKit.Label(UIKit.R(160, 120, 1600, 90), r.stageTitle, 52, ink, TextAnchor.MiddleLeft, true);

        // 数字が上から順番に出る
        var lines = new[]
        {
            ("Perfect", r.perfect.ToString()),
            ("Good", r.good.ToString()),
            ("Miss", r.miss.ToString()),
            ("最大コンボ", r.maxCombo.ToString()),
        };
        for (int i = 0; i < lines.Length; i++)
        {
            if (T < LinesStart + i * LineGap) break;
            float y = 250 + i * 70;
            UIKit.Label(UIKit.R(160, y, 400, 64), lines[i].Item1, 36, UIKit.Sub, TextAnchor.MiddleLeft);
            UIKit.Label(UIKit.R(560, y, 260, 64), lines[i].Item2, 40, ink, TextAnchor.MiddleRight, true);
        }
        if (!string.IsNullOrEmpty(r.extraLine) && T >= LinesStart + 4 * LineGap)
            UIKit.Label(UIKit.R(160, 530, 900, 60), r.extraLine, 28, UIKit.Sub, TextAnchor.MiddleLeft);

        if (T >= LinesStart + 5 * LineGap)
        {
            UIKit.Label(UIKit.R(1000, 250, 760, 50), "思い出せた割合", 32, UIKit.Sub, TextAnchor.MiddleLeft);
            UIKit.Label(UIKit.R(1000, 300, 760, 160), $"{r.accuracy:0.0}%", 120, UIKit.Gold, TextAnchor.MiddleLeft, true);
        }

        // マエストロランク
        if (T >= GaugeStart - 0.3f)
        {
            int exp = Mathf.FloorToInt(shownExp);
            int idx = GameProgress.RankIndex(exp);
            var s = GameProgress.Setup;
            int lo = s != null && s.rankExp.Length > idx ? s.rankExp[idx] : 0;
            int hi = s != null && s.rankExp.Length > idx + 1 ? s.rankExp[idx + 1] : lo;
            float frac = hi > lo ? Mathf.Clamp01((exp - lo) / (float)(hi - lo)) : 1f;

            UIKit.Label(UIKit.R(160, 620, 900, 60), "マエストロランク", 30, UIKit.Sub, TextAnchor.MiddleLeft);
            UIKit.Label(UIKit.R(160, 670, 900, 80), GameProgress.RankName(idx), 50, ink, TextAnchor.MiddleLeft, true);
            UIKit.Label(UIKit.R(1060, 680, 700, 60), $"+{r.expGained} EXP", 36, UIKit.Gold, TextAnchor.MiddleRight, true);
            UIKit.Fill(UIKit.R(160, 760, 1600, 26), new Color(ink.r, ink.g, ink.b, 0.12f));
            UIKit.Fill(UIKit.R(160, 760, 1600 * frac, 26), UIKit.Gold);
            UIKit.Label(UIKit.R(160, 790, 1600, 40),
                hi > lo ? $"次のランクまで あと {hi - exp}" : "最高ランク", 24, UIKit.Sub, TextAnchor.MiddleRight);

            float since = Time.unscaledTime - rankUpAt;
            if (since < 2.2f)
            {
                float a = since < 1.6f ? 1f : 1f - (since - 1.6f) / 0.6f;
                UIKit.Label(UIKit.R(560, 660, 800, 100), "ランクアップ！", 56, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a), TextAnchor.MiddleCenter, true);
            }
        }

        // 解放のことば
        if (T >= UnlockAt && Cfg != null && !string.IsNullOrEmpty(Cfg.unlockMessage))
            UIKit.Label(UIKit.R(0, 850, 1920, 80), Cfg.unlockMessage, 44, UIKit.Blue, TextAnchor.MiddleCenter, true);

        if (T >= PromptAt)
        {
            string next;
            if (GameProgress.Setup == null) next = "A：もう一度（確認用）";
            else if (IsFinal) next = "A：はじめから　　（完成した音楽が流れています）";
            else
            {
                var n = GameProgress.Setup.stages[r.stageIndex + 1];
                next = $"A：つぎへ（{(n != null ? n.stageTitle : "")}）　　B：メニュー";
            }
            float blink = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3f);
            UIKit.Label(UIKit.R(0, 960, 1920, 70), next, 34, new Color(ink.r, ink.g, ink.b, blink));
        }
    }
}
