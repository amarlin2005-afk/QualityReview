using UnityEngine;

/// <summary>
/// ステージの花：上下にぷかぷか浮きながら、ゆったり回る。
/// 足もとの落ち影は、花が上がると小さく薄く、下がると大きく濃くなる（距離感）。
/// MusicFragment と同じ GameObject に付け、花の絵（flower）と影（shadow）は子に置く。
/// </summary>
public class FloatingFlower : MonoBehaviour
{
    public Transform flower;
    public Transform shadow;

    [Header("ぷかぷか")]
    [Tooltip("上下に動く幅（ワールド単位）")]
    public float bobHeight = 0.18f;
    [Tooltip("1往復にかかる秒数")]
    public float bobPeriod = 3.2f;

    [Header("回転")]
    [Tooltip("1秒に回る角度（マイナスで逆回り）")]
    public float spinSpeed = 12f;

    [Header("落ち影（花がいちばん下 → いちばん上）")]
    public float shadowScaleLow = 1f;
    public float shadowScaleHigh = 0.75f;
    [Range(0f, 1f)] public float shadowAlphaLow = 1f;
    [Range(0f, 1f)] public float shadowAlphaHigh = 0.6f;

    Vector3 flowerBase, shadowBase;
    SpriteRenderer shadowSr;
    Color shadowColor;
    float seed;

    void Awake()
    {
        if (flower != null) flowerBase = flower.localPosition;
        if (shadow != null)
        {
            shadowBase = shadow.localScale;
            shadowSr = shadow.GetComponent<SpriteRenderer>();
            if (shadowSr != null) shadowColor = shadowSr.color;
        }
        seed = Random.value * 10f;   // 花ごとに動きをずらす
    }

    void Update()
    {
        float t = Time.time + seed;
        float u = (Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.1f, bobPeriod)) + 1f) * 0.5f;   // 0＝下、1＝上

        if (flower != null)
        {
            float parentY = flower.parent != null ? Mathf.Max(0.0001f, Mathf.Abs(flower.parent.lossyScale.y)) : 1f;
            flower.localPosition = flowerBase + new Vector3(0f, (u - 0.5f) * bobHeight / parentY, 0f);
            flower.localRotation = Quaternion.Euler(0f, 0f, t * spinSpeed);
        }
        if (shadow != null)
        {
            shadow.localScale = shadowBase * Mathf.Lerp(shadowScaleLow, shadowScaleHigh, u);
            if (shadowSr != null)
            {
                var c = shadowColor;
                c.a *= Mathf.Lerp(shadowAlphaLow, shadowAlphaHigh, u);
                shadowSr.color = c;
            }
        }
    }
}
