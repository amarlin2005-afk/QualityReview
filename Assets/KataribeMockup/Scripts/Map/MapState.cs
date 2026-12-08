using UnityEngine;

/// <summary>
/// クリア回数の保存（PlayerPrefs：アプリを閉じても残る）。
/// </summary>
public static class ClearCountStore
{
    static string Key(string stageId) => "Melomony.ClearCount." + (string.IsNullOrEmpty(stageId) ? "stage01" : stageId);

    public static int Get(string stageId) => PlayerPrefs.GetInt(Key(stageId), 0);

    public static int Increment(string stageId)
    {
        int v = Get(stageId) + 1;
        PlayerPrefs.SetInt(Key(stageId), v);
        PlayerPrefs.Save();
        return v;
    }

    public static void Reset(string stageId)
    {
        PlayerPrefs.DeleteKey(Key(stageId));
        PlayerPrefs.Save();
    }
}

/// <summary>
/// マップからステージへ行って戻ってくる間だけ覚えておくこと（戻る場所など）。
/// </summary>
public static class MapReturnState
{
    public static bool HasPosition;
    public static Vector2 Position;
    /// <summary>初めてクリアして戻ってきたステージ（マップで色づくアニメーションを見せる）</summary>
    public static string JustClearedStageId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        HasPosition = false;
        Position = Vector2.zero;
        JustClearedStageId = null;
    }
}

/// <summary>
/// 画面が切り替わった直後に、押しっぱなしのボタンで次の決定が起きないようにする。
/// Wait() を呼んだら、決定・戻るのボタンを一度離すまで Ready が false。
/// </summary>
public class InputGate
{
    bool waiting;
    float until;

    public void Wait(float minSeconds = 0.15f)
    {
        waiting = true;
        until = Time.unscaledTime + minSeconds;
    }

    public bool Ready
    {
        get
        {
            if (!waiting) return true;
            if (Time.unscaledTime < until || MapInput.AnyButtonHeld()) return false;
            waiting = false;
            return true;
        }
    }
}

/// <summary>
/// マップ用の入力（リズムゲームと同じく、ゲームパッドとキーボードを直接読む）。
/// </summary>
public static class MapInput
{
    public static Vector2 Move()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        Vector2 v = Vector2.zero;
        if (gp != null)
        {
            v = gp.leftStick.ReadValue();
            if (gp.dpad.left.isPressed) v.x = -1f;
            if (gp.dpad.right.isPressed) v.x = 1f;
            if (gp.dpad.up.isPressed) v.y = 1f;
            if (gp.dpad.down.isPressed) v.y = -1f;
        }
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x = -1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x = 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y = 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y = -1f;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    public static bool Confirm()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return (gp != null && GamepadLayout.Confirm(gp).wasPressedThisFrame) ||
               (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame));
    }

    public static bool Back()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return (gp != null && GamepadLayout.Back(gp).wasPressedThisFrame) ||
               (kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));
    }

    /// <summary>ダッシュ：B（Switch の下のボタン）か Shift を押している</summary>
    public static bool DashHeld()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return (gp != null && GamepadLayout.Back(gp).isPressed) ||
               (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed));
    }

    public static bool AnyButtonHeld()
    {
        var gp = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return (gp != null && (gp.buttonSouth.isPressed || gp.buttonEast.isPressed)) ||
               (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.backspaceKey.isPressed || kb.escapeKey.isPressed));
    }
}
