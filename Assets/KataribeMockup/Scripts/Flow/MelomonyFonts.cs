using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ゲーム中の文字のフォントをそろえる。
/// 英数字は EB Garamond、日本語は しっぽり明朝。2つを1つにまとめたフォント「Melomony Serif」を使う
/// （Unity の古い文字の仕組みは、足りない文字を OS のゴシックで補ってしまうため、最初から1つのフォントにした）。
/// フォントは Assets/KataribeMockup/Resources/Fonts に置く。
/// ・uGUI の Text：シーンを読み込むたびに、全部（隠れているものも）差し替える
/// ・OnGUI の文字：各画面の OnGUI の最初で MelomonyFonts.ApplyToGUI() を呼ぶ
/// </summary>
public static class MelomonyFonts
{
    public const string MainPath = "Fonts/MelomonySerif";
    public const string JapanesePath = "Fonts/ShipporiMincho-Regular";

    static Font main, japanese;
    static bool loaded;

    /// <summary>ゲームの文字に使うフォント（日本語は自動でしっぽり明朝になる）</summary>
    public static Font Main { get { Load(); return main; } }
    public static Font Japanese { get { Load(); return japanese; } }

    static void Load()
    {
        if (loaded && main != null) return;
        loaded = true;
        main = Resources.Load<Font>(MainPath);
        japanese = Resources.Load<Font>(JapanesePath);
        if (main == null) main = japanese;
        if (main == null) Debug.LogWarning("[MelomonyFonts] フォントが見つかりません（Resources/Fonts）");
    }

    /// <summary>OnGUI の最初に呼ぶ</summary>
    public static void ApplyToGUI()
    {
        if (Main != null && GUI.skin.font != Main) GUI.skin.font = Main;
    }

    /// <summary>uGUI の Text を全部差し替える</summary>
    public static void ApplyToTexts()
    {
        if (Main == null) return;
        foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.font != Main) t.font = Main;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        ApplyToTexts();
        SceneManager.sceneLoaded += (s, m) => ApplyToTexts();
    }
}
