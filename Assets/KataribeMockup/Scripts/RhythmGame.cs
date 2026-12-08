using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 語り部リズムゲーム：ゲーム性モックアップ
///
/// 2小節で1セット：
///   ① お手本の小節 … 紙は止まったまま。青の羽ペン（と水色の小節線）が黒い線から右へ進み、ノートを書いていく
///   ② プレイの小節 … 書かれたノートと青の羽ペンが左へ流れ、黄色（プレイヤー）が黒い線でなぞる。
///                     小節の終わりに水色の線が黒い線に重なって合流 → また①へ
///
/// 操作：左スティックのY＝黄色の羽ペンの高さ（連続）／A＝ノート（ロングは押しっぱなし）／Start＝リスタート
/// キーボード：W/S（↑/↓）＝高さ、Space＝A、R＝リスタート
///
/// 使い方：空の GameObject にこのスクリプトを付けて再生するだけ（カメラや線は自動で作る）
/// </summary>
public class RhythmGame : MonoBehaviour
{
    enum Judge { Perfect, Good, Miss }

    class NoteView
    {
        public NoteData data;
        public GameObject go;
        public LineRenderer outer, inner;
        public SpriteRenderer flower;   // 単発ノート：手描きの花（2枚をパラパラ切り替える）／ロング：始点の花
        public SpriteRenderer capEnd;   // ロング：終点の花（書き終わったら出る）
        public int phase;
        public float vanishAt = -1f;    // 判定後、花が消え始めた時刻（-1＝まだ）
        public bool vanishGrow;         // 消えるときに少し大きくなる（Perfect / Good）
        public Vector3 flowerScale, capScale;
        public Color judgeColor;
        public float[] sampleBeats;
        public Vector3[] samplePts;
        public double measureStart, hitTime, endTime;
        public bool judged, fullyDrawn;
        public float drawnBeat;    // 青の羽ペンがどこまで書いたか（ロング）
        public float[] cumLen;     // 始点からの線の長さ（ロング）
        public float holdOk, holdTotal;
        public bool headDone;
        public float headVanishAt;
        public Vector3 headScale;           // ロング：始点のタイミング判定をしたか
        public int headJudge = -1;      // 0 Perfect / 1 Good / 2 Miss
        public double releaseTime = -1; // ロング：終点の手前で離した時刻
    }

    class MeasureGroup
    {
        public int index;          // 通し番号（ループしても増え続ける）＝紙の上の位置（小節単位）
        public float maxBeat;      // いちばん後ろのノートの拍（3を超えると次の小節にはみ出す）
        public Transform root;
        public List<NoteView> notes = new List<NoteView>();
    }

    [Header("譜面（空なら内蔵のサンプル譜面）")]
    public TextAsset chartFile;
    public bool loop = true;

    [Header("曲（空ならメトロノームだけ）")]
    public AudioClip music;
    [Tooltip("曲ファイルの中で、最初の小節の1拍目が鳴る時間（秒）。ズレていたらここで合わせる")]
    public float firstBeatTime = 0.02f;
    [Range(0f, 1f)] public float musicVolume = 1f;
    [Tooltip("伴奏として一緒に流す音源（曲の頭から同じ長さで書き出したもの）")]
    public List<AudioClip> accompaniment = new List<AudioClip>();
    [Range(0f, 1f)] public float accompanimentVolume = 0.8f;
    [Tooltip("曲と一緒にメトロノームも鳴らす（ズレの確認用）")]
    public bool metronomeWithMusic = false;
    [Tooltip("メトロノームの音量（0〜1）")]
    [Range(0f, 1f)] public float metronomeVolume = 0.3f;

    [Header("ステージの流れ")]
    [Tooltip("お手本を書く存在の呼び名（画面の表示に使う）")]
    public string teacherName = "精霊";
    [Tooltip("始める前に操作説明のカードを出し、A で始める")]
    public bool showIntroCard = true;
    public string stageTitle = "STAGE 1　メロディ編";
    [TextArea(3, 8)] public string howToPlay =
        "精霊が書いたお手本を覚えて、なぞって演奏しよう\n" +
        "左スティック：ペンの高さ（上・中・下）\n" +
        "A / L / R：ノートを叩く（長いノートは押しっぱなし）\n" +
        "Start：ポーズ";
    [Tooltip("このシーンだけを直接再生して、ステージの流れごと確かめるとき用（ふだんは空でよい）")]
    public GameSetup testSetup;
    public int testStage = 0;
    [Tooltip("曲が終わってから FINISH を出し、リザルトへ移るまでの秒数")]
    public float finishSeconds = 1.8f;

    [Header("テンポ")]
    public float bpm = 160f;
    public int beatsPerMeasure = 3;

    [Header("レイアウト（ワールド座標・スケッチに合わせた値）")]
    public float blackLineX = -5.8f;
    public float measureLength = 11.5f;   // 黒い線 → 水色の線 の距離 = 1小節
    public float playYMin = -3.4f;        // 高さ 0.0 の位置
    public float playYMax = -0.1f;        // 高さ 1.0 の位置
    public float paperTopY = 0.5f;
    public float paperBottomY = -4.0f;

    [Header("判定（秒 / 高さは 0〜1 の差）")]
    public float perfectTime = 0.06f;
    public float goodTime = 0.13f;
    public float perfectHeight = 0.10f;
    public float goodHeight = 0.20f;
    public float holdTolerance = 0.15f;
    [Range(0f, 1f)] public float holdPerfectRatio = 0.9f;
    [Range(0f, 1f)] public float holdGoodRatio = 0.6f;
    [Tooltip("押すのが遅れて判定される場合はプラスに")]
    public float inputOffsetMs = 0f;

    public enum StickMode { Velocity, Position, Delta }

    [Header("操作")]
    [Tooltip("Delta＝倒した分だけ動いて戻る（倍率つき）／Velocity＝傾きで動く向きと速さ／Position＝傾き＝高さ")]
    public StickMode stickMode = StickMode.Delta;
    [Tooltip("Deltaモード：倒した量に対する動く量の倍率。1で中央→端に倒すと高さが半分ぶん動く、2で全体ぶん")]
    [Range(0.5f, 4f)] public float deltaGain = 1.5f;
    [Tooltip("Deltaモード：これより小さいスティックの揺れは無視する（スティックの値 -1〜1 に対して）")]
    [Range(0f, 0.1f)] public float deltaJitter = 0.03f;
    [Tooltip("速度モード：いっぱいに倒したときの速さ（1秒あたりの高さ。1.0で下から上まで1秒）")]
    public float penSpeed = 1.2f;
    [Tooltip("速度モード：倒し具合と速さのカーブ。1＝比例、2＝少し倒したときはよりゆっくり")]
    [Range(1f, 3f)] public float speedCurve = 1.5f;
    [Tooltip("速度モード：これより小さい傾きは「その場にとどまる」。これを超えた分だけ動く")]
    [Range(0f, 0.6f)] public float stickDeadzone = 0.25f;
    [Tooltip("速度モード：手を離したら真ん中へ戻る")]
    public bool returnToCenter = true;
    [Tooltip("速度モード：これより小さい傾きは「手を離している」とみなして真ん中へ戻す（スティックの静止時のずれより少し大きく）")]
    [Range(0f, 0.3f)] public float returnZone = 0.08f;
    [Tooltip("速度モード：真ん中へ戻るまでの時間の目安（秒）。大きいほどゆっくり戻る")]
    public float returnTime = 0.35f;
    public bool invertStick = false;
    [Tooltip("L / R（LB / RB）でもノートを叩ける")]
    public bool shoulderButtons = true;
    [Tooltip("ZL / ZR（LT / RT）でもノートを叩ける")]
    public bool triggerButtons = false;
    [Tooltip("対数カーブの強さ。0＝まっすぐ、4前後＝真ん中が敏感で端がゆるやか、10以上＝かなり強い")]
    [Range(0f, 20f)] public float stickLogCurve = 4f;
    [Tooltip("これより小さいスティックの揺れは無視する（高さ0〜1に対して）。0.02〜0.05くらい")]
    [Range(0f, 0.1f)] public float jitterFilter = 0.03f;
    [Tooltip("羽ペンがスティックに追いつくまでの時間（秒）。0でそのまま、0.08前後でぬるっと、0.15以上でふわっと")]
    [Range(0f, 0.3f)] public float stickSmoothing = 0.1f;
    [Tooltip("羽ペンの最高速度（1秒で動ける高さ。0で無制限）。小さくすると重たい筆の感じに")]
    public float maxPenSpeed = 0f;

    [Header("ロングノートの吸着")]
    [Tooltip("Aを押していて、線と逆向きに倒していなければ、線に完全に吸い付いて追従する")]
    public bool longNoteMagnet = true;
    [Tooltip("オン：Aを押していれば、距離や向きに関係なく線を自動で追いかける（離すまで外れない）")]
    public bool longAutoFollow = true;
    [Tooltip("自動追従のとき、線が上がる所は上、下がる所は下にスティックを倒している間だけ追いかける")]
    public bool longRequireDirection = true;
    [Tooltip("「倒している」とみなすスティックの傾き（向きの判定だけに使う）")]
    [Range(0.05f, 0.6f)] public float directionThreshold = 0.15f;
    [Tooltip("向きが合わないフレームがこの数を超えたら自動追従が外れる（60fpsなら 15＝0.25秒）")]
    [Range(0, 60)] public int longGraceFrames = 15;
    [Tooltip("坂の向きが切り替わる前後、何拍ぶんは「次の向き／前の向き」に倒していてもOKにするか")]
    [Range(0f, 1f)] public float directionSwitchWindow = 0.25f;
    [Tooltip("この距離まで近づくと吸い付く（高さ0〜1の差）")]
    [Range(0f, 0.5f)] public float magnetRange = 0.2f;
    [Tooltip("線が「平ら」とみなす傾き（1拍あたりの高さ変化）。平らな所はスティックを大きく外へ倒さなければOK")]
    public float flatSlope = 0.15f;
    [Tooltip("逆向きに倒しても、この秒数までは吸着を保つ")]
    public float magnetGrace = 0.15f;
    [Tooltip("吸い付くまでの時間（秒）。0.05〜0.15くらい。吸い付いた後は線に完全に乗って動く")]
    public float magnetSnapTime = 0.1f;
    [Tooltip("オン：一度吸い付いたら、Aを離すまで線から外れない／オフ：向きが逆のままだと外れる")]
    public bool magnetKeepUntilRelease = true;

    [Header("ノートの高さへの吸着（タップ／ロングの始点）")]
    [Tooltip("次に来るノートの高さに近づくと、その高さに吸い付いて止まる")]
    public bool noteMagnet = true;
    [Tooltip("この距離まで近づくと吸い付く（高さ0〜1の差）")]
    [Range(0f, 1f)] public float noteMagnetRange = 0.3f;
    [Tooltip("これより強くスティックを倒すと吸着から抜ける（0〜1。Velocityモードでは閾値の外側の倒し具合）")]
    [Range(0.1f, 1f)] public float noteMagnetBreak = 0.9f;
    [Tooltip("強く倒し続けてから抜けるまでの時間（秒）。長いほど吸着が強い")]
    public float noteMagnetBreakTime = 0.25f;
    [Tooltip("次のノートから遠いとき、そこへ向かう速さを最大で何倍にするか（Velocityモード）")]
    [Range(1f, 5f)] public float farSpeedBoost = 2.5f;
    [Tooltip("ノートの時間までに届くよう、必要なら自動で速くする（Velocityモード）")]
    public bool arriveInTime = true;
    [Tooltip("吸い付く速さ（秒）。小さいほどピタッと")]
    public float noteMagnetSnapTime = 0.06f;
    [Tooltip("何秒先のノートまで吸着の対象にするか")]
    public float noteMagnetLookahead = 1.5f;

    [Header("タップは3段階・ロングは連続")]
    [Tooltip("オン：タップノートの高さは3段階。ペンもスティックで 下／真ん中／上 の3か所を行き来する。ロングをなぞる間だけ連続で動く")]
    public bool tapLevels = true;
    [Tooltip("3段階の高さ（下・真ん中・上）。譜面のタップの高さは、いちばん近い段にそろえられる")]
    public float[] levels = { 0.2f, 0.5f, 0.8f };

    [Header("開始前のデモ（これから起こる動きを、2小節ぶんくり返して見せる）")]
    public bool introDemo = true;
    [Tooltip("デモに使う小節（1から数える）。0 なら自動：単発だけの小節と、ロングと単発がまざった小節を1つずつ")]
    public int demoMeasureA = 0, demoMeasureB = 0;
    [Tooltip("デモ中もメトロノームを鳴らす")]
    public bool demoMetronome = false;

    [Header("コンボ（語り部の線の右の余白に、大きな数字と COMBO）")]
    public bool showComboBig = true;
    [Tooltip("この数から表示する")]
    public int comboMinToShow = 2;
    [Tooltip("数字の大きさ（1080p のときのピクセル）")]
    public int comboFontSize = 150;
    public Color comboColor = new Color(60f / 255f, 50f / 255f, 50f / 255f, 0.9f);
    [Tooltip("オン：横の位置は、語り部の線の右端と画面の右端の真ん中に自動で置く")]
    public bool comboAutoX = true;
    [Tooltip("表示の中心（ワールド座標）。横は Combo Auto X がオフのときだけ使う")]
    public float comboX = 7f;
    public float comboY = -1.75f;

    [Header("レーンの線（楽譜の五線のように、ノーツが乗る線）")]
    public bool showLaneLines = true;
    [Tooltip("紙の端のフレームと同じ茶色を、少し透かした色")]
    public Color laneLineColor = new Color(60f / 255f, 50f / 255f, 50f / 255f, 0.35f);
    public float laneLineWidth = 0.04f;
    [Tooltip("これ以上倒すと上（下）の段へ。離すと真ん中に戻る")]
    [Range(0.1f, 0.9f)] public float levelThreshold = 0.4f;
    [Tooltip("段から段へ移る時間（秒）。0でパッと移る")]
    public float levelMoveTime = 0.05f;

    [Header("インクが薄れる（覚えて演奏する）")]
    [Tooltip("語り部が書いたノートが、黒い線に届く前に薄れて消える。叩くと色づいて戻る")]
    public bool fadingInk = true;
    [Tooltip("叩く何小節前から薄れ始めるか（書かれてから叩くまでは、いつもちょうど1小節）")]
    [Range(0f, 1f)] public float fadeStartBefore = 0.6f;
    [Tooltip("叩く何小節前に見えなくなるか。0にすると叩く瞬間に消える（いちばんやさしい）")]
    [Range(0f, 1f)] public float invisibleBefore = 0.25f;
    [Tooltip("消えきったときの濃さ。0＝完全に見えない、0.1〜0.2＝うっすら残る（やさしい）")]
    [Range(0f, 1f)] public float inkMinAlpha = 0f;
    [Tooltip("黒い線を越えてから、もとの濃さに戻るまでの時間（秒）。0でパッと戻る")]
    public float reappearTime = 0.08f;
    [Tooltip("見えないノートへの高さの吸着の強さ（範囲の倍率）。1＝見えているときと同じ、0＝吸着しない")]
    [Range(0f, 1f)] public float fadedMagnetScale = 0.5f;

    public enum ImageFit { Cover, Contain, Stretch }

    [Header("上の空きスペースの画像（仮のゲームイメージ）")]
    [Tooltip("譜面の上の白いスペースに表示する画像。空なら何も出さない")]
    public Texture2D topImage;
    [Tooltip("判定を文字（Perfect など）で画面上に出す。判定の画像（JudgeImages）を使うときはオフ")]
    public bool showJudgeText = true;
    [Tooltip("Cover＝はみ出す分を切り取って隙間なく埋める／Contain＝全体が見えるように収める／Stretch＝引き伸ばす")]
    public ImageFit topImageFit = ImageFit.Cover;
    [Tooltip("画像の色味と透明度（白＝そのまま）")]
    public Color topImageTint = Color.white;
    [Tooltip("スペースの上下左右にあける余白（ワールド単位）")]
    public float topImageMargin = 0f;

    [Header("見た目")]
    public Color inkColor = new Color(0.02f, 0.05f, 0.02f);
    public Color paperColor = Color.white;
    public Color playerColor = new Color(0.88f, 0.65f, 0.15f);
    public Color narratorColor = new Color(60f / 255f, 50f / 255f, 50f / 255f);   // 紙の端のフレームと同じ茶色
    public Color barLineColor = new Color(60f / 255f, 50f / 255f, 50f / 255f, 0.6f);
    public Color perfectColor = new Color(0.95f, 0.68f, 0.10f);
    public Color goodColor = new Color(0.98f, 0.84f, 0.50f);
    public Color missColor = new Color(0.72f, 0.72f, 0.72f);
    public float tapRadius = 0.32f;
    [Header("単発ノートの見た目（Resources/Notes/Note_Flower_1, 2 … があれば花にする）")]
    public bool useFlowerNotes = true;
    [Tooltip("1秒に何回絵を切り替えるか")]
    public float noteFlipFps = 5f;
    [Tooltip("花の大きさ（元の丸の直径の何倍か）")]
    public float flowerNoteScale = 1.35f;
    Sprite[] noteFrames;
    bool noteFramesTried;

    [Header("成功したときのアニメーション（Resources/Effects/Hit_01… と HitMono_01…）")]
    public float hitEffectFps = 10f;
    [Tooltip("アニメーションの絵の横幅（ワールド単位）")]
    public float hitEffectWidth = 3.2f;
    [Tooltip("1枚目のキラキラの中心が、絵のどこにあるか（左下 0,0 〜 右上 1,1）")]
    public Vector2 hitEffectPivot = new Vector2(0.5f, 0.1908f);
    [Tooltip("判定のあと、花が消えるまでの秒数")]
    public float flowerVanishTime = 0.3f;
    [Tooltip("消えるときにどこまで大きくなるか")]
    public float flowerVanishScale = 1.25f;
    [Header("判定の効果音（Resources/SFX/SFX_Perfect・SFX_Good）")]
    [Range(0f, 1f)] public float hitSfxVolume = 0.6f;
    [Tooltip("Perfect の音だけの音量（全体の音量にかけ算）")]
    [Range(0f, 1f)] public float perfectSfxVolume = 0.45f;
    [Tooltip("Good の音だけの音量（全体の音量にかけ算）")]
    [Range(0f, 1f)] public float goodSfxVolume = 0.75f;
    AudioSource sfxSource;
    AudioClip sfxPerfect, sfxGood;
    bool sfxTried;

    void PlayHitSfx(Judge j)
    {
        if (demoMode || j == Judge.Miss) return;   // デモ中は鳴らさない
        if (!sfxTried)
        {
            sfxPerfect = Resources.Load<AudioClip>("SFX/SFX_Perfect");
            sfxGood = Resources.Load<AudioClip>("SFX/SFX_Good");
            sfxTried = true;
        }
        var clip = j == Judge.Perfect ? sfxPerfect : sfxGood;
        if (clip == null) return;
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }
        sfxSource.PlayOneShot(clip, hitSfxVolume * (j == Judge.Perfect ? perfectSfxVolume : goodSfxVolume));
    }

    [Tooltip("画面上の確認用の文字（お手本のターン・小節・Perfect/Good/Miss の数）を出す")]
    public bool showDebugHud = false;
    [Tooltip("成功アニメーションの最後のコマの絵が、アニメーションの絵のどこにあるか（左下 0,0 〜 右上 1,1）")]
    public Vector2 hitEffectEndPoint = new Vector2(0.587f, 0.92f);

    /// <summary>成功アニメーションが終わるまでの秒数</summary>
    public float HitEffectDuration
    {
        get
        {
            if (!hitTried) { hitColor = LoadHit("Hit"); hitMono = LoadHit("HitMono"); hitTried = true; }
            int n = hitColor != null ? hitColor.Length : 6;
            return n / Mathf.Max(0.1f, hitEffectFps);
        }
    }

    /// <summary>成功アニメーションが最後にたどり着く場所（ワールド）。hitPos は叩いた場所</summary>
    public Vector3 HitEffectEnd(Vector3 hitPos)
    {
        if (!hitTried) { hitColor = LoadHit("Hit"); hitMono = LoadHit("HitMono"); hitTried = true; }
        float aspect = 655f / 400f;
        if (hitColor != null && hitColor.Length > 0) aspect = hitColor[0].rect.height / Mathf.Max(1f, hitColor[0].rect.width);
        float w = hitEffectWidth, h = w * aspect;
        return new Vector3(blackLineX + (hitEffectEndPoint.x - hitEffectPivot.x) * w,
                           hitPos.y + (hitEffectEndPoint.y - hitEffectPivot.y) * h, hitPos.z);
    }

    [Tooltip("ロングの帯を、始点・終点の花の中に入らないように切る半径（花の大きさの何倍か）")]
    public float longCapTrim = 0.38f;
    Sprite[] hitColor, hitMono;
    bool hitTried;
    class HitFx { public SpriteRenderer sr; public Sprite[] frames; public float start; }
    readonly List<HitFx> hitFx = new List<HitFx>();

    Sprite[] LoadHit(string prefix)
    {
        var list = new List<Sprite>();
        for (int i = 1; i <= 30; i++)
        {
            var tex = Resources.Load<Texture2D>($"Effects/{prefix}_{i:00}");
            if (tex == null) break;
            list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), hitEffectPivot, tex.width / Mathf.Max(0.01f, hitEffectWidth)));
        }
        return list.Count > 0 ? list.ToArray() : null;
    }

    void SpawnHit(Judge j, Vector3 pos, Transform parent)
    {
        if (!hitTried) { hitColor = LoadHit("Hit"); hitMono = LoadHit("HitMono"); hitTried = true; }
        var frames = j == Judge.Perfect ? hitColor : hitMono;
        if (frames == null) return;
        HitFx fx = null;
        foreach (var f in hitFx) if (f.sr == null || !f.sr.gameObject.activeSelf) { fx = f; break; }
        if (fx == null || fx.sr == null)
        {
            if (fx != null) hitFx.Remove(fx);
            fx = new HitFx { sr = new GameObject("HitFx").AddComponent<SpriteRenderer>() };
            fx.sr.sortingOrder = 8;
            hitFx.Add(fx);
        }
        fx.sr.transform.SetParent(parent, true);
        fx.sr.transform.position = pos;
        fx.sr.transform.localRotation = Quaternion.identity;
        fx.sr.transform.localScale = Vector3.one;
        fx.frames = frames;
        fx.sr.sprite = frames[0];
        fx.start = Time.time;
        fx.sr.gameObject.SetActive(true);
    }

    void UpdateHitFx()
    {
        foreach (var fx in hitFx)
        {
            if (fx.sr == null || !fx.sr.gameObject.activeSelf) continue;
            int i = Mathf.FloorToInt((Time.time - fx.start) * hitEffectFps);
            if (i >= fx.frames.Length) { fx.sr.gameObject.SetActive(false); continue; }
            fx.sr.sprite = fx.frames[i];
        }
    }

    /// <summary>判定したら花を消し始める。成功ならアニメーションも出す</summary>
    void StartVanish(NoteView n, Judge j)
    {
        var target = n.capEnd != null ? n.capEnd : n.flower;   // ロングは終点で判定
        if (target == null) return;
        // アニメーションは紙と一緒に流さず、プレイヤーの線（黒い線）の上で固定して再生する
        if (j != Judge.Miss)
        {
            var p = target.transform.position;
            SpawnHit(j, new Vector3(blackLineX, p.y, p.z), transform);
        }
        n.vanishAt = Time.time;
        n.vanishGrow = j != Judge.Miss;
        if (n.flower != null) n.flowerScale = n.flower.transform.localScale;
        if (n.capEnd != null) { n.capScale = n.capEnd.transform.localScale; n.capEnd.enabled = true; }
    }

    void UpdateVanish(NoteView n)
    {
        float u = Mathf.Clamp01((Time.time - n.vanishAt) / Mathf.Max(0.01f, flowerVanishTime));
        float e = 1f - (1f - u) * (1f - u);
        float k = n.vanishGrow ? Mathf.Lerp(1f, flowerVanishScale, e) : 1f;
        if (n.flower != null)
        {
            n.flower.transform.localScale = n.flowerScale * k;
            var c = n.flower.color; c.a = 1f - e; n.flower.color = c;
        }
        if (n.capEnd != null)
        {
            n.capEnd.transform.localScale = n.capScale * k;
            var c = n.capEnd.color; c.a = 1f - e; n.capEnd.color = c;
        }
        // ロングの帯も、花と一緒にフェードで消える
        if (n.data.type == NoteType.Long && n.outer != null)
        {
            Shapes.SetColor(n.outer, WithAlpha(n.judgeColor, n.judgeColor.a * (1f - e)));
            if (n.inner != null) Shapes.SetColor(n.inner, WithAlpha(paperColor, 1f - e));
        }
    }

    Sprite[] NoteFrames()
    {
        if (noteFramesTried) return noteFrames;
        noteFramesTried = true;
        var list = new List<Sprite>();
        for (int i = 1; i <= 8; i++)
        {
            var tex = Resources.Load<Texture2D>("Notes/Note_Flower_" + i);
            if (tex == null) break;
            list.Add(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width));
        }
        noteFrames = list.Count > 0 ? list.ToArray() : null;
        return noteFrames;
    }

    SpriteRenderer MakeNoteFlower(Transform parent, string name, Vector3 localPos, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.transform.localPosition = localPos;
        sr.sprite = noteFrames[0];
        sr.color = inkColor;
        sr.sortingOrder = order;
        float size = tapRadius * 2f * flowerNoteScale;   // 絵は1単位の正方形
        sr.transform.localScale = new Vector3(size, size, 1f);
        sr.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f));
        return sr;
    }

    void SetNoteColor(NoteView n, Color c)
    {
        if (n.vanishAt < 0f)
        {
            if (n.flower != null) n.flower.color = c;
            if (n.capEnd != null) n.capEnd.color = c;
        }
        if (n.outer != null) Shapes.SetColor(n.outer, c);
    }

    void LateUpdate()
    {
        UpdateHitFx();
        UpdateHeadVanish();
        foreach (var g in groups)
            foreach (var n in g.notes)
                if (n.vanishAt >= 0f && n.go.activeSelf) UpdateVanish(n);
        if (noteFrames == null || noteFrames.Length < 2) return;
        int f = Mathf.FloorToInt(Time.time * noteFlipFps);
        foreach (var g in groups)
            foreach (var n in g.notes)
                if (n.go.activeSelf)
                {
                    if (n.flower != null) n.flower.sprite = noteFrames[(f + n.phase) % noteFrames.Length];
                    if (n.capEnd != null) n.capEnd.sprite = noteFrames[(f + n.phase + 1) % noteFrames.Length];
                }
    }
    public float longWidth = 0.55f;

    // --- 状態 ---
    List<MeasureData> measures;
    readonly List<MeasureGroup> groups = new List<MeasureGroup>();
    Metronome metronome;
    AudioSource musicSource;
    readonly List<AudioSource> accSources = new List<AudioSource>();
    bool metronomeOn;

    enum Phase { Intro, Playing, Paused, Result }

    /// <summary>曲を最後まで終えたときに呼ばれる（StageSession が受け取る）。受け取る側がいなければ、今までどおり Result シーンへ</summary>
    public event Action<StageResult> StageFinished;
    /// <summary>ノーツを判定したとき（0＝Perfect、1＝Good、2＝Miss、プレイヤーの羽ペンの位置）</summary>
    public event Action<int, Vector3> NoteJudged;
    /// <summary>曲を始めたとき（やり直しも含む）</summary>
    public event Action SongStarted;
    /// <summary>譜面のノーツの数</summary>
    public int NoteCount { get; private set; }
    bool UsesFlow => GameProgress.InFlow || StageFinished != null;
    Phase phase = Phase.Playing;
    float finishStartedAt = -1f;
    bool reported;
    readonly MenuNav pauseNav = new MenuNav();
    int pauseSel;
    double pausedSongTime;
    double musicEndTime = double.MaxValue;
    Transform notesRoot;
    Transform yellowPen, bluePen, blueLine;
    readonly List<Vector3> buffer = new List<Vector3>();

    double songStartDsp, songTime, prevSongTime;
    // 進行表（譜面1周ぶん。小節ごとに「お手本の開始」と「プレイの開始」）
    double[] demoOff, playOff;
    double loopLen;
    int nextGroupIndex;
    bool noMoreMeasures;      // これ以上新しい小節を作らない（曲の終わり）
    double lastPlayEnd;       // 作った小節のうち、いちばん最後にプレイが終わる時間
    readonly List<Vector2> guideKeys = new List<Vector2>();   // 青の羽ペンの道筋（x＝通しの拍）
    float paperScroll, penPaper, penH = 0.5f;                 // 紙の流れ・青の羽ペンの位置（小節単位）
    bool demoActive, playActive;
    int hudMeasureIndex = -1;
    bool finished, hasGamepad;
    float playerH = 0.5f;
    float playerVelocity, moveTarget = 0.5f, stickFiltered = 0.5f;
    float inputDir;              // スティックで動かそうとしている向き（-1〜1）
    bool magnetLocked;
    float stickDirSign;
    float stickValue;            // スティックの上下の値（キーボード含む、-1〜1）
    float levelVelocity;
    int magnetMissFrames;
    float magnetOffset, magnetOffsetVel;   // 吸い付いた瞬間の線とのずれ（なめらかに0へ縮める）
    float penScale = 1f;
    float deltaStick, deltaStickPrev;
    float rawStickSign = 1f;            // 生のスティック値の上下の向き（自動で判定）
    float freeTarget;                  // 吸着がなかった場合にスティックが向かわせたい高さ
    NoteView noteMagnetNote, noteMagnetEscaped;
    float noteMagnetBreakTimer;   // Deltaモード用：揺れを除いたスティック値
    float magnetMissTimer;
    bool holdActive, holdOnTrack;

    int perfect, good, miss, combo, maxCombo;
    string lastJudgeText = "", lastJudgeDetail = "";
    Color lastJudgeColor = Color.black;
    float lastJudgeTime = -10f;

    float BeatSec => 60f / bpm;
    float MeasureSec => BeatSec * beatsPerMeasure;
    float H(float h) => Mathf.Lerp(playYMin, playYMax, h);
    float BeatToX(float beat) => beat / beatsPerMeasure * measureLength;

    // ------------------------------------------------------------------ setup

    void Start()
    {
        ApplyStageConfig();
        SetupCamera();
        BuildStage();
        metronome = GetComponent<Metronome>();
        if (metronome == null) metronome = gameObject.AddComponent<Metronome>();
        metronome.volume = metronomeVolume;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.hideFlags = HideFlags.HideInInspector;
        foreach (var c in accompaniment)
        {
            if (c == null) continue;
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.hideFlags = HideFlags.HideInInspector;
            a.clip = c;
            accSources.Add(a);
        }

        string text = chartFile != null ? chartFile.text : DefaultChart;
        measures = Chart.Parse(text, beatsPerMeasure);
        if (tapLevels && levels != null && levels.Length > 0)
        {
            // タップの高さを、いちばん近い段にそろえる
            foreach (var m in measures)
                foreach (var n in m.notes)
                    if (n.type == NoteType.Tap)
                        n.points[0] = new Vector2(n.points[0].x, NearestLevel(n.points[0].y));
        }
        Debug.Log($"[譜面] {measures.Count} 小節を読み込みました");
        NoteCount = 0;
        foreach (var m in measures) NoteCount += m.notes.Count;

        if (showIntroCard)
        {
            phase = Phase.Intro;   // 操作説明を出して、A で始める
            if (introDemo) StartDemo();   // その間、譜面ではお手本の動きをくり返し見せる
        }
        else StartSong();
    }

    /// <summary>メニューから来たときは、ステージの設定（譜面・音源・テンポ）を使う</summary>
    void ApplyStageConfig()
    {
        if (!GameProgress.InFlow && testSetup != null)
        {
            GameProgress.Setup = testSetup;
            GameProgress.CurrentStage = testStage;
        }
        var cfg = GameProgress.Current;
        if (cfg == null || cfg.mode != StageConfig.Mode.Performer) return;
        if (cfg.chart != null) chartFile = cfg.chart;
        music = cfg.playerPart;
        musicVolume = cfg.playerPartVolume;
        accompaniment = new List<AudioClip>(cfg.accompaniment);
        accompanimentVolume = cfg.accompanimentVolume;
        bpm = cfg.bpm;
        beatsPerMeasure = cfg.beatsPerMeasure;
        firstBeatTime = cfg.firstBeatTime;
        stageTitle = cfg.stageTitle;
        if (!string.IsNullOrEmpty(cfg.howToPlay)) howToPlay = cfg.howToPlay;
        loop = false;   // ステージは1回きり
    }

    void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = paperColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);
    }

    void BuildStage()
    {
        var stage = new GameObject("Stage").transform;

        // 紙の上の線と、下の黒い地面
        Shapes.CreateSegment(stage, "PaperTop", new Vector3(-20f, paperTopY), new Vector3(20f, paperTopY), inkColor, 0.06f, 1);
        Shapes.CreateSegment(stage, "Floor", new Vector3(-20f, paperBottomY - 1.5f), new Vector3(20f, paperBottomY - 1.5f), inkColor, 3f, 1);

        // 黒い判定ラインと目盛り（高さ 0 / 0.5 / 1）
        Shapes.CreateSegment(stage, "JudgeLine", new Vector3(blackLineX, paperTopY), new Vector3(blackLineX, paperBottomY), inkColor, 0.14f, 3);
        foreach (float h in (tapLevels && levels != null && levels.Length > 0 ? levels : new[] { 0f, 0.5f, 1f }))
            Shapes.CreateSegment(stage, "Tick", new Vector3(blackLineX - 0.28f, H(h)), new Vector3(blackLineX + 0.18f, H(h)), inkColor, 0.04f, 3);

        // レーンの線（ノーツが乗る高さに、紙の端から端まで）。ノーツより奥に描く
        if (showLaneLines)
            foreach (float h in (tapLevels && levels != null && levels.Length > 0 ? levels : new[] { 0f, 0.5f, 1f }))
                Shapes.CreateSegment(stage, "LaneLine", new Vector3(-20f, H(h)), new Vector3(20f, H(h)), laneLineColor, laneLineWidth, 0);

        // 水色の小節線（青の羽ペンと一緒に動く）
        blueLine = new GameObject("BlueBarLine").transform;
        Shapes.CreateSegment(blueLine, "Line", new Vector3(0f, paperTopY), new Vector3(0f, paperBottomY), barLineColor, 0.07f, 2);

        // 羽ペン（仮：丸）
        bluePen = new GameObject("NarratorPen_Blue").transform;
        Shapes.CreateDisk(bluePen, "Disk", 0.22f, narratorColor, 11);

        yellowPen = new GameObject("PlayerPen_Yellow").transform;
        Shapes.CreateDisk(yellowPen, "Disk", 0.22f, playerColor, 12);

        notesRoot = new GameObject("Notes").transform;

        topImageRenderer = new GameObject("TopImage").AddComponent<SpriteRenderer>();
        topImageRenderer.sortingOrder = -10;   // 線や羽ペンより後ろ
        topImageRenderer.sharedMaterial = Shapes.Material;   // ライトの影響を受けない（暗くならない）マテリアル
    }

    void StartSong()
    {
        foreach (var g in groups) Destroy(g.root.gameObject);
        groups.Clear();
        nextGroupIndex = 0;
        noMoreMeasures = false;
        lastPlayEnd = 0;
        guideKeys.Clear();
        paperScroll = penPaper = 0f;
        penH = 0.5f;
        demoActive = playActive = false;
        hudMeasureIndex = -1;
        BuildSchedule();
        finished = false;
        perfect = good = miss = combo = maxCombo = 0;
        lastJudgeText = lastJudgeDetail = "";
        noteMagnetNote = noteMagnetEscaped = null;
        magnetLocked = false;

        finishStartedAt = -1f;
        reported = false;
        phase = demoMode ? Phase.Intro : Phase.Playing;
        autoPrevT = double.NegativeInfinity;
        SongStarted?.Invoke();

        StopMusic();
        if (demoMode)
        {
            // デモ：曲は鳴らさず、すぐに始める
            songStartDsp = AudioSettings.dspTime + 0.3;
            musicEndTime = double.MaxValue;
            metronomeOn = demoMetronome;
        }
        else if (HasMusic)
        {
            // 曲の「最初の1拍目」がゲームの0秒になるように、曲の再生を予約する
            songStartDsp = AudioSettings.dspTime + 0.6 + Math.Max(0.0, firstBeatTime);
            ScheduleMusic();
            float len = music != null ? music.length : 0f;
            foreach (var a in accSources) len = Mathf.Max(len, a.clip.length);
            musicEndTime = len - firstBeatTime;
            metronomeOn = metronomeWithMusic;
        }
        else
        {
            // 1小節のカウントインのあとに始まる
            songStartDsp = AudioSettings.dspTime + 0.3 + MeasureSec;
            musicEndTime = double.MaxValue;
            metronomeOn = true;
        }
        if (metronomeOn) metronome.Begin(songStartDsp, BeatSec, beatsPerMeasure, HasMusic || demoMode ? 0 : -beatsPerMeasure);
        else metronome.Stop();
        songTime = AudioSettings.dspTime - songStartDsp;
        prevSongTime = songTime;
    }

    bool HasMusic => music != null || accSources.Count > 0;

    // ------------------------------------------------------------------ demo

    bool demoMode;
    List<MeasureData> fullMeasures;
    bool loopBackup;
    double autoPrevT = double.NegativeInfinity;
    float autoVel;

    /// <summary>開始前に、2小節ぶんのお手本の動きを自動でくり返し見せる</summary>
    void StartDemo()
    {
        var a = PickDemo(demoMeasureA, false);
        var b = PickDemo(demoMeasureB, true);
        var list = new List<MeasureData>();
        if (a != null) list.Add(a);
        if (b != null && b != a) list.Add(b);
        if (list.Count == 0) return;
        fullMeasures = measures;
        loopBackup = loop;
        measures = list;
        loop = true;
        demoMode = true;
        SetupDemoCamera();
        StartSong();
    }

    [Header("デモ（ポップアップ）")]
    [Tooltip("画面下の黒い帯の高さ（1080基準）。ポップアップはこれを除いた上の部分の中央に置く")]
    public float introBottomBand = 104f;

    Camera demoCam;
    RenderTexture demoRT;

    /// <summary>紙（譜面）の部分だけを映すカメラ。映像はポップアップの中に貼る</summary>
    void SetupDemoCamera()
    {
        var main = Camera.main;
        if (main == null) return;
        float halfW = main.orthographicSize * main.aspect;
        float halfH = (paperTopY - paperBottomY) * 0.5f + 0.08f;
        int w = 1600, h = Mathf.Max(64, Mathf.RoundToInt(w * halfH / halfW));
        if (demoRT == null || demoRT.height != h)
        {
            if (demoRT != null) demoRT.Release();
            // ポップアップ（OnGUI）に貼ったときに色が白っぽくならないよう、Linear で作る
            demoRT = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "DemoRT" };
        }
        if (demoCam == null)
        {
            var go = new GameObject("DemoCamera");
            go.transform.SetParent(transform, false);
            demoCam = go.AddComponent<Camera>();
            demoCam.orthographic = true;
            demoCam.clearFlags = CameraClearFlags.SolidColor;
            demoCam.depth = main.depth - 1;
        }
        demoCam.backgroundColor = paperColor;
        demoCam.orthographicSize = halfH;
        demoCam.targetTexture = demoRT;
        demoCam.transform.position = new Vector3(main.transform.position.x, (paperTopY + paperBottomY) * 0.5f, main.transform.position.z);
        demoCam.enabled = true;
    }

    void OnDestroy()
    {
        if (demoRT != null) demoRT.Release();
    }

    void EndDemo()
    {
        if (!demoMode) return;
        demoMode = false;
        if (demoCam != null) demoCam.enabled = false;
        measures = fullMeasures;
        loop = loopBackup;
        metronome.Stop();
    }

    MeasureData PickDemo(int oneBased, bool wantLong)
    {
        if (oneBased > 0 && oneBased <= measures.Count) return measures[oneBased - 1];
        for (int i = 0; i < measures.Count; i++)
        {
            var m = measures[i];
            if (m.isRest || m.flow || m.notes.Count == 0) continue;
            if (i + 1 < measures.Count && measures[i + 1].flow) continue;   // 次の小節へ続く長いものは使わない
            bool hasLong = false, hasTap = false, fits = true;
            var heights = new HashSet<float>();
            foreach (var n in m.notes)
            {
                if (n.type == NoteType.Long) hasLong = true; else { hasTap = true; heights.Add(n.points[0].y); }
                foreach (var p in n.points) if (p.x > beatsPerMeasure) fits = false;
            }
            if (!fits) continue;
            if (wantLong && hasLong && hasTap) return m;
            if (!wantLong && !hasLong && heights.Count >= 2) return m;
        }
        // 見つからなければ、ゆるい条件でもう一度
        for (int i = 0; i < measures.Count; i++)
        {
            var m = measures[i];
            if (m.isRest || m.flow || m.notes.Count == 0) continue;
            bool hasLong = m.notes.Exists(n => n.type == NoteType.Long);
            if (hasLong == wantLong) return m;
        }
        return null;
    }

    /// <summary>デモ：ノーツの時間ちょうどにボタンを押し、ロングの間は押しっぱなしにする</summary>
    void AutoInput(double jt, out bool pressed, out bool held)
    {
        pressed = false; held = false;
        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged) continue;
                if (n.data.type == NoteType.Tap)
                {
                    // デモは画面がカクついても外さないように、時間になったら直接 Perfect にする
                    if (n.hitTime <= jt) { playerH = n.data.points[0].y; Apply(n, Judge.Perfect, "デモ"); }
                }
                else
                {
                    if (jt >= n.hitTime - 0.05 && jt <= n.endTime) held = true;
                    if (!n.headDone && n.hitTime <= jt) HeadJudge(n, Judge.Perfect);
                }
            }
        autoPrevT = jt;
    }

    /// <summary>デモ：ペンの高さを、次のノーツ（ロング中はその線）に合わせる</summary>
    void AutoPen(double jt)
    {
        NoteView longNow = null, next = null;
        double nextT = double.MaxValue;
        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged) continue;
                if (n.data.type == NoteType.Long && jt >= n.hitTime && jt <= n.endTime) longNow = n;
                if (n.hitTime >= jt - 0.02 && n.hitTime < nextT) { nextT = n.hitTime; next = n; }
            }
        if (longNow != null)
        {
            float beat = (float)((jt - longNow.measureStart) / BeatSec);
            playerH = longNow.data.HeightAt(beat);
            autoVel = 0f;
        }
        else if (next != null)
        {
            float target = next.data.points[0].y;
            // 次のノーツまでの時間に合わせて、間に合うように動かす
            float time = Mathf.Clamp((float)(nextT - jt) * 0.5f, 0.03f, 0.2f);
            playerH = Mathf.SmoothDamp(playerH, target, ref autoVel, time, Mathf.Infinity, Time.deltaTime);
        }
    }

    void StopMusic()
    {
        musicSource.Stop();
        foreach (var a in accSources) a.Stop();
    }

    /// <summary>
    /// 全部の音源を、songStartDsp に合わせて予約する（途中からでもOK：ポーズから戻るとき）。
    /// 音源の時刻 = 曲の時刻 + firstBeatTime
    /// </summary>
    void ScheduleMusic()
    {
        double now = AudioSettings.dspTime + 0.05;
        double clipZeroDsp = songStartDsp - firstBeatTime;   // 音源の0秒が鳴る時刻
        ScheduleOne(musicSource, music, musicVolume, now, clipZeroDsp);
        foreach (var a in accSources) ScheduleOne(a, a.clip, accompanimentVolume, now, clipZeroDsp);
    }

    static void ScheduleOne(AudioSource a, AudioClip c, float vol, double now, double clipZeroDsp)
    {
        if (c == null) return;
        a.clip = c;
        a.volume = vol;
        a.Stop();
        if (clipZeroDsp >= now)
        {
            a.timeSamples = 0;
            a.PlayScheduled(clipZeroDsp);
        }
        else
        {
            double offset = now - clipZeroDsp;
            if (offset >= c.length) return;
            a.timeSamples = Mathf.Clamp((int)(offset * c.frequency), 0, c.samples - 1);
            a.PlayScheduled(now);
        }
    }

    // ------------------------------------------------------------------ pause

    void Pause()
    {
        phase = Phase.Paused;
        pausedSongTime = songTime;
        StopMusic();
        metronome.Stop();
        pauseSel = 0;
    }

    void Resume()
    {
        // 止めた所から、少し間をおいて続きを鳴らす
        songStartDsp = AudioSettings.dspTime + 0.25 - pausedSongTime;
        songTime = pausedSongTime - 0.25;
        prevSongTime = songTime;
        if (HasMusic) ScheduleMusic();
        if (metronomeOn) metronome.Begin(songStartDsp, BeatSec, beatsPerMeasure, -beatsPerMeasure);
        phase = Phase.Playing;
    }

    string[] PauseItems => GameProgress.InFlow || !string.IsNullOrEmpty(GameProgress.ReturnScene)
        ? new[] { "つづける", "はじめからやり直す", string.IsNullOrEmpty(GameProgress.ReturnScene) ? "メニューへもどる" : "マップへもどる" }
        : new[] { "つづける", "はじめからやり直す" };

    void UpdatePause()
    {
        pauseNav.Read();
        var items = PauseItems;
        if (pauseNav.Move != 0) pauseSel = (pauseSel + pauseNav.Move + items.Length) % items.Length;
        if (pauseNav.Pause || pauseNav.Back) { Resume(); return; }
        if (!pauseNav.Confirm) return;
        if (pauseSel == 0) Resume();
        else if (pauseSel == 1) StartSong();
        else GameProgress.GoMenu();
    }

    void ReportResult()
    {
        reported = true;
        int total = perfect + good + miss;
        var r = new StageResult
        {
            stageTitle = stageTitle,
            perfect = perfect, good = good, miss = miss, maxCombo = maxCombo,
            accuracy = total > 0 ? (perfect + good * 0.5f) / total * 100f : 0f
        };
        if (StageFinished != null)
        {
            phase = Phase.Result;
            StageFinished(r);
            return;
        }
        GameProgress.Finish(r);
    }

    // ------------------------------------------------------------------ loop

    void Update()
    {
        if (metronome != null) metronome.volume = metronomeVolume;   // 再生中に Inspector で変えても反映される
        var gp = Gamepad.current;
        var kb = Keyboard.current;
        hasGamepad = gp != null;

        if (phase == Phase.Intro)
        {
            if ((gp != null && GamepadLayout.Confirm(gp).wasPressedThisFrame) || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)))
            {
                EndDemo();
                StartSong();
                return;
            }
            if (!demoMode) { LayoutTopImage(); return; }
            // デモ中は、下の演奏の処理をそのまま使って自動で弾く
        }
        if (phase == Phase.Paused) { UpdatePause(); LayoutTopImage(); return; }
        if (phase == Phase.Result) { LayoutTopImage(); return; }   // リザルト中は演奏の入力を受け付けない

        // FINISH を出してしばらくしたら、リザルトへ
        if (finished && UsesFlow && !reported && Time.unscaledTime - finishStartedAt >= finishSeconds)
        {
            ReportResult();
            return;
        }

        if (((gp != null && gp.startButton.wasPressedThisFrame) || (kb != null && kb.escapeKey.wasPressedThisFrame)) && !finished && !demoMode)
        {
            Pause();
            return;
        }
        if (kb != null && kb.rKey.wasPressedThisFrame)   // 確認用：すぐやり直す
        {
            StartSong();
            return;
        }
        if (finished && !UsesFlow && gp != null && gp.startButton.wasPressedThisFrame)
        {
            StartSong();
            return;
        }

        UpdateClock();
        double t = songTime;
        double dt = Math.Max(0.0, Math.Min(0.1, songTime - prevSongTime));
        prevSongTime = songTime;

        ReadInput(gp, kb, out bool pressed, out bool held);
        if (demoMode) AutoInput(t - inputOffsetMs / 1000.0, out pressed, out held);

        int loopIdx = t < 0 ? -1 : (int)Math.Floor(t / loopLen);
        // 曲があるときは、曲の中で最後までプレイしきれない小節は作らず、最後の小節を弾き終えたら終わる
        bool ended = (!loop && loopIdx >= 1) || (noMoreMeasures && t > lastPlayEnd + 0.3);
        if (ended && !finished)
        {
            finished = true; finishStartedAt = Time.unscaledTime; metronome.Stop();
            // 原因を追えるように、終わったときの様子を残す
            Debug.Log($"[RhythmGame] FINISH：曲の時間 {t:0.00} 秒／全体 {loopLen:0.00} 秒／小節 {measures.Count}／最後のプレイ {lastPlayEnd:0.00} 秒／曲の長さ {(musicEndTime > 1e9 ? -1 : musicEndTime):0.00} 秒");
        }

        if (!ended)
        {
            // 新しい小節は、お手本が始まる時に作る
            while (!noMoreMeasures && t >= 0 && DemoStart(nextGroupIndex) <= t)
            {
                int i = nextGroupIndex;
                double playEnd = PlayStart(i) + MeasureSpan(i) * MeasureSec;
                if (music != null && playEnd > musicEndTime + 0.05) { noMoreMeasures = true; break; }
                CreateGroup(i);
                lastPlayEnd = Math.Max(lastPlayEnd, playEnd);
                nextGroupIndex++;
            }
            if (!loop && nextGroupIndex >= measures.Count) { noMoreMeasures = true; }
            UpdateTimeline(t);
        }
        else
        {
            demoActive = playActive = false;
        }

        UpdateGroups();
        UpdateBluePen();

        double jt = t - inputOffsetMs / 1000.0;
        // タップは3段階：ロングをなぞっていない間は、ペンを段に置く
        bool steppedNow = tapLevels && levels != null && levels.Length == 3 && !(held && LongActive(jt));
        if (steppedNow) ApplyLevels();

        ApplyMagnet(jt, held);
        if (steppedNow) noteMagnetNote = null;          // 段のときは高さの吸着はいらない
        else if (!magnetLocked) ApplyNoteMagnet(jt);
        else noteMagnetNote = null;
        if (demoMode) AutoPen(jt);
        if (pressed) OnPress(jt);
        UpdateHoldsAndMisses(jt, dt, held);
        UpdatePlayerPen(held);
        LayoutTopImage();
    }

    // ------------------------------------------------------------------ top image

    SpriteRenderer topImageRenderer;
    Texture2D builtFor;
    ImageFit builtFit;
    float builtAspect;

    /// <summary>上の空きスペース（紙の上の線〜画面の上端）に画像を合わせる。Inspectorで変えるとすぐ反映</summary>
    void LayoutTopImage()
    {
        if (topImageRenderer == null) return;
        var cam = Camera.main;
        if (topImage == null || cam == null)
        {
            topImageRenderer.enabled = false;
            return;
        }

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;
        float left = c.x - halfW + topImageMargin;
        float right = c.x + halfW - topImageMargin;
        float top = c.y + halfH - topImageMargin;
        float bottom = paperTopY + topImageMargin;
        float areaW = right - left, areaH = top - bottom;
        if (areaW <= 0.01f || areaH <= 0.01f) { topImageRenderer.enabled = false; return; }
        float areaAspect = areaW / areaH;

        // 画像・合わせ方・スペースの縦横比が変わったときだけ作り直す
        if (builtFor != topImage || builtFit != topImageFit || Mathf.Abs(builtAspect - areaAspect) > 0.001f || topImageRenderer.sprite == null)
        {
            Rect r = new Rect(0, 0, topImage.width, topImage.height);
            if (topImageFit == ImageFit.Cover)
            {
                // スペースと同じ縦横比になるよう、真ん中を切り抜く
                float texAspect = (float)topImage.width / topImage.height;
                if (texAspect > areaAspect)
                {
                    float w = topImage.height * areaAspect;
                    r = new Rect((topImage.width - w) * 0.5f, 0, w, topImage.height);
                }
                else
                {
                    float h = topImage.width / areaAspect;
                    r = new Rect(0, (topImage.height - h) * 0.5f, topImage.width, h);
                }
            }
            if (topImageRenderer.sprite != null) Destroy(topImageRenderer.sprite);
            topImageRenderer.sprite = Sprite.Create(topImage, r, new Vector2(0.5f, 0.5f), 100f);
            builtFor = topImage;
            builtFit = topImageFit;
            builtAspect = areaAspect;
        }

        Vector2 size = topImageRenderer.sprite.bounds.size;
        float sx = areaW / size.x, sy = areaH / size.y;
        Vector3 scale;
        switch (topImageFit)
        {
            case ImageFit.Contain: float s = Mathf.Min(sx, sy); scale = new Vector3(s, s, 1f); break;
            default: scale = new Vector3(sx, sy, 1f); break;   // Cover（切り抜き済み）と Stretch
        }
        topImageRenderer.transform.position = new Vector3((left + right) * 0.5f, (top + bottom) * 0.5f, 0f);
        topImageRenderer.transform.localScale = scale;
        topImageRenderer.color = topImageTint;
        topImageRenderer.enabled = true;
    }

    void UpdateClock()
    {
        // オーディオの時計に合わせつつ、画面はなめらかに
        double target = AudioSettings.dspTime - songStartDsp;
        double expected = songTime + Time.unscaledDeltaTime;
        if (Math.Abs(target - expected) > 0.5)
        {
            // オーディオの時計が飛んだ（イヤホンの抜き差しなどで音の出力先が変わったとき、Unity の音の時計がリセットされることがある）。
            // そのまま使うと一気に曲の最後まで進んで FINISH になってしまうので、ゲームの時間はそのままにして、時計を合わせ直す
            Debug.LogWarning($"[RhythmGame] オーディオの時計が {target - expected:0.00} 秒ずれたので合わせ直しました（音の出力先が変わった可能性）");
            songTime = expected;
            songStartDsp = AudioSettings.dspTime - songTime;
            if (HasMusic && !demoMode) { StopMusic(); ScheduleMusic(); }   // デモ中は曲を鳴らさない
            if (metronomeOn) metronome.Begin(songStartDsp, BeatSec, beatsPerMeasure, (int)Math.Ceiling(songTime / BeatSec));
            return;
        }
        songTime = expected;
        double diff = target - songTime;
        if (Math.Abs(diff) > 0.05) songTime = target;
        else songTime += diff * 0.1;
    }

    void ReadInput(Gamepad gp, Keyboard kb, out bool pressed, out bool held)
    {
        pressed = false;
        held = false;

        float stickY = 0f;
        if (gp != null)
        {
            // 生の値を読む（Input System標準の「中心デッドゾーン」は使わず、自前で処理する）
            // コントローラーによっては生の値の上下が逆になっている（Unityが補正前の値を返す）ので、
            // 補正済みの値と見比べて向きを自動で合わせる
            float rawY = gp.leftStick.ReadUnprocessedValue().y;
            float procY = gp.leftStick.ReadValue().y;
            if (Mathf.Abs(rawY) > 0.3f && Mathf.Abs(procY) > 0.3f)
                rawStickSign = Mathf.Sign(rawY) == Mathf.Sign(procY) ? 1f : -1f;
            stickY = Mathf.Clamp(rawY * rawStickSign, -1f, 1f);
            if (invertStick) stickY = -stickY;
            pressed |= GamepadLayout.Confirm(gp).wasPressedThisFrame;
            held |= GamepadLayout.Confirm(gp).isPressed;
            if (shoulderButtons)
            {
                // L / R（LB / RB）：交互に押すと「たかたか」が楽
                pressed |= gp.leftShoulder.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame;
                held |= gp.leftShoulder.isPressed || gp.rightShoulder.isPressed;
            }
            if (triggerButtons)
            {
                pressed |= gp.leftTrigger.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame;
                held |= gp.leftTrigger.isPressed || gp.rightTrigger.isPressed;
            }
        }

        float kbDir = 0f;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbDir += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbDir -= 1f;
            pressed |= kb.spaceKey.wasPressedThisFrame;
            held |= kb.spaceKey.isPressed;
        }

        // 向きだけの入力（上=1／下=-1／ほぼ倒していない=0）。ロングノートの自動追従で使う
        {
            float vDir = kbDir != 0f ? kbDir : stickY;
            stickDirSign = Mathf.Abs(vDir) >= directionThreshold ? Mathf.Sign(vDir) : 0f;
            stickValue = vDir;
        }

        float target;
        if (stickMode == StickMode.Velocity || gp == null)
        {
            // ── 速度モード：傾き＝動く向きと速さ。少し傾けるとゆっくり動き続ける ──
            //   傾き  0 ─ returnZone ─ stickDeadzone ─ 1
            //         真ん中へ戻る │ その場にとどまる │ 倒した向きへ動く（倒すほど速い）
            float v = kbDir != 0f ? kbDir : stickY;
            float raw = Mathf.Abs(v);

            if (raw < returnZone)
            {
                inputDir = 0f;
                if (returnToCenter && returnTime > 0f)
                    moveTarget = Mathf.Lerp(moveTarget, 0.5f, 1f - Mathf.Exp(-Time.deltaTime / returnTime));
            }
            else if (raw <= stickDeadzone)
            {
                inputDir = 0f;   // その場にとどまる
            }
            else
            {
                // 境目でカクッとしないように、閾値の外側を 0〜1 に引き直す
                float a = (raw - stickDeadzone) / (1f - stickDeadzone);
                inputDir = Mathf.Sign(v) * a;
                a = Mathf.Pow(a, speedCurve);   // 少し倒したときほど、よりゆっくり
                float speed = penSpeed;

                // 次のノートから遠く、そちらへ向かっているときは速くする
                double now = songTime - inputOffsetMs / 1000.0;
                NoteView next = FindNextNote(now);
                if (next != null)
                {
                    float dist = next.data.points[0].y - moveTarget;
                    float far = Mathf.Abs(dist) - noteMagnetRange * 0.5f;   // 吸着が届くところまでの残り
                    if (far > 0f && Mathf.Sign(dist) == Mathf.Sign(v))
                    {
                        speed *= Mathf.Lerp(1f, farSpeedBoost, Mathf.Clamp01(far / 0.4f));
                        float timeLeft = (float)(next.hitTime - now);
                        if (arriveInTime && timeLeft > 0.05f)
                            speed = Mathf.Max(speed, far / timeLeft * 1.3f);   // 倒しきれば間に合う速さ
                    }
                }
                moveTarget = Mathf.Clamp01(moveTarget + Mathf.Sign(v) * a * speed * Time.deltaTime);
            }
            target = moveTarget;
        }
        else if (stickMode == StickMode.Delta)
        {
            // ── 変化量モード：スティックを動かした分だけペンが動く（戻せば戻る） ──
            // 小さな揺れは無視し、それを超えた分だけ追いかける
            float d0 = stickY - deltaStick;
            if (Mathf.Abs(d0) > deltaJitter) deltaStick += d0 - Mathf.Sign(d0) * deltaJitter;
            if (Mathf.Abs(stickY) >= 0.999f || Mathf.Abs(stickY) <= 0.001f) deltaStick = stickY;

            float dy = deltaStick - deltaStickPrev;
            deltaStickPrev = deltaStick;
            moveTarget = Mathf.Clamp01(moveTarget + dy * deltaGain * 0.5f);
            target = moveTarget;
            inputDir = Mathf.Clamp(dy / Mathf.Max(Time.deltaTime, 1e-4f) * 0.25f, -1f, 1f);
        }
        else
        {
            // ── 位置モード：傾き＝高さ（ニュートラルで真ん中） ──
            float y = stickY;
            // 対数カーブ：y' = log(1 + k|y|) / log(1 + k)（k=0 でまっすぐ）
            if (stickLogCurve > 0.01f)
                y = Mathf.Sign(y) * Mathf.Log(1f + stickLogCurve * Mathf.Abs(y)) / Mathf.Log(1f + stickLogCurve);
            float h = Mathf.Clamp01((y + 1f) * 0.5f);

            // ぶるぶる除去：jitterFilter より小さい揺れは無視し、超えた分だけ追いかける
            float d = h - stickFiltered;
            if (Mathf.Abs(d) > jitterFilter) stickFiltered += d - Mathf.Sign(d) * jitterFilter;
            if (h <= 0.001f || h >= 0.999f) stickFiltered = h;
            target = stickFiltered;
            inputDir = Mathf.Clamp((target - playerH) * 10f, -1f, 1f);
            moveTarget = playerH;   // モードを切り替えたときに飛ばないように
        }

        freeTarget = target;

        // バネのように追いかける：動き出しと止まり際がなめらかになる
        if (stickSmoothing <= 0f)
        {
            playerH = target;
            playerVelocity = 0f;
        }
        else
        {
            playerH = Mathf.Clamp01(Mathf.SmoothDamp(playerH, target, ref playerVelocity, stickSmoothing,
                maxPenSpeed > 0f ? maxPenSpeed : Mathf.Infinity, Time.deltaTime));
        }
    }

    // ------------------------------------------------------------------ notes

    // ------------------------------------------------------------------ timeline

    /// <summary>
    /// 譜面1周ぶんの進行表を作る。
    ///   ふつうの小節： [お手本 1小節][プレイ 1小節]
    ///   flow の小節  ： 前の小節のプレイと同時にお手本、その直後にプレイ（止まらずに続く）
    /// </summary>
    void BuildSchedule()
    {
        int N = measures.Count;
        demoOff = new double[N];
        playOff = new double[N];
        double M = MeasureSec, cursor = 0;
        for (int m = 0; m < N; m++)
        {
            if (m > 0 && measures[m].flow)
            {
                demoOff[m] = playOff[m - 1];
                playOff[m] = playOff[m - 1] + M;
            }
            else
            {
                demoOff[m] = cursor;
                playOff[m] = cursor + M;
            }
            cursor = playOff[m] + M;
        }
        loopLen = cursor;

        // 次の小節にはみ出すノートがあるのに、次の小節が flow になっていないと時間がずれる
        for (int m = 0; m < N; m++)
        {
            float maxBeat = 0f;
            foreach (var n in measures[m].notes) maxBeat = Mathf.Max(maxBeat, n.EndBeat);
            int span = Mathf.Max(1, Mathf.CeilToInt(maxBeat / beatsPerMeasure - 1e-4f));
            for (int k = 1; k < span; k++)
                if (m + k >= N || !measures[m + k].flow)
                    Debug.LogWarning($"[譜面] {m + 1}小節目のノートが {m + k + 1}小節目まで続いています。{m + k + 1}小節目に flow を書いてください");
        }
    }

    /// <summary>この小節のノートが何小節ぶん続くか（はみ出すロングがあれば2以上）</summary>
    int MeasureSpan(int i)
    {
        float maxBeat = 0f;
        foreach (var n in measures[i % measures.Count].notes) maxBeat = Mathf.Max(maxBeat, n.EndBeat);
        return Mathf.Max(1, Mathf.CeilToInt(maxBeat / beatsPerMeasure - 1e-4f));
    }

    double DemoStart(int i)
    {
        int N = measures.Count;
        return (i / N) * loopLen + demoOff[i % N];
    }

    double PlayStart(int i)
    {
        int N = measures.Count;
        return (i / N) * loopLen + playOff[i % N];
    }

    /// <summary>今の時間から、紙の流れ・青の羽ペンの位置・いまの状態を求める</summary>
    void UpdateTimeline(double t)
    {
        if (t < 0)
        {
            paperScroll = 0f;
            penPaper = 0f;
            demoActive = playActive = false;
            return;
        }

        int N = measures.Count;
        int loopIdx = (int)Math.Floor(t / loopLen);
        double local = t - loopIdx * loopLen;
        int baseI = loopIdx * N;
        double M = MeasureSec;

        // 紙の流れ：いちばん最近プレイが始まった小節
        paperScroll = baseI;
        playActive = false;
        int playIdx = -1;
        for (int m = 0; m < N; m++)
        {
            if (playOff[m] > local) break;
            double p = (local - playOff[m]) / M;
            paperScroll = baseI + m + (float)Math.Min(1.0, p);
            if (p < 1.0) { playActive = true; playIdx = baseI + m; }
        }

        // 青の羽ペン：お手本中の小節を書いている。お手本がなければ、書き終えた所にいる
        penPaper = baseI;
        demoActive = false;
        int demoIdx = -1;
        for (int m = 0; m < N; m++)
        {
            if (demoOff[m] > local) break;
            double p = (local - demoOff[m]) / M;
            if (p < 1.0) { penPaper = baseI + m + (float)p; demoActive = true; demoIdx = baseI + m; }
            else penPaper = baseI + m + 1;
        }

        hudMeasureIndex = playIdx >= 0 ? playIdx : demoIdx;
    }

    // ------------------------------------------------------------------ notes

    void CreateGroup(int i)
    {
        int N = measures.Count;
        var m = measures[i % N];
        var g = new MeasureGroup { index = i };
        g.root = new GameObject($"{i + 1}: 譜面 {i % N + 1}小節目{(m.flow ? "（flow）" : "")}").transform;
        g.root.SetParent(notesRoot, false);

        // 青の羽ペンの道筋に、この小節の点を足す（x＝通しの拍）
        float baseBeat = i * (float)beatsPerMeasure;
        float lastX = guideKeys.Count > 0 ? guideKeys[guideKeys.Count - 1].x : float.NegativeInfinity;
        bool startsAtZero = false;
        foreach (var d in m.notes) if (d.StartBeat < 0.001f) startsAtZero = true;
        if (lastX < baseBeat && !startsAtZero) guideKeys.Add(new Vector2(baseBeat, penH));
        foreach (var d in m.notes)
            foreach (var p in d.points) guideKeys.Add(new Vector2(baseBeat + p.x, p.y));
        guideKeys.Sort((a, b) => a.x.CompareTo(b.x));

        double playStart = PlayStart(i);
        foreach (var d in m.notes)
        {
            g.notes.Add(CreateNoteView(d, g, playStart));
            g.maxBeat = Mathf.Max(g.maxBeat, d.EndBeat);
        }
        groups.Add(g);
    }

    NoteView CreateNoteView(NoteData d, MeasureGroup g, double playStart)
    {
        var n = new NoteView { data = d };
        n.go = new GameObject(d.type == NoteType.Tap ? "Tap" : "Long");
        n.go.transform.SetParent(g.root, false);

        n.measureStart = playStart;   // このノートを「プレイする」小節の頭
        n.hitTime = n.measureStart + d.StartBeat * BeatSec;
        n.endTime = n.measureStart + d.EndBeat * BeatSec;

        if (d.type == NoteType.Tap)
        {
            n.go.transform.localPosition = new Vector3(BeatToX(d.StartBeat), H(d.points[0].y), 0f);
            var frames = useFlowerNotes ? NoteFrames() : null;
            if (frames != null)
            {
                n.flower = MakeNoteFlower(n.go.transform, "Flower", Vector3.zero, 5);
                n.phase = UnityEngine.Random.Range(0, frames.Length);
            }
            else
                n.outer = Shapes.CreateCircle(n.go.transform, "Ring", tapRadius, inkColor, 0.1f, 5);
        }
        else
        {
            int count = Mathf.Max(2, Mathf.CeilToInt((d.EndBeat - d.StartBeat) * 24f) + 1);
            n.sampleBeats = new float[count];
            n.samplePts = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float b = Mathf.Lerp(d.StartBeat, d.EndBeat, i / (count - 1f));
                n.sampleBeats[i] = b;
                n.samplePts[i] = new Vector3(BeatToX(b), H(d.HeightAt(b)), 0f);
            }
            n.cumLen = new float[count];
            for (int i = 1; i < count; i++)
                n.cumLen[i] = n.cumLen[i - 1] + Vector3.Distance(n.samplePts[i - 1], n.samplePts[i]);

            // 黒い太線の上に白い細線を重ねて「縁取りの帯」に見せる
            n.outer = Shapes.CreateLine(n.go.transform, "Outer", inkColor, longWidth, 5);
            n.inner = Shapes.CreateLine(n.go.transform, "Inner", paperColor, longWidth - 0.16f, 6);

            // 始点と終点は花にする（終点は書き終わったら出る）
            if (useFlowerNotes && NoteFrames() != null)
            {
                n.flower = MakeNoteFlower(n.go.transform, "StartFlower", n.samplePts[0], 7);
                n.capEnd = MakeNoteFlower(n.go.transform, "EndFlower", n.samplePts[count - 1], 7);
                n.capEnd.enabled = false;
                n.phase = UnityEngine.Random.Range(0, noteFrames.Length);
            }
        }

        n.go.SetActive(false);   // 青の羽ペンが通ったら現れる
        return n;
    }

    void UpdateGroups()
    {
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            var g = groups[i];
            float span = Mathf.Max(1f, Mathf.Ceil(g.maxBeat / beatsPerMeasure - 1e-4f));
            if (paperScroll - g.index > span + 0.35f)
            {
                Destroy(g.root.gameObject);
                groups.RemoveAt(i);
                continue;
            }
            // 紙の上の位置 − 流れた量 ＝ 画面の位置
            g.root.localPosition = new Vector3(blackLineX + (g.index - paperScroll) * measureLength, 0f, 0f);

            // 青の羽ペンが通った所まで描く
            float penBeat = (penPaper - g.index) * beatsPerMeasure;
            foreach (var n in g.notes)
            {
                if (!n.fullyDrawn) DrawPartial(n, penBeat);
                if (fadingInk && !n.judged && n.go.activeSelf) ApplyInkFade(n);
            }
        }
    }

    /// <summary>叩くまでの残り時間から、インクの濃さ（1＝くっきり → inkMinAlpha＝消えた）</summary>
    float InkAlpha(double timeToHit)
    {
        if (!fadingInk) return 1f;
        // 黒い線を越えたら、また見えるようになる
        if (timeToHit <= 0)
        {
            float back = reappearTime <= 0f ? 1f : Mathf.Clamp01((float)(-timeToHit) / reappearTime);
            return Mathf.Lerp(inkMinAlpha, 1f, back);
        }
        float M = MeasureSec;
        float a = Mathf.InverseLerp(invisibleBefore * M, Mathf.Max(fadeStartBefore, invisibleBefore + 0.01f) * M, (float)timeToHit);
        return Mathf.Lerp(inkMinAlpha, 1f, a);
    }

    void ApplyInkFade(NoteView n)
    {
        double t = songTime;
        if (n.data.type == NoteType.Tap)
        {
            SetNoteColor(n, WithAlpha(inkColor, InkAlpha(n.hitTime - t)));
            return;
        }
        // ロング：線の場所ごとに「そこを叩く時間」までの残りで濃さを変える
        //   書いた所はくっきり → 黒い線に近づくと消える → 黒い線を越えた所からまた見える
        // 濃さが切り替わる境目の拍だけをグラデーションの点にする（最大6点）
        var colorKeys = new[] { new GradientColorKey(inkColor, 0f), new GradientColorKey(inkColor, 1f) };
        var paperKeys = new[] { new GradientColorKey(paperColor, 0f), new GradientColorKey(paperColor, 1f) };
        float start = n.data.StartBeat;
        float end = Mathf.Max(start + 0.001f, n.drawnBeat);
        float M = MeasureSec;
        fadeBeats.Clear();
        fadeBeats.Add(start);
        fadeBeats.Add(end);
        foreach (double T in new double[] { fadeStartBefore * M, invisibleBefore * M, 0.0, -reappearTime })
        {
            float b = (float)((t + T - n.measureStart) / BeatSec);
            if (b > start && b < end) fadeBeats.Add(b);
        }
        fadeBeats.Sort();

        float totalLen = Mathf.Max(1e-4f, LengthAt(n, end));
        var keys = new List<GradientAlphaKey>();
        float lastF = -1f;
        foreach (float b in fadeBeats)
        {
            float f = Mathf.Clamp01(LengthAt(n, b) / totalLen);
            if (f - lastF < 0.0005f && keys.Count > 0) continue;
            keys.Add(new GradientAlphaKey(InkAlpha(n.measureStart + b * BeatSec - t), f));
            lastF = f;
        }
        var alphaKeys = keys.ToArray();
        var go = new Gradient();
        go.SetKeys(colorKeys, alphaKeys);
        n.outer.colorGradient = go;
        var gi = new Gradient();
        gi.SetKeys(paperKeys, alphaKeys);
        n.inner.colorGradient = gi;
        if (n.flower != null) n.flower.color = WithAlpha(inkColor, InkAlpha(n.hitTime - t));
        if (n.capEnd != null) n.capEnd.color = WithAlpha(inkColor, InkAlpha(n.endTime - t));
    }

    readonly List<float> fadeBeats = new List<float>();

    /// <summary>ロングの線の、始点からその拍までの長さ（グラデーションは線の長さに沿ってかかるため）</summary>
    float LengthAt(NoteView n, float beat)
    {
        var bs = n.sampleBeats;
        if (beat <= bs[0]) return 0f;
        for (int i = 1; i < bs.Length; i++)
        {
            if (beat <= bs[i])
            {
                float u = (beat - bs[i - 1]) / Mathf.Max(1e-5f, bs[i] - bs[i - 1]);
                return Mathf.Lerp(n.cumLen[i - 1], n.cumLen[i], u);
            }
        }
        return n.cumLen[bs.Length - 1];
    }

    static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    void DrawPartial(NoteView n, float penBeat)
    {
        if (n.data.type == NoteType.Tap)
        {
            n.go.SetActive(penBeat >= n.data.StartBeat);
            return;
        }
        if (penBeat < n.data.StartBeat) { n.go.SetActive(false); return; }

        int k = 0;
        while (k < n.sampleBeats.Length && n.sampleBeats[k] <= penBeat) k++;
        if (k >= n.sampleBeats.Length) { DrawFull(n); return; }

        n.go.SetActive(true);
        if (n.capEnd != null) n.capEnd.enabled = false;
        buffer.Clear();
        for (int i = 0; i < k; i++) buffer.Add(n.samplePts[i]);
        buffer.Add(new Vector3(BeatToX(penBeat), H(n.data.HeightAt(penBeat)), 0f));
        SetLongPoints(n, buffer.ToArray(), false);
        n.drawnBeat = penBeat;
    }

    void DrawFull(NoteView n)
    {
        n.go.SetActive(true);
        if (n.data.type == NoteType.Long) SetLongPoints(n, n.samplePts, true);
        if (n.capEnd != null) n.capEnd.enabled = true;
        n.drawnBeat = n.data.EndBeat;
        n.fullyDrawn = true;
    }

    void SetLongPoints(NoteView n, Vector3[] pts, bool full)
    {
        // 始点・終点の花の中には帯を通さない（花の線が帯で隠れないように）
        if (n.flower != null && pts.Length >= 2)
        {
            float r = tapRadius * 2f * flowerNoteScale * longCapTrim;
            pts = ClipStart(pts, n.samplePts[0], r);
            if (full && n.capEnd != null && pts.Length >= 2)
            {
                System.Array.Reverse(pts);
                pts = ClipStart(pts, n.samplePts[n.samplePts.Length - 1], r);
                System.Array.Reverse(pts);
            }
        }
        n.outer.positionCount = pts.Length;
        n.outer.SetPositions(pts);
        n.inner.positionCount = pts.Length;
        n.inner.SetPositions(pts);
    }

    /// <summary>線の頭から、center を中心とする半径 r の円の中にある部分を切り落とす</summary>
    static Vector3[] ClipStart(Vector3[] pts, Vector3 center, float r)
    {
        for (int i = 0; i < pts.Length; i++)
        {
            if (Vector3.Distance(pts[i], center) <= r) continue;
            if (i == 0) return pts;
            // pts[i-1]（円の中）と pts[i]（円の外）の間で、円との交点を探す
            Vector3 a = pts[i - 1], b = pts[i];
            float lo = 0f, hi = 1f;
            for (int k = 0; k < 12; k++)
            {
                float m = (lo + hi) * 0.5f;
                if (Vector3.Distance(Vector3.Lerp(a, b, m), center) <= r) lo = m; else hi = m;
            }
            var res = new Vector3[pts.Length - i + 1];
            res[0] = Vector3.Lerp(a, b, hi);
            System.Array.Copy(pts, i, res, 1, pts.Length - i);
            return res;
        }
        return new Vector3[0];   // 全部が円の中
    }

    // ------------------------------------------------------------------ pens

    void UpdateBluePen()
    {
        // 書いている所（紙の上の位置）を画面に置く。flow 中は紙と一緒に進むので水色の線の位置に留まる
        if (guideKeys.Count > 0) penH = Chart.Interp(guideKeys, penPaper * beatsPerMeasure);
        float x = blackLineX + (penPaper - paperScroll) * measureLength;
        bluePen.position = new Vector3(x, H(penH), 0f);
        blueLine.position = new Vector3(x, 0f, 0f);
    }

    void UpdatePlayerPen(bool held)
    {
        yellowPen.position = new Vector3(blackLineX, H(playerH), 0f);
        float s = 1f;
        if (held) s = 1.25f;
        if (holdActive && holdOnTrack) s = 1.5f;
        if (noteMagnetNote != null) s = Mathf.Max(s, 1.15f);
        if (magnetLocked) s = 1.5f;
        penScale = Mathf.Lerp(penScale, s, 1f - Mathf.Exp(-Time.deltaTime / 0.06f));   // 大きさもなめらかに
        yellowPen.localScale = Vector3.one * penScale;
    }

    // ------------------------------------------------------------------ judge

    /// <summary>
    /// ロングノートの吸着：Aを押していて、スティックの向きが線の進む向きと合っていれば、線に吸い付いて追従する
    /// </summary>
    void ApplyMagnet(double t, bool held)
    {
        if (!longNoteMagnet || !held) { ReleaseMagnet(); return; }

        NoteView active = null;
        foreach (var g in groups)
            foreach (var n in g.notes)
                if (!n.judged && n.data.type == NoteType.Long && t >= n.hitTime && t <= n.endTime) { active = n; break; }
        if (active == null) { ReleaseMagnet(); return; }

        float beat = (float)((t - active.measureStart) / BeatSec);
        float curveH = active.data.HeightAt(beat);
        const float e = 0.06f;
        float slope = (active.data.HeightAt(beat + e) - active.data.HeightAt(beat - e)) / (2f * e);

        // 向きが「逆」かどうかだけを見る。傾きの大きさは関係なし。
        // 平らな所・スティックを倒していないときは「逆」とみなさない
        bool opposite;
        if (longAutoFollow)
        {
            // 自動追従：坂の所では「線が進む向き」にスティックを倒している間だけ追いかける
            // （傾きの大きさは関係なし。平らな所は倒さなくてOK）
            // 切り替えの先読み・後追い：少し先／少し前の向きに合っていてもOK
            float w = directionSwitchWindow;
            float slopeAhead = (active.data.HeightAt(beat + w + e) - active.data.HeightAt(beat + w - e)) / (2f * e);
            float slopeBehind = (active.data.HeightAt(beat - w + e) - active.data.HeightAt(beat - w - e)) / (2f * e);
            opposite = longRequireDirection
                       && !DirectionOk(slope) && !DirectionOk(slopeAhead) && !DirectionOk(slopeBehind);
        }
        else
        {
            opposite = Mathf.Abs(slope) >= flatSlope
                       && Mathf.Abs(inputDir) > 0.02f
                       && inputDir * Mathf.Sign(slope) < 0f;
        }

        if (!magnetLocked)
        {
            if (!opposite && (longAutoFollow || Mathf.Abs(playerH - curveH) <= magnetRange))
            {
                magnetLocked = true;
                magnetMissTimer = 0f;
                magnetOffset = playerH - curveH;   // ここから線へなめらかに寄せる
            }
        }
        else
        {
            if (longAutoFollow)
            {
                // 向きが合わないフレームが続いたら外れる（それまでは追従を続ける）
                magnetMissFrames = opposite ? magnetMissFrames + 1 : 0;
                if (magnetMissFrames > longGraceFrames) { ReleaseMagnet(); return; }
            }
            else
            {
                magnetMissTimer = opposite ? magnetMissTimer + Time.deltaTime : 0f;
                if (magnetMissTimer > magnetGrace) { ReleaseMagnet(); return; }
            }
        }

        if (magnetLocked)
        {
            // 線との差だけをなめらかに縮め、あとは線そのものに乗る（入力とケンカしないのでぶるぶるしない）
            magnetOffset *= magnetSnapTime <= 0f ? 0f : Mathf.Exp(-Time.deltaTime / magnetSnapTime);
            playerH = Mathf.Clamp01(curveH + magnetOffset);
            playerVelocity = 0f;
            moveTarget = playerH;      // 吸着が外れたとき、その場所から動き出す
            stickFiltered = playerH;
        }
    }

    /// <summary>
    /// ノートの高さへの吸着：次に来るノートの高さに近づくと、そこに吸い付いて止まる。
    /// スティックを強く倒すと抜けられる（抜けたノートには再び吸い付かない）。
    /// </summary>
    void ApplyNoteMagnet(double t)
    {
        if (!noteMagnet) { noteMagnetNote = null; return; }

        NoteView next = FindNextNote(t);
        if (next == null || next == noteMagnetEscaped) { noteMagnetNote = null; noteMagnetBreakTimer = 0f; return; }
        float nh = next.data.points[0].y;

        // 抜け出し：強く倒した（位置モードは、スティックが離れた高さを指した）
        if (noteMagnetNote == next)
        {
            bool pushing = stickMode == StickMode.Position
                ? Mathf.Abs(freeTarget - nh) > noteMagnetRange * 1.5f
                : Mathf.Abs(inputDir) >= noteMagnetBreak;
            noteMagnetBreakTimer = pushing ? noteMagnetBreakTimer + Time.deltaTime : 0f;
            if (noteMagnetBreakTimer > noteMagnetBreakTime)
            {
                noteMagnetBreakTimer = 0f;
                noteMagnetEscaped = next;
                noteMagnetNote = null;
                return;
            }
        }
        else
        {
            float range = noteMagnetRange;
            if (fadingInk) range *= Mathf.Lerp(fadedMagnetScale, 1f, InkAlpha(next.hitTime - t));   // 見えないノートには弱く
            noteMagnetNote = Mathf.Abs(playerH - nh) <= range ? next : null;
        }

        if (noteMagnetNote != null)
        {
            float k = noteMagnetSnapTime <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / noteMagnetSnapTime);
            playerH = Mathf.Lerp(playerH, nh, k);
            playerVelocity = 0f;
            moveTarget = playerH;
            stickFiltered = playerH;
        }
    }

    /// <summary>次に来る、すでに書かれているノート（ロングは始点。なぞり中のロングは除く）</summary>
    NoteView FindNextNote(double t)
    {
        NoteView next = null;
        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged || !n.go.activeSelf) continue;
                if (n.data.type == NoteType.Long && t >= n.hitTime) continue;
                if (n.data.type == NoteType.Tap && t > n.hitTime + goodTime) continue;
                if (n.hitTime - t > noteMagnetLookahead) continue;
                if (next == null || n.hitTime < next.hitTime) next = n;
            }
        return next;
    }

    float NearestLevel(float h)
    {
        float best = levels[0];
        foreach (float l in levels) if (Mathf.Abs(l - h) < Mathf.Abs(best - h)) best = l;
        return best;
    }

    bool LongActive(double t)
    {
        foreach (var g in groups)
            foreach (var n in g.notes)
                if (!n.judged && n.data.type == NoteType.Long && t >= n.hitTime && t <= n.endTime) return true;
        return false;
    }

    /// <summary>スティックで 下／真ん中／上 の段を選び、ペンをその段へ移す</summary>
    void ApplyLevels()
    {
        int lv = stickValue >= levelThreshold ? 2 : stickValue <= -levelThreshold ? 0 : 1;
        float target = levels[lv];
        playerH = levelMoveTime <= 0f
            ? target
            : Mathf.SmoothDamp(playerH, target, ref levelVelocity, levelMoveTime, Mathf.Infinity, Time.deltaTime);
        // 連続モードの状態もここに合わせておく（ロングに入ったとき飛ばないように）
        moveTarget = playerH;
        stickFiltered = playerH;
        playerVelocity = 0f;
    }

    bool DirectionOk(float slope)
    {
        return Mathf.Abs(slope) < flatSlope || stickDirSign == Mathf.Sign(slope);
    }

    void ReleaseMagnet()
    {
        magnetMissFrames = 0;
        magnetLocked = false;
        magnetMissTimer = 0f;
    }

    void OnPress(double t)
    {
        NoteView best = null;
        double bestAbs = double.MaxValue;
        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged || n.data.type != NoteType.Tap) continue;
                double a = Math.Abs(t - n.hitTime);
                if (a <= goodTime && a < bestAbs) { best = n; bestAbs = a; }
            }
        // ロングの始点も、押したタイミングで判定する（音・キラキラ）。最終の判定は終点で
        NoteView bestLong = null;
        double bestLongAbs = double.MaxValue;
        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged || n.headDone || n.data.type != NoteType.Long) continue;
                double a = Math.Abs(t - n.hitTime);
                if (a <= goodTime && a < bestLongAbs) { bestLong = n; bestLongAbs = a; }
            }
        if (bestLong != null && bestLongAbs < bestAbs)
        {
            float dtL = (float)(t - bestLong.hitTime);
            float dhL = playerH - bestLong.data.points[0].y;
            Judge jl = Mathf.Abs(dtL) <= perfectTime && Mathf.Abs(dhL) <= perfectHeight ? Judge.Perfect
                     : Mathf.Abs(dhL) <= goodHeight ? Judge.Good : Judge.Miss;
            HeadJudge(bestLong, jl);
            return;
        }
        if (best == null) return;

        float dtSigned = (float)(t - best.hitTime);
        float dh = playerH - best.data.points[0].y;
        Judge j;
        if (Mathf.Abs(dtSigned) <= perfectTime && Mathf.Abs(dh) <= perfectHeight) j = Judge.Perfect;
        else if (Mathf.Abs(dh) <= goodHeight) j = Judge.Good;
        else j = Judge.Miss;

        string timing = dtSigned < -perfectTime ? "早い" : dtSigned > perfectTime ? "遅い" : "ぴったり";
        string height = dh > perfectHeight ? "高い" : dh < -perfectHeight ? "低い" : "ぴったり";
        Apply(best, j, $"タイミング {dtSigned * 1000f:+0;-0;0}ms（{timing}）／高さ {dh:+0.00;-0.00;0.00}（{height}）");
    }

    void UpdateHoldsAndMisses(double t, double dt, bool held)
    {
        holdActive = false;
        holdOnTrack = false;

        foreach (var g in groups)
            foreach (var n in g.notes)
            {
                if (n.judged) continue;

                if (n.data.type == NoteType.Tap)
                {
                    if (t > n.hitTime + goodTime) Apply(n, Judge.Miss, "見逃し");
                    continue;
                }

                // 押さないまま始点を過ぎたら、始点は Miss（音なし）
                if (!n.headDone && t > n.hitTime + goodTime) { n.headDone = true; n.headJudge = 2; }

                // 終点の近くで離したら、そこで終点のタイミング判定
                if (lastHeld && !held && t >= n.endTime - goodTime && t <= n.endTime && n.releaseTime < 0)
                {
                    n.releaseTime = t;
                    FinishLong(n);
                    continue;
                }
                if (lastHeld && !held && t >= n.hitTime && t < n.endTime - goodTime && n.releaseTime < 0)
                    n.releaseTime = t;   // 早く離しすぎた（終点は Good まで）

                if (t >= n.hitTime && t <= n.endTime)
                {
                    float beat = (float)((t - n.measureStart) / BeatSec);
                    float target = n.data.HeightAt(beat);
                    bool ok = held && Mathf.Abs(playerH - target) <= holdTolerance;
                    n.holdTotal += (float)dt;
                    if (ok) n.holdOk += (float)dt;
                    holdActive = true;
                    holdOnTrack |= ok;
                }
                else if (t > n.endTime)
                    FinishLong(n);
            }
        lastHeld = held;
    }

    bool lastHeld;

    /// <summary>ロングの終点：なぞれた割合と、離したタイミングの悪いほうで判定</summary>
    void FinishLong(NoteView n)
    {
        float ratio = n.holdTotal > 0f ? n.holdOk / n.holdTotal : 0f;
        Judge byRatio = ratio >= holdPerfectRatio ? Judge.Perfect : ratio >= holdGoodRatio ? Judge.Good : Judge.Miss;
        Judge byTiming;
        string timing;
        if (n.releaseTime < 0) { byTiming = Judge.Perfect; timing = "最後まで"; }   // 終点まで押し続けた
        else
        {
            double early = n.endTime - n.releaseTime;
            byTiming = early <= perfectTime ? Judge.Perfect : Judge.Good;   // 早く離しすぎても Good まで
            timing = $"{early * 1000:0}ms 早く離した";
        }
        Judge j = (Judge)Mathf.Max((int)byRatio, (int)byTiming);
        Apply(n, j, $"なぞれた割合 {ratio * 100f:0}%／{timing}");
    }

    /// <summary>ロングの始点のタイミング判定：音とキラキラ、始点の花を消す（点数は終点でまとめて）</summary>
    void HeadJudge(NoteView n, Judge j)
    {
        n.headDone = true;
        n.headJudge = (int)j;
        if (j == Judge.Miss) return;
        PlayHitSfx(j);
        if (n.flower != null)
        {
            var p = n.flower.transform.position;
            SpawnHit(j, new Vector3(blackLineX, p.y, p.z), transform);
            headVanish.Add(n);
            n.headVanishAt = Time.time;
            n.headScale = n.flower.transform.localScale;
        }
    }

    readonly List<NoteView> headVanish = new List<NoteView>();

    void UpdateHeadVanish()
    {
        for (int i = headVanish.Count - 1; i >= 0; i--)
        {
            var n = headVanish[i];
            if (n.flower == null || n.vanishAt >= 0f) { headVanish.RemoveAt(i); continue; }
            float u = Mathf.Clamp01((Time.time - n.headVanishAt) / Mathf.Max(0.01f, flowerVanishTime));
            float e = 1f - (1f - u) * (1f - u);
            n.flower.transform.localScale = n.headScale * Mathf.Lerp(1f, flowerVanishScale, e);
            var c = n.flower.color; c.a = Mathf.Min(c.a, 1f - e); n.flower.color = c;
            if (u >= 1f) { n.flower.enabled = false; headVanish.RemoveAt(i); }
        }
    }

    void Apply(NoteView n, Judge j, string detail)
    {
        n.judged = true;
        Color c;
        switch (j)
        {
            case Judge.Perfect: perfect++; combo++; comboPopAt = Time.unscaledTime; c = perfectColor; break;
            case Judge.Good: good++; combo++; comboPopAt = Time.unscaledTime; c = goodColor; break;
            default: miss++; combo = 0; c = missColor; break;
        }
        maxCombo = Mathf.Max(maxCombo, combo);
        if (j == Judge.Miss) c.a = 0.6f;
        n.judgeColor = c;
        SetNoteColor(n, c);   // 思い出せたノートは色づいて戻ってくる（ロングの帯）
        StartVanish(n, j);    // 花は消える（成功ならキラキラ）
        PlayHitSfx(j);
        if (n.inner != null) Shapes.SetColor(n.inner, paperColor);

        lastJudgeText = j.ToString();
        lastJudgeDetail = detail;
        lastJudgeColor = j == Judge.Miss ? Color.gray : new Color(0.75f, 0.5f, 0.05f);
        lastJudgeTime = Time.time;
        NoteJudged?.Invoke(j == Judge.Perfect ? 0 : j == Judge.Good ? 1 : 2, yellowPen != null ? yellowPen.position : Vector3.zero);
    }

    // ------------------------------------------------------------------ HUD

    void OnGUI()
    {
        MelomonyFonts.ApplyToGUI();   // 文字を EB Garamond ＋ しっぽり明朝に
        if (this.phase == Phase.Result) return;   // リザルト（uGUI）の上に文字を重ねない
        float s = Screen.height / 1080f;
        var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s) };
        st.normal.textColor = Color.black;

        string phase = finished ? "おしまい"
            : songTime < 0 ? "カウント"
            : demoActive && playActive ? "いっしょに（お手本とあなたの番）"
            : demoActive ? $"{teacherName}のお手本"
            : playActive ? "あなたの番" : "";

        string dots = "";
        int beatIdx = (int)Math.Floor(songTime / BeatSec);
        int pos = ((beatIdx % beatsPerMeasure) + beatsPerMeasure) % beatsPerMeasure;
        for (int i = 0; i < beatsPerMeasure; i++) dots += i == pos ? "● " : "○ ";

        string measureInfo = hudMeasureIndex >= 0 && measures != null && !finished
            ? $"譜面 {hudMeasureIndex % measures.Count + 1}/{measures.Count} 小節目"
            : "";
        if (this.phase == Phase.Intro) phase = "";
        if (!demoMode && showDebugHud)   // 上の確認用の文字（お手本のターン・小節・判定数）。展示ではオフ
            GUI.Label(new Rect(40 * s, 30 * s, 1400 * s, 50 * s), $"{stageTitle}　　{phase}   {measureInfo}   {(finished || this.phase == Phase.Intro ? "" : dots)}", st);

        var right = new GUIStyle(st) { alignment = TextAnchor.UpperRight, fontSize = Mathf.RoundToInt(26 * s) };
        if (!demoMode && showDebugHud)
            GUI.Label(new Rect(Screen.width - 640 * s, 30 * s, 600 * s, 160 * s),
                $"Perfect {perfect}   Good {good}   Miss {miss}", right);
        DrawCombo(s);

        if (showJudgeText && Time.time - lastJudgeTime < 0.9f && lastJudgeText.Length > 0)
        {
            var big = new GUIStyle(st) { fontSize = Mathf.RoundToInt(64 * s), alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            big.normal.textColor = lastJudgeColor;
            GUI.Label(new Rect(0, 130 * s, Screen.width, 90 * s), lastJudgeText, big);
            var small = new GUIStyle(st) { fontSize = Mathf.RoundToInt(24 * s), alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(0, 215 * s, Screen.width, 40 * s), lastJudgeDetail, small);
        }

        if (finished && !UsesFlow)
        {
            int total = perfect + good + miss;
            float acc = total > 0 ? (perfect + good * 0.5f) / total * 100f : 0f;
            var big = new GUIStyle(st) { fontSize = Mathf.RoundToInt(48 * s), alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(0, 280 * s, Screen.width, 70 * s), $"思い出せた割合 {acc:0.0}%　（Start でもう一度）", big);
        }

        var hint = new GUIStyle(st) { fontSize = Mathf.RoundToInt(22 * s), alignment = TextAnchor.LowerCenter };
        hint.normal.textColor = Color.white;
        string controls = hasGamepad
            ? "左スティック：高さ　A / L / R：ノート（長いノートは押しっぱなし）　Start：ポーズ"
            : "コントローラー未接続：W/S（↑/↓）で高さ　Space：ノート　Esc：ポーズ　R：やり直す";
        GUI.Label(new Rect(0, Screen.height - 70 * s, Screen.width, 50 * s), controls, hint);

        // 重ねて出す画面
        if (this.phase == Phase.Intro && demoMode && demoRT != null)
        {
            // ポップアップ：タイトル → 説明 → お手本の動き（譜面を映したものを、くり返し）→ スタート
            float cw = 1320f, ch = 800f;
            // 下の黒い帯を除いた、上の部分の中央に置く
            UIKit.Fill(UIKit.Full, UIKit.Dim);
            float x = (1920f - cw) * 0.5f;
            float y = Mathf.Max(0f, (1080f - introBottomBand - ch) * 0.5f);
            // 紙は中身より横に広げ、左の破れた縁のぶん左へずらす（見た目の左右の余白をそろえる）
            float cardW = 1415f, cardX = 960f - 600f - 70f - cardW * 0.042f;
            DrawPaperCard(cardX, y, cardW, ch);
            UIKit.Label(UIKit.R(x, y + 40, cw, 70), stageTitle, 46, UIKit.Ink, TextAnchor.MiddleCenter, true);
            UIKit.Label(UIKit.R(x + 110, y + 130, cw - 220, 190), howToPlay, 26, UIKit.Ink, TextAnchor.UpperCenter);
            float dw = cw - 120f, dh = dw * demoRT.height / (float)demoRT.width;
            var dr = UIKit.R(x + 60f, y + 340f, dw, dh);
            GUI.DrawTexture(dr, demoRT, ScaleMode.StretchToFill, false);
            UIKit.Fill(new Rect(dr.x, dr.y - 3f * s, dr.width, 3f * s), UIKit.Ink);   // 窓のふち（上下）
            UIKit.Fill(new Rect(dr.x, dr.yMax, dr.width, 3f * s), UIKit.Ink);
            DrawComboIn(dr, 0f);
            UIKit.Label(UIKit.R(x, y + 340f + dh + 20f, cw, 40), "お手本の動き", 22, UIKit.Sub, TextAnchor.MiddleCenter);
            UIKit.Label(UIKit.R(x, y + ch - 90f, cw, 60), "Aボタンを押してスタート", 36, UIKit.Blue, TextAnchor.MiddleCenter, true);
        }
        else if (this.phase == Phase.Intro)
        {
            UIKit.Fill(UIKit.Full, UIKit.Dim);
            float x = (1920f - 1100f) * 0.5f, y = (1080f - introBottomBand - 640f) * 0.5f;
            DrawPaperCard(x, y, 1100f, 640f);
            UIKit.Label(UIKit.R(x + 60, y + 50, 980, 80), stageTitle, 48, UIKit.Ink, TextAnchor.MiddleLeft, true);
            UIKit.Label(UIKit.R(x + 60, y + 150, 980, 280), howToPlay, 30, UIKit.Ink, TextAnchor.UpperLeft);
            UIKit.Label(UIKit.R(x, y + 460, 1100, 70), "Aボタンを押してスタート", 36, UIKit.Blue, TextAnchor.MiddleCenter, true);
        }
        else if (this.phase == Phase.Paused)
        {
            var items = PauseItems;
            UIKit.Card(900, 160 + items.Length * 84 + 40, out float x, out float y);
            UIKit.Label(UIKit.R(x, y + 40, 900, 80), "ポーズ", 48, UIKit.Ink, TextAnchor.MiddleCenter, true);
            UIKit.Menu(x + 60, y + 150, 780, items, pauseSel);
        }
        else if (finished && UsesFlow)
        {
            FinishBanner.Draw(Time.unscaledTime - finishStartedAt);
        }
    }

    Texture2D paperCardTex;
    bool paperCardTried;

    /// <summary>ポップアップの台紙（手描きの紙 UI_PopupCard）。見つからなければ無地の紙</summary>
    void DrawPaperCard(float x, float y, float w, float h)
    {
        if (!paperCardTried) { paperCardTex = Resources.Load<Texture2D>("UI/UI_PopupCard"); paperCardTried = true; }
        if (paperCardTex != null) GUI.DrawTexture(UIKit.R(x, y, w, h), paperCardTex, ScaleMode.StretchToFill, true);
        else
        {
            UIKit.Fill(UIKit.R(x, y, w, h), UIKit.Paper);
            UIKit.Fill(UIKit.R(x, y, w, 8f), UIKit.Ink);
        }
    }

    // ------------------------------------------------------------------ combo

    float comboPopAt = -10f;
    GUIStyle comboNumStyle, comboWordStyle;

    /// <summary>
    /// 大きな数字と、その下に数字（2桁ぶん）の幅にそろえた「COMBO」。
    /// 場所は、語り部の線が届く右端と、紙の右端のあいだの余白。
    /// </summary>
    void DrawCombo(float s)
    {
        if (demoMode) return;   // デモ中はポップアップの窓の中に出す
        if (!showComboBig || combo < comboMinToShow || finished || phase == Phase.Paused) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 sp = cam.WorldToScreenPoint(ComboWorldPos(cam));
        DrawComboAt(sp.x, Screen.height - sp.y, s);   // OnGUI は上が 0
    }

    Vector3 ComboWorldPos(Camera cam)
    {
        float halfW = cam.orthographicSize * cam.aspect;
        float x = comboAutoX ? (blackLineX + measureLength + cam.transform.position.x + halfW) * 0.5f : comboX;
        return new Vector3(x, comboY, 0f);
    }

    /// <summary>デモの窓の中にコンボを出す（窓の大きさに合わせて縮める）</summary>
    void DrawComboIn(Rect r, float unused)
    {
        if (!showComboBig || combo < comboMinToShow || demoCam == null) return;
        var main = Camera.main;
        if (main == null) return;
        Vector3 vp = demoCam.WorldToViewportPoint(ComboWorldPos(main));
        float cx = r.x + vp.x * r.width, cy = r.y + (1f - vp.y) * r.height;
        // 本番の画面で紙が占める高さに対する、窓の高さの割合で縮める
        float paperPx = (paperTopY - paperBottomY) / (main.orthographicSize * 2f) * Screen.height;
        float k = r.height / Mathf.Max(1f, paperPx);
        DrawComboAt(cx, cy, Screen.height / 1080f * k);
    }

    void DrawComboAt(float cx, float cy, float s)
    {
        // 増えた瞬間に少し大きく
        float u = Mathf.Clamp01((Time.unscaledTime - comboPopAt) / 0.18f);
        float pop = 1f + 0.18f * (1f - u) * (1f - u);
        int numSize = Mathf.Max(8, Mathf.RoundToInt(comboFontSize * s * pop));

        if (comboNumStyle == null) comboNumStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, wordWrap = false };
        if (comboWordStyle == null) comboWordStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, wordWrap = false };
        comboNumStyle.font = comboWordStyle.font = GUI.skin.font;
        comboNumStyle.fontSize = numSize;
        comboNumStyle.normal.textColor = comboWordStyle.normal.textColor = comboColor;

        // 「COMBO」の幅を、2桁の数字の幅にそろえる
        Vector2 two = comboNumStyle.CalcSize(new GUIContent("88"));
        comboWordStyle.fontSize = 100;
        Vector2 word100 = comboWordStyle.CalcSize(new GUIContent("COMBO"));
        comboWordStyle.fontSize = Mathf.Max(6, Mathf.RoundToInt(100f * two.x / Mathf.Max(1f, word100.x)));
        Vector2 word = comboWordStyle.CalcSize(new GUIContent("COMBO"));

        string text = combo.ToString();
        Vector2 num = comboNumStyle.CalcSize(new GUIContent(text));
        float gap = -numSize * 0.12f;   // 数字の下の余白を少し詰める
        float total = num.y + gap + word.y;
        float top = cy - total * 0.5f;
        GUI.Label(new Rect(cx - num.x * 0.5f, top, num.x, num.y), text, comboNumStyle);
        GUI.Label(new Rect(cx - word.x * 0.5f, top + num.y + gap, word.x, word.y), "COMBO", comboWordStyle);
    }

    // ------------------------------------------------------------------ sample

    const string DefaultChart = @"
# 1小節目：まずは同じ高さで3拍
tap 0 0.5
tap 1 0.5
tap 2 0.5
---
# 2小節目：だんだん上がる
tap 0 0.2
tap 1 0.5
tap 2 0.8
---
# 3小節目：スケッチのロングノート
long 0 0.8 | 1 0.75 | 2 0.3 | 2.75 0.15
---
# 4小節目：8分音符まじり
tap 0 0.3
tap 0.5 0.6
tap 1 0.3
tap 2 0.8
---
# 5小節目：タップ → 短いロング → タップ
tap 0 0.5
long 1 0.2 | 2 0.8
tap 2.5 0.5
---
# 6小節目：揺れるロング
long 0 0.5 | 0.75 0.85 | 1.5 0.2 | 2.25 0.85 | 3 0.5
";
}
