using UnityEngine;

/// <summary>
/// 判定（Perfect / Good / Miss）を、手描きの文字の画像で見せる。
/// 判定のたびに、黄色い羽ペンのそばにふわっと出て、少し浮かびながら消える。
/// リズムゲームのシーン（Performer）に置く。メニュー「13.」が組み立てる。
/// </summary>
public class JudgeImages : MonoBehaviour
{
    public RhythmGame rhythmGame;
    public Sprite perfectSprite, goodSprite, missSprite;

    [Header("出る場所（羽ペンからのずれ）")]
    public Vector2 offset = new Vector2(2.4f, 1.1f);
    [Tooltip("文字の高さ（ワールド単位）")]
    public float height = 2.2f;

    [Header("動き")]
    public float life = 0.85f;
    public float rise = 0.35f;
    [Tooltip("Miss は少し小さく、薄く")]
    public float missScale = 0.85f;
    public int sortingOrder = 30;

    SpriteRenderer sr;
    float startTime = -10f, scaleMul = 1f;
    Vector3 basePos;

    void Start()
    {
        if (rhythmGame == null) rhythmGame = FindFirstObjectByType<RhythmGame>();
        var go = new GameObject("JudgeSprite");
        go.transform.SetParent(transform, false);
        sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        sr.enabled = false;
        if (rhythmGame != null) rhythmGame.NoteJudged += OnJudged;
    }

    void OnDestroy()
    {
        if (rhythmGame != null) rhythmGame.NoteJudged -= OnJudged;
    }

    void OnJudged(int judge, Vector3 penPos)
    {
        var s = judge == 0 ? perfectSprite : judge == 1 ? goodSprite : missSprite;
        if (s == null) return;
        sr.sprite = s;
        scaleMul = judge == 2 ? missScale : 1f;
        float y = penPos.y + offset.y;
        if (rhythmGame != null) y = Mathf.Clamp(y, rhythmGame.paperBottomY + height * 0.3f, rhythmGame.paperTopY - height * 0.3f);
        basePos = new Vector3(penPos.x + offset.x, y, 0f);
        startTime = Time.time;
    }

    void Update()
    {
        if (sr == null || sr.sprite == null) return;
        float t = Time.time - startTime;
        if (t > life) { sr.enabled = false; return; }
        sr.enabled = true;
        float u = t / life;
        // ぽんと少し大きく出て、すぐ落ち着く
        float pop = u < 0.15f ? Mathf.Lerp(0.7f, 1.08f, u / 0.15f) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((u - 0.15f) / 0.2f));
        float k = height / Mathf.Max(0.0001f, sr.sprite.bounds.size.y) * pop * scaleMul;
        sr.transform.localScale = new Vector3(k, k, 1f);
        sr.transform.position = basePos + new Vector3(0f, rise * u, 0f) - sr.sprite.bounds.center * k;
        var c = Color.white;
        c.a = (u < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.6f) / 0.4f)) * (scaleMul < 1f ? 0.8f : 1f);
        sr.color = c;
    }
}
