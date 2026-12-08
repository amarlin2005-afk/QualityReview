using UnityEngine;

/// <summary>
/// プレイヤーの「見た目」の共通の窓口。MapPlayer は動きの情報をここに渡すだけなので、
/// 見た目を 1枚絵 → Spine に差し替えても、MapPlayer 側は何も変えなくてよい。
/// Player の子の「Visual」に付ける。
/// </summary>
public abstract class PlayerVisual : MonoBehaviour
{
    /// <summary>毎フレーム呼ばれる。speed01：0＝止まっている〜1＝全力で歩く／facing：1＝右向き、-1＝左向き</summary>
    public abstract void SetMotion(float speed01, int facing);

    /// <summary>画面の端で止めるときに使う、見た目の横幅の半分</summary>
    public virtual float HalfWidth
    {
        get
        {
            var r = GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.extents.x : 0.5f;
        }
    }
}
