using UnityEngine;

/// <summary>カメラがプレイヤーをなめらかに追いかける（任意で範囲の中に収める）</summary>
public class MapCameraFollow : MonoBehaviour
{
    public Transform target;
    [Tooltip("追いつくまでの時間（秒）")]
    public float smoothTime = 0.15f;
    [Tooltip("オンにすると、カメラの中心を下の範囲の中に収める")]
    public bool clamp = false;
    public Vector2 min = new Vector2(-5f, -3f);
    public Vector2 max = new Vector2(5f, 3f);

    [Header("横スクロール")]
    [Tooltip("この絵（背景）の外が映らないように、カメラを止める")]
    public MapArt art;
    [Tooltip("オフ：上下は追いかけず、背景の真ん中の高さに固定")]
    public bool followY = false;

    Vector3 vel;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = Goal();
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref vel, smoothTime);
    }

    Vector3 Goal()
    {
        Vector3 goal = new Vector3(target.position.x, followY ? target.position.y : transform.position.y, transform.position.z);
        if (art != null)
        {
            var b = art.WorldBounds;
            var cam = GetComponent<Camera>();
            float halfH = cam != null && cam.orthographic ? cam.orthographicSize : 5f;
            float halfW = halfH * (cam != null ? cam.aspect : 16f / 9f);
            float limit = art.CameraLimit(halfW);   // どのレイヤーも端が切れないところまで
            float cx = art.transform.position.x;
            goal.x = Mathf.Clamp(goal.x, cx - limit, cx + limit);
            if (!followY) goal.y = b.center.y;
            else goal.y = b.size.y > halfH * 2f ? Mathf.Clamp(goal.y, b.min.y + halfH, b.max.y - halfH) : b.center.y;
        }
        if (clamp)
        {
            goal.x = Mathf.Clamp(goal.x, min.x, max.x);
            goal.y = Mathf.Clamp(goal.y, min.y, max.y);
        }
        return goal;
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = Goal();
        vel = Vector3.zero;
    }
}
