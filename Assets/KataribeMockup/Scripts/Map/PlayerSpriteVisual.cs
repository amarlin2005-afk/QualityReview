using UnityEngine;

/// <summary>
/// 仮の見た目：1枚絵のプレイヤー。歩いているあいだ、少し弾んで揺れる（アニメーションの代わり）。
/// Spine のアニメーションができたら、この GameObject（Visual）を Spine のものに置き換える。
/// </summary>
public class PlayerSpriteVisual : PlayerVisual
{
    [Tooltip("絵を描く SpriteRenderer。空なら自分か子から探す")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("元の絵が向いている方向（右向きの絵なら 1、左向きなら -1）")]
    public int artFacing = 1;

    [Header("歩くときの弾み（仮のアニメーション）")]
    public float bobHeight = 0.08f;
    public float bobSpeed = 9f;
    [Tooltip("歩くときの前傾（度）")]
    public float lean = 3f;

    Vector3 basePos;
    float baseScaleX = 1f;
    float phase, amount;
    int facing = 1;

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        basePos = transform.localPosition;
        baseScaleX = Mathf.Abs(transform.localScale.x);
    }

    public override void SetMotion(float speed01, int dir)
    {
        if (dir != 0) facing = dir;
        amount = Mathf.MoveTowards(amount, speed01 > 0.05f ? 1f : 0f, Time.deltaTime * 6f);
        phase += Time.deltaTime * bobSpeed * Mathf.Max(0.3f, speed01);

        float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * amount;
        transform.localPosition = basePos + new Vector3(0f, bob, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, -lean * amount * facing);
        var s = transform.localScale;
        transform.localScale = new Vector3(baseScaleX * facing * artFacing, s.y, s.z);
    }
}
