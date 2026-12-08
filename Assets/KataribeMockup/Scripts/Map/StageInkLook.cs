using UnityEngine;

/// <summary>
/// ステージの目印（花など）の見た目。
/// まだクリアしていない：白黒で、インクがにじんでゆらいでいる（忘れられている）
/// クリアした：色がつき、にじみが消える（思い出された）。クリアして戻ってきた直後は、その変化をアニメーションで見せる。
/// MusicFragment と同じ GameObject（の SpriteRenderer）に付ける。
/// </summary>
public class StageInkLook : MonoBehaviour
{
    [Tooltip("空なら同じ GameObject の MusicFragment から読む")]
    public string stageId = "";
    [Tooltip("にじみ用のマテリアル（Melomony/InkSprite）。組み立てツールが入れる")]
    public Material inkMaterial;
    [Tooltip("色を変える SpriteRenderer。空なら同じ GameObject のもの")]
    public SpriteRenderer target;

    [Header("思い出す前（クリア前）")]
    [Range(0f, 0.1f)] public float forgottenBlur = 0.045f;
    [Range(0f, 1f)] public float forgottenSaturation = 0f;
    [Range(0f, 1f)] public float forgottenAlpha = 0.75f;
    [Range(0f, 1f)] public float forgottenWobble = 1f;

    [Header("思い出したあと（クリア後）")]
    [Range(0f, 1f)] public float rememberedSaturation = 1f;

    [Header("色づくアニメーション（クリアして戻ってきた直後）")]
    public float delay = 0.6f;
    public float duration = 1.8f;

    static readonly int BlurId = Shader.PropertyToID("_Blur");
    static readonly int SatId = Shader.PropertyToID("_Saturation");
    static readonly int WobbleId = Shader.PropertyToID("_Wobble");

    MaterialPropertyBlock mpb;
    float k;            // 0＝忘れている、1＝思い出した
    float animStart = -1f;

    public bool Remembered => ClearCountStore.Get(Id) > 0;

    string Id
    {
        get
        {
            if (!string.IsNullOrEmpty(stageId)) return stageId;
            var f = GetComponent<MusicFragment>();
            return f != null ? f.stageId : "stage01";
        }
    }

    void Start()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target == null) { enabled = false; return; }
        if (inkMaterial == null)
        {
            var sh = Shader.Find("Melomony/InkSprite");
            if (sh != null) inkMaterial = new Material(sh);
            else Debug.LogWarning("[StageInkLook] シェーダー Melomony/InkSprite が見つかりません");
        }
        if (inkMaterial != null) target.sharedMaterial = inkMaterial;
        mpb = new MaterialPropertyBlock();

        bool justCleared = MapReturnState.JustClearedStageId == Id;
        if (justCleared)
        {
            MapReturnState.JustClearedStageId = null;
            k = 0f;
            animStart = Time.time + delay;   // 戻ってきてから、ゆっくり色づく
        }
        else k = Remembered ? 1f : 0f;
        Push();
    }

    void Update()
    {
        if (animStart >= 0f && Time.time >= animStart)
        {
            float u = Mathf.Clamp01((Time.time - animStart) / Mathf.Max(0.01f, duration));
            k = u * u * (3f - 2f * u);
            if (u >= 1f) animStart = -1f;
        }
        Push();
    }

    void Push()
    {
        if (target == null || mpb == null) return;
        target.GetPropertyBlock(mpb);
        mpb.SetFloat(BlurId, Mathf.Lerp(forgottenBlur, 0f, k));
        mpb.SetFloat(SatId, Mathf.Lerp(forgottenSaturation, rememberedSaturation, k));
        mpb.SetFloat(WobbleId, Mathf.Lerp(forgottenWobble, 0f, k));
        target.SetPropertyBlock(mpb);
        var c = target.color;
        c.a = Mathf.Lerp(forgottenAlpha, 1f, k);
        target.color = c;
    }
}
