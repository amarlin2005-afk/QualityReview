using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 1つのステージの設定。Project で右クリック → Create → リズムゲーム → Stage Config で作る。
/// メロディ編とハーモニー編は、これを2つ作って譜面と音源を変えるだけ。
/// </summary>
[CreateAssetMenu(menuName = "リズムゲーム/Stage Config", fileName = "Stage")]
public class StageConfig : ScriptableObject
{
    public enum Mode { Performer, Conductor }

    [Header("ステージ")]
    public string stageTitle = "STAGE 1　メロディ編";
    [Tooltip("Performer＝演奏家モード（譜面をなぞる）／Conductor＝指揮者モード")]
    public Mode mode = Mode.Performer;
    [Tooltip("このステージで取り戻すパートの名前")]
    public string partName = "メロディ";

    [Header("画面に出す文章")]
    [Tooltip("ステージの最初に出す操作説明")]
    [TextArea(3, 8)] public string howToPlay =
        "精霊が書いたお手本を覚えて、なぞって演奏しよう\n" +
        "左スティック：ペンの高さ（上・中・下）\n" +
        "A / L / R：ノートを叩く（長いノートは押しっぱなし）\n" +
        "Start：ポーズ";
    [Tooltip("リザルトで出す、解放のことば")]
    [TextArea(2, 4)] public string unlockMessage = "メロディが戻ってきた";

    [Header("譜面と音")]
    [Tooltip("演奏家モードの譜面（テキスト）。指揮者モードでは合図の譜面")]
    public TextAsset chart;
    [Tooltip("プレイヤーが演奏するパートの音源（wav）")]
    public AudioClip playerPart;
    [Range(0f, 1f)] public float playerPartVolume = 1f;
    [Tooltip("伴奏として一緒に流す音源（wav）。曲の頭から同じ長さで書き出したもの")]
    public List<AudioClip> accompaniment = new List<AudioClip>();
    [Range(0f, 1f)] public float accompanimentVolume = 0.8f;

    [Header("テンポ")]
    public float bpm = 160f;
    public int beatsPerMeasure = 3;
    [Tooltip("音源の中で、最初の小節の1拍目が鳴る時間（秒）")]
    public float firstBeatTime = 0f;
}
