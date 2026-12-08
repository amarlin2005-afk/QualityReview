using UnityEngine;

/// <summary>
/// タイトル画面とメニュー画面（Menu シーン）。空の GameObject に付けて、Setup に Game Setup を入れる。
/// </summary>
public class MenuController : MonoBehaviour
{
    public GameSetup setup;

    enum State { Title, Menu }
    State state;
    int sel;
    readonly MenuNav nav = new MenuNav();
    float lastInput;
    string toast = "";
    float toastUntil;

    void Awake()
    {
        if (setup != null) GameProgress.Setup = setup;
        else setup = GameProgress.Setup;
        PaperCamera.Setup();

        // 遊んでいる途中（リザルトから戻ってきた）ならメニュー、そうでなければタイトル
        state = GameProgress.LastResult != null ? State.Menu : State.Title;
        sel = setup != null ? Mathf.Clamp(GameProgress.Unlocked - 1, 0, Mathf.Max(0, setup.stages.Count - 1)) : 0;
        lastInput = Time.unscaledTime;
    }

    int StageCount => setup != null ? setup.stages.Count : 0;
    int ItemCount => StageCount + 2;   // ステージ… ／ はじめから ／ タイトルへ

    void Update()
    {
        nav.Read();
        if (nav.AnyInput) lastInput = Time.unscaledTime;

        // しばらく誰も触らなければ、記録を消してタイトルへ（展示用）
        if (setup != null && setup.idleReturnSec > 0f && Time.unscaledTime - lastInput > setup.idleReturnSec)
        {
            lastInput = Time.unscaledTime;
            if (state != State.Title || GameProgress.Exp > 0)
            {
                GameProgress.ResetAll();
                state = State.Title;
            }
        }

        if (state == State.Title)
        {
            if (nav.Confirm)
            {
                state = State.Menu;
                sel = Mathf.Clamp(GameProgress.Unlocked - 1, 0, Mathf.Max(0, StageCount - 1));
            }
            return;
        }

        if (nav.Move != 0) sel = (sel + nav.Move + ItemCount) % ItemCount;
        if (nav.Back) { state = State.Title; return; }
        if (!nav.Confirm) return;

        if (sel < StageCount)
        {
            if (sel < GameProgress.Unlocked) GameProgress.StartStage(sel);
            else Toast("前のステージを遊ぶと、ひらきます");
        }
        else if (sel == StageCount)
        {
            GameProgress.ResetAll();
            sel = 0;
            Toast("記録を消しました。はじめからどうぞ");
        }
        else state = State.Title;
    }

    void Toast(string s)
    {
        toast = s;
        toastUntil = Time.unscaledTime + 2.2f;
    }

    void OnGUI()
    {
        MelomonyFonts.ApplyToGUI();   // 文字を EB Garamond ＋ しっぽり明朝に
        UIKit.Fill(UIKit.Full, UIKit.Paper);
        if (setup == null)
        {
            UIKit.Label(UIKit.R(0, 480, 1920, 120), "MenuController の Setup に Game Setup を入れてください", 36, UIKit.Ink);
            return;
        }

        if (state == State.Title)
        {
            if (setup.titleImage != null)
            {
                var r = UIKit.R(260, 90, 1400, 600);
                GUI.DrawTexture(r, setup.titleImage, ScaleMode.ScaleToFit);
            }
            UIKit.Label(UIKit.R(0, setup.titleImage != null ? 700 : 330, 1920, 140), setup.gameTitle, 80, UIKit.Ink, TextAnchor.MiddleCenter, true);
            UIKit.Label(UIKit.R(0, setup.titleImage != null ? 830 : 470, 1920, 60), setup.subtitle, 32, UIKit.Sub);
            float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
            UIKit.Label(UIKit.R(0, 930, 1920, 70), "A ではじめる", 40, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, blink));
            return;
        }

        // メニュー
        UIKit.Label(UIKit.R(160, 70, 1600, 90), "ステージをえらぶ", 56, UIKit.Ink, TextAnchor.MiddleLeft, true);

        var items = new string[ItemCount];
        var off = new bool[ItemCount];
        for (int i = 0; i < StageCount; i++)
        {
            var st = setup.stages[i];
            bool locked = i >= GameProgress.Unlocked;
            string done = i < GameProgress.Unlocked - 1 ? "　✓" : "";
            items[i] = (st != null ? st.stageTitle : "（未設定）") + (locked ? "　（まだひらいていない）" : done);
            off[i] = locked;
        }
        items[StageCount] = "はじめから（記録を消す）";
        items[StageCount + 1] = "タイトルへ";
        UIKit.Menu(160, 210, 1600, items, sel, off);

        int rank = GameProgress.RankIndex(GameProgress.Exp);
        UIKit.Label(UIKit.R(160, 900, 1600, 60), $"マエストロランク：{GameProgress.RankName(rank)}　（経験値 {GameProgress.Exp}）", 30, UIKit.Sub, TextAnchor.MiddleLeft);
        UIKit.Label(UIKit.R(160, 960, 1600, 50), "十字キー：えらぶ　A：決定　B：タイトルへ", 24, UIKit.Sub, TextAnchor.MiddleLeft);

        if (Time.unscaledTime < toastUntil)
            UIKit.Label(UIKit.R(0, 820, 1920, 60), toast, 32, UIKit.Blue);
    }
}

/// <summary>画面の背景を紙の色にするだけの小さな道具（カメラがなければ作る）</summary>
public static class PaperCamera
{
    public static void Setup()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = UIKit.Paper;
    }
}
