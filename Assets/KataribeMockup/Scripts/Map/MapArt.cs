using System;
using UnityEngine;

/// <summary>
/// 横スクロールのマップの絵（背景と、プレイヤーより手前に出す絵）。
/// 絵を差し替えるだけで、画面の高さにぴったり合う大きさに自動でそろう（編集中も反映）。
/// プレイヤーとカメラは、この背景の幅の中で動く。
/// </summary>
[ExecuteAlways]
public class MapArt : MonoBehaviour
{
    [Header("絵")]
    public Sprite background;
    [Tooltip("プレイヤーより手前に出す絵（透明な PNG）")]
    public Sprite foreground;

    [Header("表示に使う SpriteRenderer（組み立てツールが作る）")]
    public SpriteRenderer backgroundRenderer;
    public SpriteRenderer foregroundRenderer;

    [Header("大きさと重なり")]
    [Tooltip("絵の高さ（ワールド単位）。カメラの Size が 5 なら 10 で画面の高さにぴったり")]
    public float viewHeight = 10f;
    public int backgroundOrder = -100;
    public int foregroundOrder = 100;

    [Serializable]
    public class FrontLayer
    {
        public Sprite sprite;
        public SpriteRenderer renderer;
        [Tooltip("カメラの動きよりどれだけ多く動くか（大きいほど手前に見える）")]
        [Range(0f, 0.5f)] public float parallax = 0.2f;
    }

    [Serializable]
    public class BackLayer
    {
        public Sprite sprite;
        public SpriteRenderer renderer;
        [Tooltip("カメラにどれだけ付いていくか（1＝画面に固定、0＝プレイヤーの地面と一緒に動く）")]
        [Range(0f, 1f)] public float follow = 0.5f;
    }

    [Header("後景のレイヤー（一番奥の Background の上に、上から順に手前へ）")]
    public BackLayer[] moreBackgrounds = new BackLayer[0];
    [Tooltip("一番奥の Background がカメラにどれだけ付いていくか（1＝画面に固定）")]
    [Range(0f, 1f)] public float backgroundFollow = 0.2f;

    [Header("さらに手前のレイヤー（上から順に、より手前）")]
    public FrontLayer[] moreForegrounds = new FrontLayer[0];

    [Header("奥行きの演出")]
    [Tooltip("手前の絵が、カメラの動きよりどれだけ多く動くか（0で背景と一緒。0.1〜0.2で手前らしく）")]
    [Range(0f, 0.5f)] public float foregroundParallax = 0.12f;

    /// <summary>背景の範囲（ワールド座標）</summary>
    public Bounds WorldBounds
    {
        get
        {
            // 動く絵の位置ではなく、MapArt の位置と絵の大きさから決める（カメラが追いかけても範囲がずれない）
            if (background != null && background.bounds.size.y > 0.0001f)
            {
                float k = viewHeight / background.bounds.size.y;
                var size = background.bounds.size * k;
                var center = transform.position + background.bounds.center * k;
                return new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(size.x, size.y, 1f));
            }
            return new Bounds(transform.position, new Vector3(20f, viewHeight, 1f));
        }
    }

    /// <summary>
    /// カメラの中心を、MapArt の位置から左右どこまで動かしてよいか。
    /// どのレイヤーも（動き方が違っても）画面の端で切れないところまでに収める。
    /// </summary>
    public float CameraLimit(float halfViewWidth)
    {
        var b = WorldBounds;
        float half = b.extents.x;
        float limit = Mathf.Max(0f, half - halfViewWidth);   // 地面と一緒に動く絵の場合
        limit = Mathf.Min(limit, LayerLimit(background, -backgroundFollow, halfViewWidth));
        limit = Mathf.Min(limit, LayerLimit(foreground, foregroundParallax, halfViewWidth));
        if (moreBackgrounds != null) foreach (var l in moreBackgrounds) if (l != null) limit = Mathf.Min(limit, LayerLimit(l.sprite, -l.follow, halfViewWidth));
        if (moreForegrounds != null) foreach (var l in moreForegrounds) if (l != null) limit = Mathf.Min(limit, LayerLimit(l.sprite, l.parallax, halfViewWidth));
        return limit;
    }

    /// <summary>カメラが dx 動くと、絵は -dx×extra だけ余分に動く。そのとき絵が画面を覆い続けられる dx の範囲</summary>
    float LayerLimit(Sprite s, float extra, float halfViewWidth)
    {
        if (s == null || s.bounds.size.y <= 0.0001f) return float.MaxValue;
        float half = s.bounds.extents.x * (viewHeight / s.bounds.size.y);
        float k = 1f + extra;   // 画面に対して絵が動く速さ（1 で地面と同じ）
        if (k <= 0.0001f) return float.MaxValue;   // 画面に固定なら、どこまで動いても切れない
        return Mathf.Max(0f, (half - halfViewWidth) / k);
    }

    /// <summary>今のカメラで、実際に画面に映りうる範囲（プレイヤーが出ていかないように使う）</summary>
    public Bounds ViewableBounds(Camera cam)
    {
        var b = WorldBounds;
        if (cam == null || !cam.orthographic) return b;
        float halfW = cam.orthographicSize * cam.aspect;
        float limit = CameraLimit(halfW);
        float cx = transform.position.x;
        var size = new Vector3(Mathf.Min(b.size.x, (limit + halfW) * 2f), b.size.y, 1f);
        return new Bounds(new Vector3(cx, b.center.y, 0f), size);
    }

    void Update() { Refresh(); }

    /// <summary>絵と大きさと重なり順を反映する</summary>
    public void Refresh()
    {
        Apply(backgroundRenderer, background, backgroundOrder);
        Apply(foregroundRenderer, foreground, foregroundOrder);
        if (moreBackgrounds != null)
            for (int i = 0; i < moreBackgrounds.Length; i++)
                if (moreBackgrounds[i] != null) Apply(moreBackgrounds[i].renderer, moreBackgrounds[i].sprite, backgroundOrder + 10 * (i + 1));
        if (moreForegrounds != null)
            for (int i = 0; i < moreForegrounds.Length; i++)
                if (moreForegrounds[i] != null) Apply(moreForegrounds[i].renderer, moreForegrounds[i].sprite, foregroundOrder + 1 + i);
    }

    void Apply(SpriteRenderer r, Sprite s, int order)
    {
        if (r == null) return;
        if (r.sprite != s) r.sprite = s;
        r.sortingOrder = order;
        if (s != null && s.bounds.size.y > 0.0001f)
        {
            float k = viewHeight / s.bounds.size.y;
            r.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    void LateUpdate()
    {
        // 手前の絵だけ、カメラが動いた分より少し多く逆に動かして、奥行きを出す
        var cam = Camera.main;
        float dx = 0f;
        if (Application.isPlaying && cam != null) dx = cam.transform.position.x - transform.position.x;
        // 後景：カメラに付いていく（奥ほど付いていく＝動かないように見える）
        Shift(backgroundRenderer, -dx * backgroundFollow);
        if (moreBackgrounds != null)
            foreach (var l in moreBackgrounds) if (l != null) Shift(l.renderer, -dx * l.follow);
        Shift(foregroundRenderer, dx * foregroundParallax);
        if (moreForegrounds != null)
            foreach (var l in moreForegrounds) if (l != null) Shift(l.renderer, dx * l.parallax);
    }

    static void Shift(SpriteRenderer r, float amount)
    {
        if (r == null) return;
        var p = r.transform.localPosition;
        r.transform.localPosition = new Vector3(-amount, p.y, p.z);
    }
}
