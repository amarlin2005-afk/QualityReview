using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ゲーム全体の設定（ステージの順番・シーン名・完成曲・マエストロランク）。
/// Project で右クリック → Create → リズムゲーム → Game Setup で1つだけ作る。
/// </summary>
[CreateAssetMenu(menuName = "リズムゲーム/Game Setup", fileName = "GameSetup")]
public class GameSetup : ScriptableObject
{
    [Header("タイトル")]
    public string gameTitle = "（仮）音を取り戻す街";
    [TextArea(1, 3)] public string subtitle = "精霊たちと、忘れられた音楽を取り戻そう";
    [Tooltip("タイトル画面の画像（空なら文字だけ）")]
    public Texture2D titleImage;

    [Header("ステージ（遊ぶ順番に並べる）")]
    public List<StageConfig> stages = new List<StageConfig>();

    [Header("シーン名（File → Build Profiles → Scene List に4つとも入れること）")]
    public string menuScene = "Menu";
    public string performerScene = "Performer";
    public string conductorScene = "Conductor";
    public string resultScene = "Result";

    [Header("完成曲（最後のリザルトで、全部のパートを同時に流す）")]
    public List<AudioClip> completedSong = new List<AudioClip>();
    [Range(0f, 1f)] public float completedSongVolume = 0.9f;

    [Header("マエストロランク（名前と、そのランクになる経験値。同じ数だけ並べる）")]
    public string[] rankNames = { "見習い", "奏者", "首席奏者", "指揮者", "マエストロ" };
    public int[] rankExp = { 0, 250, 550, 900, 1250 };

    [Header("展示")]
    [Tooltip("メニューで何秒操作がなければ、記録を消してタイトルに戻るか")]
    public float idleReturnSec = 90f;
}
