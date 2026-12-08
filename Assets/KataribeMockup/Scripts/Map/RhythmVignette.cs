using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// リズムゲームの上の帯に、マップの一場面（ノエルと、その向かいの花）を切り取って見せる。
/// ノーツを正しく押すと、黄色い羽ペンから光の粒が飛んで花に集まり、花に力が溜まっていく
/// （にじんだ白黒の花が、だんだん色づいてくっきりする）。
/// リズムゲームのシーン（Performer）に1つ置く。見た目はメニュー「12.」が組み立てる。
/// </summary>
public class RhythmVignette : MonoBehaviour
{
    public RhythmGame rhythmGame;

    [Header("背景（マップの絵を、そのまま並べて切り取る）")]
    [Tooltip("奥から順に。マップと同じ絵")]
    public Sprite[] mapLayers;
    [Tooltip("マップの絵の高さ（マップと同じ 10）")]
    public float mapViewHeight = 10f;
    [Tooltip("切り取る場所の中心（マップの座標）")]
    public Vector2 cropCenter = new Vector2(-5f, 0.3f);
    [Tooltip("切り取る横幅（マップの座標）。小さいほど寄りになる")]
    public float cropWidth = 9.5f;

    [Header("ノエル（帯の中の位置は 0〜1 の割合）")]
    public Sprite noelSprite;
    [Tooltip("足もとの位置（横、縦）。縦は帯の下を 0、上を 1。マイナスだと足は帯の外")]
    public Vector2 noelFeet = new Vector2(0.3f, -0.65f);
    [Tooltip("ノエルの高さ（帯の高さの何倍か）")]
    public float noelHeight = 1.6f;
    [Tooltip("Spine のノエル（入っていれば 1枚絵の代わりにこちらを出す）")]
    public SkeletonDataAsset noelSpine;
    [SpineAnimation(dataField: "noelSpine")] public string noelAnimation = "idle_rhythm";
    [Tooltip("ノエルの向き（右向き 1／左向き -1）")]
    public int noelFacing = 1;

    [Header("花")]
    public Sprite flowerSprite;
    public Material inkMaterial;
    [Tooltip("花の中心の位置（横、縦）。ノエルの胸もとより少し上")]
    public Vector2 flowerPos = new Vector2(0.6f, 0.62f);
    [Tooltip("花の大きさ（帯の高さの何倍か）")]
    public float flowerSize = 0.38f;
    [Tooltip("花がぷかぷか上下に動く幅（帯の高さの何倍か）")]
    public float flowerBob = 0.035f;
    [Tooltip("1往復にかかる秒数")]
    public float flowerBobPeriod = 3.2f;
    public Sprite glowSprite;

    [Header("飾りの枠（帯の上に重ねる）")]
    [Tooltip("下に敷く枠（ふちの霧と黒い線）。花やノエルより手前、白い線画の枠より奥")]
    public Sprite underFrameSprite;
    [Range(0f, 1f)] public float underFrameOpacity = 1f;
    [Tooltip("いちばん上に重ねる白い線画の枠")]
    public Sprite frameSprite;
    [Tooltip("オン：帯にぴったり引き伸ばす／オフ：縦横比を保って帯の幅に合わせ、下にそろえる")]
    public bool stretchFrame = true;
    [Range(0f, 1f)] public float frameOpacity = 1f;

    [Header("力の溜まり方")]
    [Tooltip("全部のノーツのうち、どれだけ正しく押せたら満タンになるか")]
    [Range(0.3f, 1f)] public float fullAt = 0.8f;
    [Tooltip("Good は Perfect の何割の力になるか")]
    [Range(0f, 1f)] public float goodWeight = 0.6f;

    [Header("光の粒（成功アニメーションの終わりから、ノエルの前を通って花へ1粒）")]
    public Color perfectParticleColor = new Color(0.35f, 0.55f, 1f, 1f);
    public Color goodParticleColor = new Color(1f, 1f, 1f, 1f);
    [Tooltip("1粒が花まで飛ぶ秒数")]
    public float singleFlyTime = 1.1f;
    [Tooltip("1粒の大きさ")]
    public float singleParticleSize = 0.45f;
    [Tooltip("光の玉の色を白に寄せて明るくする（0＝そのまま、1＝まっ白）")]
    [Range(0f, 1f)] public float particleBrightness = 0.4f;
    [Tooltip("花にたまっていく光の色")]
    public Color flowerGlowColor = new Color(0.62f, 0.8f, 1f, 1f);
    [Tooltip("光の玉の大きさの倍率（Single Particle Size にかけ算）")]
    public float particleScale = 3f;
    [Tooltip("まわりのにじみの大きさ（玉の何倍か）")]
    public float haloScale = 2.6f;
    [Range(0f, 1f)] public float haloAlpha = 0.45f;
    [Tooltip("ノエルのどの高さの前を通るか（ノエルの高さの何割）")]
    [Range(0f, 1f)] public float passNoelAt = 0.55f;
    [Header("（旧）光の粒")]
    public int perfectParticles = 7;
    public int goodParticles = 3;
    public float flyTime = 0.75f;
    public float particleSize = 0.32f;
    public Color particleColor = new Color(1f, 0.92f, 0.6f, 1f);
    [Tooltip("飛ぶときのふくらみ（上にどれだけ弧を描くか）")]
    public float arcHeight = 2.5f;

    [Header("重なり順（ノーツより下）")]
    public int baseOrder = -9;

    static readonly int BlurId = Shader.PropertyToID("_Blur");
    static readonly int SatId = Shader.PropertyToID("_Saturation");
    static readonly int WobbleId = Shader.PropertyToID("_Wobble");

    Transform mapRoot, maskT, noelT, flowerT, glowT, frameT, underT;
    SkeletonAnimation noelSpineAnim;
    SpriteRenderer frameSr, underSr;
    SpriteRenderer flowerSr, glowSr;
    MaterialPropertyBlock mpb;
    float chargeTarget, charge, pulse;

    class Particle { public SpriteRenderer sr, halo; public Vector3 a, b, c; public float t, dur, weight; public bool alive; public Color color; }
    readonly List<Particle> particles = new List<Particle>();

    void Start()
    {
        if (rhythmGame == null) rhythmGame = FindFirstObjectByType<RhythmGame>();
        Build();
        if (rhythmGame != null)
        {
            rhythmGame.NoteJudged += OnJudged;
            rhythmGame.SongStarted += ResetCharge;
        }
    }

    void OnDestroy()
    {
        if (rhythmGame != null)
        {
            rhythmGame.NoteJudged -= OnJudged;
            rhythmGame.SongStarted -= ResetCharge;
        }
    }

    void Build()
    {
        // 帯の形に切り抜くマスク
        var maskGo = new GameObject("Mask");
        maskT = maskGo.transform;
        maskT.SetParent(transform, false);
        var mask = maskGo.AddComponent<SpriteMask>();
        mask.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

        // マップの絵
        mapRoot = new GameObject("Map").transform;
        mapRoot.SetParent(transform, false);
        if (mapLayers != null)
            for (int i = 0; i < mapLayers.Length; i++)
            {
                var s = mapLayers[i];
                if (s == null) continue;
                var sr = NewSprite(mapRoot, "Layer" + i, s, baseOrder - 10 + i, true);
                float k = mapViewHeight / Mathf.Max(0.0001f, s.bounds.size.y);
                sr.transform.localScale = new Vector3(k, k, 1f);
            }

        noelT = NewSprite(transform, "Noel", noelSpine != null ? null : noelSprite, baseOrder - 2, true).transform;
        if (noelSpine != null)
        {
            var comps = SkeletonAnimation.NewSkeletonAnimationGameObject(noelSpine);
            noelSpineAnim = comps.skeletonAnimation;
            var go = noelSpineAnim.gameObject;
            go.name = "NoelSpine";
            go.transform.SetParent(transform, false);
            comps.skeletonRenderer.MaskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = baseOrder - 2;
            if (!string.IsNullOrEmpty(noelAnimation) && noelSpine.GetSkeletonData(true).FindAnimation(noelAnimation) != null)
                noelSpineAnim.AnimationState.SetAnimation(0, noelAnimation, true);
            noelSpineAnim.Skeleton.ScaleX = noelFacing >= 0 ? 1f : -1f;
            SpineHiddenSlots.Apply(noelSpineAnim, SpineHiddenSlots.Default);
            go.AddComponent<LanternGlow>().masked = true;   // ランタンをぽわっと光らせる（帯の中だけ）
        }
        glowSr = NewSprite(transform, "Glow", glowSprite, baseOrder - 1, true);
        glowT = glowSr.transform;
        flowerSr = NewSprite(transform, "Flower", flowerSprite, baseOrder, true);
        flowerT = flowerSr.transform;
        underSr = NewSprite(transform, "FrameUnder", underFrameSprite, baseOrder + 1, true);   // 花やノエルより手前
        underT = underSr.transform;
        frameSr = NewSprite(transform, "Frame", frameSprite, baseOrder + 2, true);   // その上に白い線画、光の粒より奥
        frameT = frameSr.transform;
        if (inkMaterial == null)
        {
            var sh = Shader.Find("Melomony/InkSprite");
            if (sh != null) inkMaterial = new Material(sh);
        }
        if (inkMaterial != null) flowerSr.sharedMaterial = inkMaterial;
        mpb = new MaterialPropertyBlock();
        Layout();
        ApplyLook();
    }

    SpriteRenderer NewSprite(Transform parent, string name, Sprite s, int order, bool masked)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        sr.maskInteraction = masked ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        return sr;
    }

    /// <summary>帯（リズムゲームの紙より上）の範囲</summary>
    bool Area(out float left, out float bottom, out float width, out float height)
    {
        left = bottom = width = height = 0f;
        var cam = Camera.main;
        if (cam == null || rhythmGame == null) return false;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        var c = cam.transform.position;
        float m = rhythmGame.topImageMargin;
        left = c.x - halfW + m;
        width = halfW * 2f - m * 2f;
        bottom = rhythmGame.paperTopY + m;
        height = c.y + halfH - m - bottom;
        return width > 0.01f && height > 0.01f;
    }

    Vector3 AreaPoint(Vector2 n)
    {
        Area(out float l, out float b, out float w, out float h);
        return new Vector3(l + n.x * w, b + n.y * h, 0f);
    }

    void Layout()
    {
        if (!Area(out float l, out float b, out float w, out float h)) return;
        maskT.position = new Vector3(l + w * 0.5f, b + h * 0.5f, 0f);
        maskT.localScale = new Vector3(w, h, 1f);

        float s = w / Mathf.Max(0.01f, cropWidth);
        mapRoot.localScale = new Vector3(s, s, 1f);
        mapRoot.position = new Vector3(l + w * 0.5f - cropCenter.x * s, b + h * 0.5f - cropCenter.y * s, 0f);

        if (noelSpineAnim != null)
        {
            var data = noelSpine.GetSkeletonData(true);
            float unit = noelSpine.scale;
            float k = noelHeight * h / Mathf.Max(0.0001f, data.Height * unit);
            var t = noelSpineAnim.transform;
            t.localScale = new Vector3(k, k, 1f);
            // 骨の原点が足もと。絵のいちばん下（data.Y）を足もとにそろえる
            t.position = AreaPoint(noelFeet) + new Vector3(0f, -data.Y * unit * k, 0f);
        }
        else if (noelSprite != null)
        {
            float k = noelHeight * h / Mathf.Max(0.0001f, noelSprite.bounds.size.y);
            noelT.localScale = new Vector3(k, k, 1f);
            // 絵の基準点が足もとでなくても、足もとを合わせる
            float pivotFromBottom = -noelSprite.bounds.min.y * k;
            noelT.position = AreaPoint(noelFeet) + new Vector3(0f, pivotFromBottom, 0f);
        }

        FitFrame(frameSprite, frameT, frameSr, frameOpacity, l, b, w, h);
        FitFrame(underFrameSprite, underT, underSr, underFrameOpacity, l, b, w, h);
    }

    void FitFrame(Sprite sp, Transform t, SpriteRenderer sr, float opacity, float l, float b, float w, float h)
    {
        if (sp == null || t == null) return;
        var fs = sp.bounds.size;
        float sx = w / Mathf.Max(0.0001f, fs.x);
        float sy = stretchFrame ? h / Mathf.Max(0.0001f, fs.y) : sx;
        t.localScale = new Vector3(sx, sy, 1f);
        float cy = stretchFrame ? b + h * 0.5f : b + fs.y * sy * 0.5f;
        t.position = new Vector3(l + w * 0.5f, cy, 0f) - new Vector3(sp.bounds.center.x * sx, sp.bounds.center.y * sy, 0f);
        var c = sr.color; c.a = opacity; sr.color = c;
    }

    /// <summary>花の中心（ぷかぷか上下する）</summary>
    Vector3 FlowerCenter()
    {
        float h = Area(out _, out _, out _, out float hh) ? hh : 4.5f;
        float y = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, flowerBobPeriod)) * flowerBob * h * 0.5f;
        return AreaPoint(flowerPos) + new Vector3(0f, y, 0f);
    }

    void ApplyLook()
    {
        float size = flowerSize * (Area(out _, out _, out _, out float h) ? h : 4.5f);
        var center = FlowerCenter();
        if (flowerSprite != null)
        {
            float k = size / Mathf.Max(0.0001f, flowerSprite.bounds.size.x) * (1f + 0.18f * pulse);
            flowerT.localScale = new Vector3(k, k, 1f);
            flowerT.position = center - flowerSprite.bounds.center * k;
        }
        if (glowSprite != null)
        {
            float g = size * (1.6f + 1.2f * charge + 0.5f * pulse) / Mathf.Max(0.0001f, glowSprite.bounds.size.x);
            glowT.localScale = new Vector3(g, g, 1f);
            glowT.position = center;
            var c = flowerGlowColor;
            c.a = Mathf.Clamp01(0.08f + 0.55f * charge + 0.45f * pulse);
            glowSr.color = c;
        }
        if (flowerSr != null && mpb != null)
        {
            flowerSr.GetPropertyBlock(mpb);
            mpb.SetFloat(BlurId, Mathf.Lerp(0.045f, 0f, charge));
            mpb.SetFloat(SatId, Mathf.Lerp(0f, 1f, charge));
            mpb.SetFloat(WobbleId, Mathf.Lerp(1f, 0f, charge));
            flowerSr.SetPropertyBlock(mpb);
            var fc = flowerSr.color;
            fc.a = Mathf.Lerp(0.7f, 1f, charge);
            flowerSr.color = fc;
        }
    }

    void ResetCharge()
    {
        chargeTarget = charge = pulse = 0f;
        foreach (var p in particles) { p.alive = false; if (p.sr != null) p.sr.enabled = false; if (p.halo != null) p.halo.enabled = false; }
    }

    void OnJudged(int judge, Vector3 penPos)
    {
        if (judge > 1) return;   // Miss は力にならない
        int total = rhythmGame != null ? Mathf.Max(1, rhythmGame.NoteCount) : 30;
        float w = (judge == 0 ? 1f : goodWeight) / (total * fullAt);

        // 成功アニメーション（上に上がっていく）が終わった場所から、1粒だけ出す
        Vector3 start = rhythmGame != null ? rhythmGame.HitEffectEnd(penPos) : penPos;
        float delay = rhythmGame != null ? rhythmGame.HitEffectDuration : 0.6f;
        Vector3 target = FlowerCenter();
        // ノエルの前を通る：曲線のまん中がノエルの胸あたりに来るように
        Vector3 noel = AreaPoint(new Vector2(noelFeet.x, noelFeet.y + noelHeight * passNoelAt));
        var p = Get();
        p.a = start;
        p.c = target;
        p.b = 2f * noel - (p.a + p.c) * 0.5f;
        p.t = -delay;
        p.dur = singleFlyTime;
        p.weight = w;
        var baseColor = judge == 0 ? perfectParticleColor : goodParticleColor;
        p.color = Color.Lerp(baseColor, Color.white, particleBrightness);
        p.color.a = baseColor.a;
        p.alive = true;
        p.sr.enabled = false;
    }

    Particle Get()
    {
        foreach (var p in particles) if (!p.alive) return p;
        var np = new Particle { sr = NewSprite(transform, "Particle", glowSprite, 41, false), halo = NewSprite(transform, "ParticleHalo", glowSprite, 40, false) };
        np.sr.enabled = false;
        np.halo.enabled = false;
        particles.Add(np);
        return np;
    }

    void LateUpdate()
    {
        Layout();
        float dt = Time.deltaTime;
        foreach (var p in particles)
        {
            if (!p.alive) continue;
            p.t += dt;
            if (p.t < 0f) continue;
            float u = Mathf.Clamp01(p.t / p.dur);
            float e = u * u * (1.6f - 0.6f * u);   // 最後に吸い込まれるように速くなる
            float e2 = Mathf.SmoothStep(0f, 1f, u);   // 出だしはふわっと、ゆったり飛ぶ
            var pos = (1 - e2) * (1 - e2) * p.a + 2 * (1 - e2) * e2 * p.b + e2 * e2 * p.c;
            p.sr.enabled = true;
            p.sr.transform.position = pos;
            float glowW = Mathf.Max(0.0001f, glowSprite != null ? glowSprite.bounds.size.x : 1f);
            float tw = 1f + 0.08f * Mathf.Sin(p.t * 18f);   // ちらちら瞬く
            float size = singleParticleSize * particleScale * Mathf.Lerp(1f, 0.8f, u) * tw / glowW;
            p.sr.transform.localScale = new Vector3(size, size, 1f);
            float fade = Mathf.Clamp01(u * 6f);
            var c = p.color;
            c.a = fade;
            p.sr.color = c;
            // まわりのにじみ（大きく・うすく）で、光の玉に見せる
            p.halo.enabled = true;
            p.halo.transform.position = pos;
            float hs = size * haloScale;
            p.halo.transform.localScale = new Vector3(hs, hs, 1f);
            var hc = p.color;
            hc.a = fade * haloAlpha;
            p.halo.color = hc;
            if (u >= 1f)
            {
                p.alive = false;
                p.sr.enabled = false;
                p.halo.enabled = false;
                chargeTarget = Mathf.Clamp01(chargeTarget + p.weight);
                pulse = 1f;
            }
        }
        charge = Mathf.MoveTowards(charge, chargeTarget, dt * 0.8f);
        pulse = Mathf.MoveTowards(pulse, 0f, dt * 3f);
        ApplyLook();
    }
}
