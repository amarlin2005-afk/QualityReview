using UnityEngine;

/// <summary>
/// 譜面（紙）の左右の端に、破れた紙の断片のようなフレームを付ける。
/// 紙の高さに合わせて伸び縮みし、画面の左右の端にぴったり付く。ノーツより手前に描くので、ノーツは端から現れて端へ消えていく。
/// リズムゲームのシーン（Performer）に置く。メニュー「16.」が組み立てる。
/// </summary>
public class PaperEdges : MonoBehaviour
{
    public RhythmGame rhythmGame;
    public Sprite leftSprite, rightSprite;
    [Tooltip("紙の上下からどれだけはみ出させるか（ワールド単位）")]
    public float overhang = 0.05f;
    [Tooltip("ノーツ（1〜12）より手前、判定の文字（30）より奥")]
    public int sortingOrder = 20;

    SpriteRenderer left, right;

    void Start()
    {
        if (rhythmGame == null) rhythmGame = FindFirstObjectByType<RhythmGame>();
        left = Make("EdgeLeft", leftSprite);
        right = Make("EdgeRight", rightSprite);
    }

    SpriteRenderer Make(string name, Sprite s)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || rhythmGame == null) return;
        float halfW = cam.orthographicSize * cam.aspect;
        var c = cam.transform.position;
        float top = rhythmGame.paperTopY + overhang;
        float bottom = rhythmGame.paperBottomY - overhang;
        Place(left, top, bottom, c.x - halfW, true);
        Place(right, top, bottom, c.x + halfW, false);
    }

    void Place(SpriteRenderer sr, float top, float bottom, float edgeX, bool isLeft)
    {
        if (sr == null || sr.sprite == null) return;
        var b = sr.sprite.bounds;
        float k = (top - bottom) / Mathf.Max(0.0001f, b.size.y);   // 縦横比を保って、紙の高さに合わせる
        sr.transform.localScale = new Vector3(k, k, 1f);
        float w = b.size.x * k;
        float cx = isLeft ? edgeX + w * 0.5f : edgeX - w * 0.5f;
        sr.transform.position = new Vector3(cx, (top + bottom) * 0.5f, 0f) - new Vector3(b.center.x * k, b.center.y * k, 0f);
    }
}
