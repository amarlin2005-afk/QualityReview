using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// リズムゲームの画面に重ねるリザルト（STAGE CLEAR／結果／クリア回数／RETURN TO MAP）。
/// 表示だけを担当し、入力は StageSession が読む。
/// </summary>
public class ResultOverlayUI : MonoBehaviour
{
    public GameObject root;
    public Text headingText;
    [Tooltip("結果の値（思い出せた割合・Perfect／Good／Miss・最大コンボ）。値がないときは非表示")]
    public Text scoreText;
    public Text clearCountText;
    public Text returnText;
    public string heading = "STAGE CLEAR";
    public string clearCountFormat = "ステージクリア回数　{0}";
    public string returnLabel = "A：RETURN TO MAP";

    public bool IsOpen => root != null && root.activeSelf;

    bool shownOnce;

    void Awake()
    {
        // 最初に開いたとき（root が自分自身で、開いた瞬間に初めて Awake が走る場合）に、すぐ閉じてしまわないようにする
        if (root != null && !shownOnce) root.SetActive(false);
    }

    public void Show(StageResult r, int clearCount)
    {
        shownOnce = true;
        if (headingText != null) headingText.text = heading;
        if (scoreText != null)
        {
            bool has = r != null && (r.perfect + r.good + r.miss) > 0;
            scoreText.gameObject.SetActive(has);
            if (has)
                scoreText.text =
                    $"思い出せた割合　{r.accuracy:0.0}%\n" +
                    $"Perfect {r.perfect}　Good {r.good}　Miss {r.miss}\n" +
                    $"最大コンボ　{r.maxCombo}";
        }
        if (clearCountText != null) clearCountText.text = string.Format(clearCountFormat, clearCount);
        if (returnText != null)
        {
            returnText.text = returnLabel;
            returnText.gameObject.SetActive(false);   // 少し待ってから出す（StageSession）
        }
        if (root != null) root.SetActive(true);
    }

    public void ShowReturnPrompt(bool on)
    {
        if (returnText != null) returnText.gameObject.SetActive(on);
    }
}
