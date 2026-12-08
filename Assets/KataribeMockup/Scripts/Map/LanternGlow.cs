using Spine.Unity;
using UnityEngine;

/// <summary>
/// ノエルのランタンの中心を、ぽわっと光らせる。Spine の lantern の骨についていく。
/// SkeletonAnimation と同じ GameObject に付ける（PlayerSpineVisual・RhythmVignette が自動で付ける）。
/// </summary>
public class LanternGlow : MonoBehaviour
{
    public string boneName = "lantern";
    [Tooltip("骨の上の、ランタンの中心の位置（Spine の座標・ピクセル）")]
    public Vector2 centerOnBone = new Vector2(128f, 2f);

    [Header("光の色と大きさ（Spine の座標・ピクセル）")]
    public Color haloColor = new Color(1f, 0.82f, 0.45f, 0.45f);
    public Color coreColor = new Color(1f, 0.95f, 0.75f, 0.9f);
    public float haloSize = 520f;
    public float coreSize = 150f;

    [Header("ぽわっと（ゆっくり明るさと大きさが揺れる）")]
    public float breathPeriod = 2.4f;
    [Range(0f, 1f)] public float breathAmount = 0.25f;
    [Range(0f, 1f)] public float flicker = 0.08f;

    [Tooltip("リズムゲームの帯のように、マスクの内側だけに見せる")]
    public bool masked;

    SkeletonAnimation anim;
    SpriteRenderer halo, core;
    static Sprite soft;
    float seed;

    void Start()
    {
        anim = GetComponent<SkeletonAnimation>();
        if (soft == null) soft = MakeSoftDot();
        var mr = GetComponent<MeshRenderer>();
        int order = mr != null ? mr.sortingOrder : 0;
        int layer = mr != null ? mr.sortingLayerID : 0;
        halo = Make("LanternHalo", order + 1, layer);
        core = Make("LanternCore", order + 2, layer);
        seed = Random.value * 10f;
    }

    SpriteRenderer Make(string name, int order, int layer)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = soft;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        sr.maskInteraction = masked ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        return sr;
    }

    void LateUpdate()
    {
        if (anim == null || halo == null || anim.Skeleton == null) return;
        var bone = anim.Skeleton.FindBone(boneName);
        if (bone == null) { halo.enabled = core.enabled = false; return; }
        float unit = anim.SkeletonDataAsset != null ? anim.SkeletonDataAsset.scale : 0.01f;
        bone.AppliedPose.LocalToWorld(centerOnBone.x * unit, centerOnBone.y * unit, out float wx, out float wy);
        var p = new Vector3(wx, wy, 0f);   // スケルトンの座標（この GameObject のローカル）

        float t = Time.time + seed;
        float breath = (Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, breathPeriod)) + 1f) * 0.5f;
        float flick = (Mathf.PerlinNoise(t * 3f, seed) - 0.5f) * 2f * flicker;
        float k = 1f - breathAmount + breathAmount * breath + flick;

        halo.transform.localPosition = p + new Vector3(0, 0, -0.01f);
        core.transform.localPosition = p + new Vector3(0, 0, -0.02f);
        float hs = haloSize * unit * (0.92f + 0.08f * breath), cs = coreSize * unit * (0.95f + 0.05f * breath);
        halo.transform.localScale = new Vector3(hs, hs, 1f);
        core.transform.localScale = new Vector3(cs, cs, 1f);
        var hc = haloColor; hc.a *= Mathf.Clamp01(k); halo.color = hc;
        var cc = coreColor; cc.a *= Mathf.Clamp01(0.75f + 0.25f * k); core.color = cc;
        halo.enabled = core.enabled = true;
    }

    /// <summary>まん中が明るく、ふちに向かってふわっと消える丸（1×1 の大きさ）</summary>
    static Sprite MakeSoftDot()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LanternSoftDot" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);   // なめらかに
                a *= a;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
