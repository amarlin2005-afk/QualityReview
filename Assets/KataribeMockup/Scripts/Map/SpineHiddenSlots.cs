using Spine.Unity;

/// <summary>
/// Spine の目のアイコン（非表示）は書き出し後のゲームでは効かないので、
/// 指定したスロット（例：scissors_open / scissors_close）の初期の絵を外して、見えないようにする。
/// </summary>
public static class SpineHiddenSlots
{
    public static readonly string[] Default = { "scissors_open", "scissors_close" };

    public static void Apply(SkeletonAnimation anim, string[] slots)
    {
        if (anim == null || slots == null) return;
        var skeleton = anim.Skeleton;
        if (skeleton == null) return;
        foreach (var name in slots)
        {
            if (string.IsNullOrEmpty(name)) continue;
            var sd = skeleton.Data.FindSlot(name);
            if (sd != null) sd.AttachmentName = null;   // 初期の姿勢で絵を持たない
        }
        skeleton.SetupPoseSlots();
    }
}
