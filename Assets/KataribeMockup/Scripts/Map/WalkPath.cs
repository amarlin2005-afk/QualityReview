using UnityEngine;

/// <summary>
/// プレイヤーが歩く道（動線）。子の GameObject を点として、左から順につないだ折れ線の上を歩く。
/// 点は Scene ビューでドラッグして動かせる（黄色い線で表示）。点を増やしたいときは子を複製して並べる。
/// 一番左の点と一番右の点が、そのまま世界の端になる。
/// </summary>
public class WalkPath : MonoBehaviour
{
    [Tooltip("角を少し丸める（0で角ばったまま）")]
    [Range(0f, 1f)] public float cornerSmoothing = 0.35f;
    public Color gizmoColor = new Color(1f, 0.85f, 0.1f, 0.9f);

    [System.NonSerialized] Vector2[] cache = new Vector2[0];
    [System.NonSerialized] float[] scaleCache = new float[0];

    Vector2[] Points()
    {
        int n = transform.childCount;
        if (cache == null || scaleCache == null || cache.Length != n || scaleCache.Length != n) { cache = new Vector2[n]; scaleCache = new float[n]; }
        var idx = new int[n];
        for (int i = 0; i < n; i++) idx[i] = i;
        System.Array.Sort(idx, (a, b) => transform.GetChild(a).position.x.CompareTo(transform.GetChild(b).position.x));
        for (int i = 0; i < n; i++)
        {
            var c = transform.GetChild(idx[i]);
            cache[i] = c.position;
            var pt = c.GetComponent<WalkPathPoint>();
            scaleCache[i] = pt != null ? pt.scale : 1f;
        }
        return cache;
    }

    /// <summary>x の位置でのプレイヤーの大きさ（点の Scale を左右でなめらかにつなぐ）</summary>
    public float ScaleAt(float x)
    {
        var p = Points();
        if (p.Length == 0) return 1f;
        if (p.Length == 1 || x <= p[0].x) return scaleCache[0];
        if (x >= p[p.Length - 1].x) return scaleCache[p.Length - 1];
        int i = 0;
        while (i < p.Length - 2 && x > p[i + 1].x) i++;
        float w = p[i + 1].x - p[i].x;
        float t = w < 0.0001f ? 0f : (x - p[i].x) / w;
        return Mathf.Lerp(scaleCache[i], scaleCache[i + 1], Smooth(t));
    }

    /// <summary>道全体を上下に動かす</summary>
    public void ShiftAll(float dy)
    {
        for (int i = 0; i < transform.childCount; i++) transform.GetChild(i).position += new Vector3(0f, dy, 0f);
    }

    public bool IsValid => transform.childCount >= 2;
    public float MinX { get { var p = Points(); return p.Length > 0 ? p[0].x : 0f; } }
    public float MaxX { get { var p = Points(); return p.Length > 0 ? p[p.Length - 1].x : 0f; } }

    /// <summary>x の位置での道の高さ（足もとの高さ）</summary>
    public float HeightAt(float x)
    {
        var p = Points();
        if (p.Length == 0) return transform.position.y;
        if (p.Length == 1 || x <= p[0].x) return p[0].y;
        if (x >= p[p.Length - 1].x) return p[p.Length - 1].y;
        int i = 0;
        while (i < p.Length - 2 && x > p[i + 1].x) i++;
        float h = Lerp(p[i], p[i + 1], x);

        // 角の近くでは、となりの線とのあいだをなめらかにつなぐ
        if (cornerSmoothing > 0f)
        {
            float segLen = p[i + 1].x - p[i].x;
            float r = segLen * 0.5f * cornerSmoothing;
            if (i + 2 < p.Length && x > p[i + 1].x - r)
            {
                float t = (x - (p[i + 1].x - r)) / (2f * r);   // 0〜0.5
                float other = Lerp(p[i + 1], p[i + 2], x);
                h = Mathf.Lerp(h, (h + other) * 0.5f, Smooth(t * 2f));
            }
            else if (i > 0 && x < p[i].x + r)
            {
                float t = ((p[i].x + r) - x) / (2f * r);
                float other = Lerp(p[i - 1], p[i], x);
                h = Mathf.Lerp(h, (h + other) * 0.5f, Smooth(t * 2f));
            }
        }
        return h;
    }

    /// <summary>x の位置での道の傾き（高さ / 横）</summary>
    public float SlopeAt(float x)
    {
        const float d = 0.05f;
        return (HeightAt(x + d) - HeightAt(x - d)) / (2f * d);
    }

    static float Lerp(Vector2 a, Vector2 b, float x)
    {
        float w = b.x - a.x;
        return w < 0.0001f ? a.y : Mathf.Lerp(a.y, b.y, (x - a.x) / w);
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    void OnDrawGizmos()
    {
        var p = Points();
        if (p.Length < 2) return;
        Gizmos.color = gizmoColor;
        float step = 0.2f;
        Vector3 prev = new Vector3(p[0].x, HeightAt(p[0].x), 0f);
        for (float x = p[0].x + step; x <= p[p.Length - 1].x + 0.001f; x += step)
        {
            var cur = new Vector3(x, HeightAt(x), 0f);
            Gizmos.DrawLine(prev, cur);
            prev = cur;
        }
        foreach (var q in p) Gizmos.DrawWireSphere(q, 0.15f);
    }
}
