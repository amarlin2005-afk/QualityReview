using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// コントローラーの「決定」「もどる」をどのボタンにするか。
/// Switch 仕様：右のボタン（A）で決定、下のボタン（B）でもどる。
/// Xbox／PS 仕様にしたいときは nintendo を false にする（下のボタンで決定）。
/// </summary>
public static class GamepadLayout
{
    public static bool nintendo = true;

    public static ButtonControl Confirm(Gamepad gp) => nintendo ? gp.buttonEast : gp.buttonSouth;
    public static ButtonControl Back(Gamepad gp) => nintendo ? gp.buttonSouth : gp.buttonEast;
}
