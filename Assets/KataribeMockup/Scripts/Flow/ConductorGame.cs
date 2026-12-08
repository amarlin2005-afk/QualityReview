using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 指揮者モード（Conductor シーン）。【1日目の仮】曲を流して、終わったら FINISH → リザルトへ進むだけ。
/// 3〜4日目に、スティック回転のテンポ判定と合図ノーツをここに入れる。
/// </summary>
public class ConductorGame : MonoBehaviour
{
    [Tooltip("このシーンだけを直接再生して確かめるとき用")]
    public GameSetup testSetup;
    public int testStage = 2;

    enum Phase { Intro, Playing, Finishing }
    Phase phase;
    readonly MenuNav nav = new MenuNav();
    StemPlayer stems;
    float finishAt;
    StageConfig cfg;

    void Start()
    {
        if (!GameProgress.InFlow && testSetup != null)
        {
            GameProgress.Setup = testSetup;
            GameProgress.CurrentStage = testStage;
        }
        cfg = GameProgress.Current;
        PaperCamera.Setup();
        phase = Phase.Intro;
    }

    void Update()
    {
        nav.Read();
        switch (phase)
        {
            case Phase.Intro:
                if (nav.Confirm) Begin();
                break;
            case Phase.Playing:
                // 仮：曲が終わるか、Start を押したら終わり
                if (nav.Pause || stems == null || stems.Count == 0 || stems.Time > stems.Length + 0.3) Finish();
                break;
            case Phase.Finishing:
                if (Time.unscaledTime >= finishAt) Report();
                break;
        }
    }

    void Begin()
    {
        var clips = new List<AudioClip>();
        if (cfg != null)
        {
            if (cfg.playerPart != null) clips.Add(cfg.playerPart);
            clips.AddRange(cfg.accompaniment);
        }
        stems = new StemPlayer(gameObject, clips, 0.9f);
        stems.Play(0.3);
        phase = Phase.Playing;
    }

    void Finish()
    {
        if (stems != null) stems.Stop();
        phase = Phase.Finishing;
        finishAt = Time.unscaledTime + 1.8f;
    }

    void Report()
    {
        var r = new StageResult
        {
            stageTitle = cfg != null ? cfg.stageTitle : "STAGE 3　指揮者編",
            conductor = true,
            accuracy = 0f,
            extraLine = "指揮者モードは準備中（仮の結果）"
        };
        if (GameProgress.InFlow) GameProgress.Finish(r);
        else phase = Phase.Intro;
    }

    void OnGUI()
    {
        MelomonyFonts.ApplyToGUI();   // 文字を EB Garamond ＋ しっぽり明朝に
        UIKit.Fill(UIKit.Full, UIKit.Paper);
        string title = cfg != null ? cfg.stageTitle : "STAGE 3　指揮者編";
        UIKit.Label(UIKit.R(60, 30, 1200, 60), title, 30, UIKit.Ink, TextAnchor.MiddleLeft);

        if (phase == Phase.Playing)
        {
            UIKit.Label(UIKit.R(0, 420, 1920, 120), "指揮者モード（準備中）", 64, UIKit.Ink, TextAnchor.MiddleCenter, true);
            UIKit.Label(UIKit.R(0, 560, 1920, 60), "曲が終わるとリザルトへ進みます（Start でとばす）", 30, UIKit.Sub);
        }

        if (phase == Phase.Intro)
        {
            UIKit.Card(1100, 520, out float x, out float y);
            UIKit.Label(UIKit.R(x + 60, y + 50, 980, 80), title, 48, UIKit.Ink, TextAnchor.MiddleLeft, true);
            string how = cfg != null && !string.IsNullOrEmpty(cfg.howToPlay) ? cfg.howToPlay : "左スティックを回して指揮をしよう";
            UIKit.Label(UIKit.R(x + 60, y + 150, 980, 240), how, 30, UIKit.Ink, TextAnchor.UpperLeft);
            UIKit.Label(UIKit.R(x, y + 420, 1100, 70), "A ではじめる", 36, UIKit.Blue, TextAnchor.MiddleCenter, true);
        }

        if (phase == Phase.Finishing) FinishBanner.Draw(Time.unscaledTime - (finishAt - 1.8f));
    }
}

/// <summary>「FINISH」の文字を画面に重ねる（演奏家・指揮者で共通）</summary>
public static class FinishBanner
{
    public static void Draw(float t)
    {
        float a = Mathf.Clamp01(t / 0.25f);
        UIKit.Fill(UIKit.Full, new Color(1f, 1f, 1f, 0.55f * a));
        float scale = 1f + 0.25f * Mathf.Exp(-t * 6f);
        UIKit.Label(UIKit.R(0, 540 - 110 * scale, 1920, 220 * scale), "FINISH", Mathf.RoundToInt(150 * scale),
            new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, a), TextAnchor.MiddleCenter, true);
    }
}
