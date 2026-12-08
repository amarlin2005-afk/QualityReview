using UnityEngine;

/// <summary>
/// プレイヤーが進める世界の端の目印。Scene ビューに縦の線が出るので、ドラッグ（または Position X）で動かす。
/// MapPlayer の Left End / Right End に入れて使う。
/// </summary>
public class WorldEndMarker : MonoBehaviour
{
    public Color color = new Color(1f, 0.3f, 0.2f, 0.9f);
    public float lineHeight = 10f;

    void OnDrawGizmos()
    {
        Gizmos.color = color;
        var p = transform.position;
        Gizmos.DrawLine(p + Vector3.up * lineHeight * 0.5f, p - Vector3.up * lineHeight * 0.5f);
        Gizmos.DrawWireSphere(p, 0.25f);
    }
}
