using UnityEngine;

/// <summary>
/// マップで操作するキャラクター。左スティックで移動し、壁（Collider2D）で止まる。
/// 見た目は SpriteRenderer の画像を差し替えるだけ。Animator を付ければ、
/// 「Speed」「MoveX」「MoveY」（float）のパラメータに値を入れる（無いパラメータは無視）。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MapPlayer : MonoBehaviour
{
    [Tooltip("歩く速さ（1秒あたりのワールド単位）")]
    public float speed = 4f;
    [Tooltip("B（Shift）を押しながら移動したときの速さの倍率。歩きのアニメもこの倍率で早回しになる")]
    public float dashMultiplier = 1.8f;
    [Tooltip("歩き⇔ダッシュの切り替えにかかる秒数")]
    public float dashBlendTime = 0.15f;
    [Tooltip("見た目（Player の子の Visual）。1枚絵でも Spine でも、ここを差し替えるだけ。空なら子から探す")]
    public PlayerVisual visual;
    [Tooltip("任意：歩き・待機のアニメーション")]
    public Animator animator;
    [Tooltip("任意：左右で画像を反転する場合")]
    public SpriteRenderer spriteRenderer;
    public bool flipXWhenMovingLeft = true;

    [Header("横スクロール")]
    [Tooltip("オン：左右だけに動く（奥行きの移動なし）")]
    public bool horizontalOnly = true;
    [Tooltip("この絵（背景）の幅の中だけを動く。空なら制限なし")]
    public MapArt art;
    [Tooltip("歩く道（動線）。入れると、道の上を高さを変えながら歩く。道の両端が世界の端になる")]
    public WalkPath path;
    [Tooltip("坂でも同じ速さで歩く（オフ：横の速さが一定）")]
    public bool keepSpeedOnSlope = true;
    [Tooltip("世界の左端（プレイヤーの中心がここより左へは行かない）。空なら画面に映る範囲で自動")]
    public Transform leftEnd;
    [Tooltip("世界の右端。空なら画面に映る範囲で自動")]
    public Transform rightEnd;
    [Tooltip("背景の端から、どれだけ内側で止まるか")]
    public float edgeMargin = 0.6f;

    Rigidbody2D rb;
    Vector3 baseScale = Vector3.one;
    Vector2 input;
    float speedMul = 1f;   // ダッシュ中は dashMultiplier に近づく
    Vector2 lastDir = Vector2.down;
    bool hasSpeed, hasMoveX, hasMoveY;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseScale = transform.localScale;   // シーンで決めた大きさ。パースはこれに掛け算する
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (path != null && path.IsValid)
        {
            // 道を歩くときは、位置を自分で決める（物理で押されない）
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        else if (horizontalOnly) rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
        if (visual == null) visual = GetComponentInChildren<PlayerVisual>();
        if (spriteRenderer == null && visual == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.name == "Speed") hasSpeed = true;
                if (p.name == "MoveX") hasMoveX = true;
                if (p.name == "MoveY") hasMoveY = true;
            }
        }
    }

    /// <summary>移動の入力（MapFlow から毎フレーム渡す。止めたいときは Vector2.zero）</summary>
    public void SetMove(Vector2 v)
    {
        if (horizontalOnly) v.y = 0f;
        input = Vector2.ClampMagnitude(v, 1f);
        if (input.sqrMagnitude > 0.04f) lastDir = input.normalized;
    }

    public void Teleport(Vector2 p)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.position = p;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        rb.linearVelocity = Vector2.zero;
    }

    public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

    void FixedUpdate()
    {
        if (path != null && path.IsValid) { WalkOnPath(); return; }
        rb.linearVelocity = input * speed * speedMul;
        if (leftEnd != null || rightEnd != null)
        {
            // 自分で置いた端の目印を優先する
            var p = rb.position;
            float min = leftEnd != null ? leftEnd.position.x : float.NegativeInfinity;
            float max = rightEnd != null ? rightEnd.position.x : float.PositiveInfinity;
            float x = Mathf.Clamp(p.x, min, max);
            if (!Mathf.Approximately(x, p.x))
            {
                rb.position = new Vector2(x, p.y);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
        else if (art != null)
        {
            var b = art.ViewableBounds(Camera.main);   // 画面に映る範囲の中だけ歩ける
            var p = rb.position;
            float half = visual != null ? visual.HalfWidth : (spriteRenderer != null ? spriteRenderer.bounds.extents.x : 0f);
            float m = edgeMargin + half;   // 体の半分も含めて、画面の外にはみ出さない
            float x = Mathf.Clamp(p.x, b.min.x + m, b.max.x - m);
            if (!Mathf.Approximately(x, p.x))
            {
                rb.position = new Vector2(x, p.y);
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
    }

    void WalkOnPath()
    {
        var p = rb.position;
        float vx = input.x * speed * speedMul;
        if (keepSpeedOnSlope)
        {
            float slope = path.SlopeAt(p.x);
            vx /= Mathf.Sqrt(1f + slope * slope);   // 坂を登るときも、道に沿った速さを同じにする
        }
        float min = path.MinX, max = path.MaxX;
        if (leftEnd != null) min = Mathf.Max(min, leftEnd.position.x);
        if (rightEnd != null) max = Mathf.Min(max, rightEnd.position.x);
        float x = Mathf.Clamp(p.x + vx * Time.fixedDeltaTime, min, max);
        rb.MovePosition(new Vector2(x, path.HeightAt(x)));
        float k = path.ScaleAt(x);   // 手前は大きく、奥は小さく（パース）
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y * k, baseScale.z);
    }

    void Update()
    {
        // ダッシュ：移動しながら B（Shift）を押しているあいだ速くなる
        bool dash = input.sqrMagnitude > 0.04f && MapInput.DashHeld();
        float target = dash ? Mathf.Max(1f, dashMultiplier) : 1f;
        speedMul = Mathf.MoveTowards(speedMul, target, Time.deltaTime * Mathf.Max(0.5f, dashMultiplier - 1f) / Mathf.Max(0.01f, dashBlendTime));

        if (animator != null)
        {
            if (hasSpeed) animator.SetFloat("Speed", input.magnitude);
            if (hasMoveX) animator.SetFloat("MoveX", lastDir.x);
            if (hasMoveY) animator.SetFloat("MoveY", lastDir.y);
        }
        if (visual != null)
        {
            int dir = input.x > 0.1f ? 1 : input.x < -0.1f ? -1 : 0;
            visual.SetMotion(input.magnitude * speedMul, dir);
        }
        else if (spriteRenderer != null && flipXWhenMovingLeft && Mathf.Abs(input.x) > 0.1f)
            spriteRenderer.flipX = input.x < 0f;
    }
}
