using Spine.Unity;
using UnityEngine;

/// <summary>
/// Spine 版のプレイヤーの見た目。止まっているときは idle、歩いているときは walk を流す。
/// MapPlayer は SetMotion を呼ぶだけなので、1枚絵の PlayerSpriteVisual と差し替えられる。
/// </summary>
public class PlayerSpineVisual : PlayerVisual
{
    public SkeletonAnimation skeletonAnimation;
    [SpineAnimation] public string idleAnimation = "idle";
    [SpineAnimation] public string walkAnimation = "walk";
    [Tooltip("元の絵が向いている方向（右向きなら 1、左向きなら -1）")]
    public int artFacing = 1;
    [Tooltip("歩きアニメの速さを、移動の速さに合わせる")]
    public bool scaleWalkSpeed = true;
    [Tooltip("止まる／歩くの切り替えをなめらかにする秒数")]
    public float mixDuration = 0.15f;
    [Tooltip("ゲームでは見せないスロット（Spine で非表示にしていたもの）")]
    public string[] hiddenSlots = { "scissors_open", "scissors_close" };

    string current;
    int facing = 1;

    void Awake()
    {
        if (skeletonAnimation == null) skeletonAnimation = GetComponentInChildren<SkeletonAnimation>();
    }

    void Start()
    {
        SpineHiddenSlots.Apply(skeletonAnimation, hiddenSlots);
        if (skeletonAnimation != null && skeletonAnimation.GetComponent<LanternGlow>() == null)
            skeletonAnimation.gameObject.AddComponent<LanternGlow>();   // ランタンをぽわっと光らせる
    }

    public override void SetMotion(float speed01, int dir)
    {
        if (skeletonAnimation == null || skeletonAnimation.AnimationState == null) return;
        string next = speed01 > 0.05f ? walkAnimation : idleAnimation;
        if (next != current && !string.IsNullOrEmpty(next))
        {
            var entry = skeletonAnimation.AnimationState.SetAnimation(0, next, true);
            if (entry != null && current != null) entry.MixDuration = mixDuration;
            current = next;
        }
        if (scaleWalkSpeed) skeletonAnimation.timeScale = next == walkAnimation ? Mathf.Max(0.6f, speed01) : 1f;
        if (dir != 0) facing = dir;
        skeletonAnimation.Skeleton.ScaleX = facing * artFacing;
    }
}
