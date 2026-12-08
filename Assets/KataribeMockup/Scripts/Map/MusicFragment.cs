using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// マップに置く「音楽の断片」。近づくと調べられる状態になり、A でステージのポップアップが出る。
/// 見た目は SpriteRenderer、エフェクトは下のイベント（近づいた／離れた／調べた）につなぐ。
/// </summary>
public class MusicFragment : MonoBehaviour
{
    [Header("ステージ")]
    [Tooltip("クリア回数を保存するときの名前（ステージごとに別の名前に）")]
    public string stageId = "stage01";
    public string stageLabel = "STAGE 01";
    public string stageTitle = "メロディ編";
    [TextArea(3, 8)] public string description =
        "精霊が書いたお手本を覚えて、なぞって演奏しよう\n" +
        "左スティック：ペンの高さ　A / L / R：ノートを叩く（長いノートは押しっぱなし）";
    [Tooltip("遊ぶステージの設定（譜面・音源・テンポ）")]
    public StageConfig stage;

    [Header("ロック（まだ遊べないステージ）")]
    public bool locked;
    public string lockedTitle = "未開放";
    [TextArea(2, 4)] public string lockedMessage = "このステージは、まだ遊べません";

    [Header("近づいたときに、花の上にフェードで出す印（♪ や 鍵）")]
    public SpriteRenderer focusIcon;
    public float iconFadeTime = 0.35f;
    [Tooltip("出てくるときに下から浮き上がる距離")]
    public float iconRise = 0.15f;

    [Header("調べられる距離")]
    public float interactRadius = 1.5f;

    [Header("近づいたときに表示するもの（任意：光・吹き出しなど）")]
    public GameObject focusObject;

    [Header("エフェクトなどをつなぐ口（任意）")]
    public UnityEvent onFocus = new UnityEvent();
    public UnityEvent onUnfocus = new UnityEvent();
    public UnityEvent onInteract = new UnityEvent();

    public bool Focused { get; private set; }

    float iconA;
    Color iconColor = Color.white;
    Vector3 iconBase;

    void Awake()
    {
        if (focusObject != null) focusObject.SetActive(false);
        if (focusIcon != null)
        {
            iconColor = focusIcon.color;
            iconBase = focusIcon.transform.localPosition;
            ApplyIcon();
        }
    }

    void Update()
    {
        if (focusIcon == null) return;
        float target = Focused ? 1f : 0f;
        if (Mathf.Approximately(iconA, target)) return;
        iconA = Mathf.MoveTowards(iconA, target, Time.deltaTime / Mathf.Max(0.01f, iconFadeTime));
        ApplyIcon();
    }

    void ApplyIcon()
    {
        var c = iconColor;
        c.a *= iconA;
        focusIcon.color = c;
        float parentY = focusIcon.transform.parent != null ? Mathf.Max(0.0001f, Mathf.Abs(focusIcon.transform.parent.lossyScale.y)) : 1f;
        float e = 1f - (1f - iconA) * (1f - iconA);   // ふわっと止まる
        focusIcon.transform.localPosition = iconBase + new Vector3(0f, -(1f - e) * iconRise / parentY, 0f);
    }

    public bool InRange(Vector2 p) => Vector2.Distance(p, transform.position) <= interactRadius;

    public void SetFocused(bool f)
    {
        if (f == Focused) return;
        Focused = f;
        if (focusObject != null) focusObject.SetActive(f);
        if (f) onFocus.Invoke(); else onUnfocus.Invoke();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.9f, 0.7f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
