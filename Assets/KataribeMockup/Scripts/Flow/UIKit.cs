using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 仮の画面づくり（OnGUI）の道具。座標は 1920×1080 で考えて、画面の大きさに合わせて拡大する。
/// あとで本番の画像に差し替えるまでのつなぎ。
/// </summary>
public static class UIKit
{
    public static readonly Color Ink = new Color(0.08f, 0.09f, 0.11f);
    public static readonly Color Paper = new Color(0.98f, 0.97f, 0.95f);
    public static readonly Color Gold = new Color(0.88f, 0.64f, 0.13f);
    public static readonly Color Blue = new Color(0.12f, 0.31f, 0.55f);
    public static readonly Color Sub = new Color(0.42f, 0.44f, 0.50f);
    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f);

    public static float S => Screen.height / 1080f;

    /// <summary>1920×1080 の座標を、画面の座標に（横に長い画面では真ん中に寄せる）</summary>
    public static Rect R(float x, float y, float w, float h)
    {
        float s = S;
        float ox = (Screen.width - 1920f * s) * 0.5f;
        return new Rect(ox + x * s, y * s, w * s, h * s);
    }

    public static Rect Full => new Rect(0, 0, Screen.width, Screen.height);

    static Texture2D white;
    static Texture2D White
    {
        get
        {
            if (white == null)
            {
                white = new Texture2D(1, 1);
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            return white;
        }
    }

    public static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, White);
        GUI.color = old;
    }

    public static GUIStyle Style(int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
    {
        var st = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(size * S),
            alignment = anchor,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            wordWrap = true,
            richText = false
        };
        st.normal.textColor = color;
        return st;
    }

    public static void Label(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
        => GUI.Label(r, text, Style(size, color, anchor, bold));

    /// <summary>縦に並んだ選択肢。選んでいる行に印を付け、使えない行は薄くする</summary>
    public static void Menu(float x, float y, float w, string[] items, int selected, bool[] disabled = null, float rowH = 84f)
    {
        for (int i = 0; i < items.Length; i++)
        {
            var r = R(x, y + i * rowH, w, rowH - 10f);
            bool off = disabled != null && i < disabled.Length && disabled[i];
            if (i == selected) Fill(r, new Color(Ink.r, Ink.g, Ink.b, 0.9f));
            var col = i == selected ? Paper : off ? new Color(Sub.r, Sub.g, Sub.b, 0.6f) : Ink;
            Label(R(x + 30f, y + i * rowH, w - 60f, rowH - 10f), (i == selected ? "▶  " : "　 ") + items[i], 34, col, TextAnchor.MiddleLeft);
        }
    }

    /// <summary>画面の真ん中に出すカード（操作説明・ポーズなど）</summary>
    public static void Card(float w, float h, out float x, out float y)
    {
        Fill(Full, Dim);
        x = (1920f - w) * 0.5f;
        y = (1080f - h) * 0.5f;
        Fill(R(x, y, w, h), Paper);
        Fill(R(x, y, w, 8f), Ink);
    }
}

/// <summary>メニュー用のゲームパッド／キーボード入力（倒しっぱなしで続けて動く）</summary>
public class MenuNav
{
    int lastDir;
    float repeatAt;

    public int Move;        // -1＝上、1＝下
    public bool Confirm, Back, Pause;
    public bool AnyInput;

    public void Read()
    {
        Move = 0;
        Confirm = Back = Pause = false;
        var gp = Gamepad.current;
        var kb = Keyboard.current;

        float y = 0f;
        bool stickMoved = false;
        if (gp != null)
        {
            y = gp.leftStick.ReadValue().y;
            stickMoved = gp.leftStick.ReadValue().magnitude > 0.5f || gp.rightStick.ReadValue().magnitude > 0.5f;
            if (gp.dpad.up.isPressed) y = 1f;
            if (gp.dpad.down.isPressed) y = -1f;
            Confirm |= GamepadLayout.Confirm(gp).wasPressedThisFrame;
            Back |= GamepadLayout.Back(gp).wasPressedThisFrame;
            Pause |= gp.startButton.wasPressedThisFrame;
        }
        if (kb != null)
        {
            if (kb.upArrowKey.isPressed || kb.wKey.isPressed) y = 1f;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed) y = -1f;
            Confirm |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            Back |= kb.backspaceKey.wasPressedThisFrame;
            Pause |= kb.escapeKey.wasPressedThisFrame;
        }

        int dir = y > 0.5f ? -1 : y < -0.5f ? 1 : 0;
        if (dir == 0) lastDir = 0;
        else if (dir != lastDir)
        {
            lastDir = dir;
            repeatAt = Time.unscaledTime + 0.4f;
            Move = dir;
        }
        else if (Time.unscaledTime >= repeatAt)
        {
            repeatAt = Time.unscaledTime + 0.15f;
            Move = dir;
        }
        AnyInput = Move != 0 || Confirm || Back || Pause || stickMoved || (kb != null && kb.anyKey.wasPressedThisFrame);
    }
}
