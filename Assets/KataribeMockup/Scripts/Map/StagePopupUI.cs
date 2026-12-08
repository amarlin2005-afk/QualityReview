using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ステージ開始のポップアップ（STAGE 01／タイトル／説明／PLAY／BACK）。
/// 見た目（背景や枠の画像、文字の大きさ・色）は Canvas の中で自由に差し替えてよい。
/// 入力は MapFlow が読み、ここは表示だけを担当する。
/// </summary>
public class StagePopupUI : MonoBehaviour
{
    [Tooltip("ポップアップ全体（開閉でオン・オフ）")]
    public GameObject root;
    public Text labelText;
    public Text titleText;
    public Text descriptionText;

    [Header("PLAY / BACK")]
    public Graphic playBackground;
    public Graphic backBackground;
    public Text playText;
    public Text backText;
    public Color selectedBackground = new Color(0.08f, 0.09f, 0.11f, 1f);
    public Color normalBackground = new Color(0.08f, 0.09f, 0.11f, 0.08f);
    public Color selectedText = new Color(0.98f, 0.97f, 0.95f, 1f);
    public Color normalText = new Color(0.08f, 0.09f, 0.11f, 1f);

    public int Selected { get; private set; }   // 0 = PLAY, 1 = BACK
    /// <summary>まだ遊べないステージを開いている（BACK だけ）</summary>
    public bool Locked { get; private set; }
    public bool IsOpen => root != null && root.activeSelf;

    bool shownOnce;

    void Awake()
    {
        // 最初に開いたとき（root が自分自身で、開いた瞬間に初めて Awake が走る場合）に、すぐ閉じてしまわないようにする
        if (root != null && !shownOnce) root.SetActive(false);
    }

    public void Open(MusicFragment f)
    {
        shownOnce = true;
        Locked = f != null && f.locked;
        if (f != null)
        {
            if (labelText != null) labelText.text = f.stageLabel;
            if (titleText != null) titleText.text = Locked ? f.lockedTitle : f.stageTitle;
            if (descriptionText != null) descriptionText.text = Locked ? f.lockedMessage : f.description;
        }
        if (playBackground != null) playBackground.gameObject.SetActive(!Locked);
        Select(Locked ? 1 : 0);
        if (root != null) root.SetActive(true);
    }

    public void Close()
    {
        if (root != null) root.SetActive(false);
    }

    public void Select(int i)
    {
        Selected = Locked ? 1 : Mathf.Clamp(i, 0, 1);
        Paint(playBackground, playText, Selected == 0);
        Paint(backBackground, backText, Selected == 1);
    }

    void Paint(Graphic bg, Text label, bool on)
    {
        if (bg != null) bg.color = on ? selectedBackground : normalBackground;
        if (label != null) label.color = on ? selectedText : normalText;
    }
}
