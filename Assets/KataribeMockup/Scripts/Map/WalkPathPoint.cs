using UnityEngine;

/// <summary>動線（WalkPath）の点。ここに立ったときのプレイヤーの大きさ（パース）も持つ。</summary>
public class WalkPathPoint : MonoBehaviour
{
    [Tooltip("この点に立ったときのプレイヤーの大きさ（1＝そのまま。手前は大きく、奥は小さく）")]
    [Range(0.3f, 2f)] public float scale = 1f;
}
