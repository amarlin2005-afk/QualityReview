using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unity のメニュー「Melomony」から、マップのシーンとリザルトの UI を自動で組み立てる。
/// できたものは仮の見た目なので、画像や文字はあとで自由に差し替えてよい。
/// </summary>
public static class MelomonySetup
{
    static readonly Color Ink = new Color(0.08f, 0.09f, 0.11f, 1f);
    static readonly Color Paper = new Color(0.98f, 0.97f, 0.95f, 1f);
    static readonly Color Gold = new Color(0.88f, 0.64f, 0.13f, 1f);
    static readonly Color Blue = new Color(0.12f, 0.31f, 0.55f, 1f);

    // ------------------------------------------------------------------ マップ

    [MenuItem("Melomony/1. マップを組み立てる（今開いているシーンに追加）")]
    static void BuildMap()
    {
        var square = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // カメラ
        var cam = Camera.main;
        if (cam == null)
        {
            var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = cgo.AddComponent<Camera>();
            cgo.AddComponent<AudioListener>();
            Undo.RegisterCreatedObjectUndo(cgo, "Melomony");
        }
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.85f, 0.82f, 1f);
        cam.transform.position = new Vector3(0f, 0f, -10f);
        var follow = cam.GetComponent<MapCameraFollow>();
        if (follow == null) follow = Undo.AddComponent<MapCameraFollow>(cam.gameObject);

        // 地面（仮）と、外に出られない壁
        var ground = NewSprite("Ground", square, Paper, new Vector3(0f, 0f, 0f), Vector3.one, -10);
        FitGround(ground, new Vector2(16f, 9f));
        var bounds = new GameObject("MapBounds");
        Undo.RegisterCreatedObjectUndo(bounds, "Melomony");
        Wall(bounds.transform, "Top", new Vector2(0f, 5f), new Vector2(18f, 1f));
        Wall(bounds.transform, "Bottom", new Vector2(0f, -5f), new Vector2(18f, 1f));
        Wall(bounds.transform, "Left", new Vector2(-8.5f, 0f), new Vector2(1f, 11f));
        Wall(bounds.transform, "Right", new Vector2(8.5f, 0f), new Vector2(1f, 11f));

        // プレイヤー（仮の丸）
        var player = NewSprite("Player", knob, Gold, new Vector3(-4f, 0f, 0f), Vector3.one, 5);
        FitWorldSize(player, 0.8f);
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        player.AddComponent<CircleCollider2D>().radius = LocalHalfWidth(player);
        var mapPlayer = player.AddComponent<MapPlayer>();
        follow.target = player.transform;

        // 音楽の断片（仮の丸）と、近づいたときの光（仮の輪）
        var frag = NewSprite("MusicFragment", knob, Blue, new Vector3(3.5f, 0.5f, 0f), Vector3.one, 4);
        FitWorldSize(frag, 0.7f);
        var fragment = frag.AddComponent<MusicFragment>();
        var glow = NewSprite("FocusGlow", knob, new Color(Gold.r, Gold.g, Gold.b, 0.35f), Vector3.zero, Vector3.one, 3);
        glow.transform.SetParent(frag.transform, false);
        FitWorldSize(glow, 2.4f);
        glow.SetActive(false);
        fragment.focusObject = glow;
        var guids = AssetDatabase.FindAssets("t:StageConfig");
        if (guids.Length > 0)
            fragment.stage = AssetDatabase.LoadAssetAtPath<StageConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));

        // 画面の文字とポップアップ
        var canvas = NewCanvas("MapCanvas", 10);
        var clear = NewText(canvas.transform, "ClearCount", "STAGE 01　クリア回数　0", 34, TextAnchor.UpperLeft, Ink,
            new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(900f, 60f));
        var prompt = NewText(canvas.transform, "Prompt", "A：しらべる", 40, TextAnchor.MiddleCenter, Ink,
            new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(800f, 70f));
        var toast = NewText(canvas.transform, "Toast", "", 32, TextAnchor.MiddleCenter, Blue,
            new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 60f));

        var popupRoot = NewImage(canvas.transform, "StagePopup", new Color(0f, 0f, 0f, 0.5f), Vector2.zero, Vector2.zero, Vector2.zero, true);
        var card = NewImage(popupRoot.transform, "Card", Paper, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 680f));
        NewImage(card.transform, "TopLine", Ink, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(1100f, 8f));
        var label = NewText(card.transform, "Label", "STAGE 01", 34, TextAnchor.MiddleLeft, Blue,
            new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(960f, 50f));
        var title = NewText(card.transform, "Title", "メロディ編", 60, TextAnchor.MiddleLeft, Ink,
            new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(960f, 90f));
        title.fontStyle = FontStyle.Bold;
        var desc = NewText(card.transform, "Description", "説明文", 30, TextAnchor.UpperLeft, Ink,
            new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(960f, 200f));
        var playBg = NewImage(card.transform, "PlayButton", Ink, new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(560f, 80f));
        var playText = NewText(playBg.transform, "Text", "PLAY", 38, TextAnchor.MiddleCenter, Paper,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 80f));
        var backBg = NewImage(card.transform, "BackButton", new Color(Ink.r, Ink.g, Ink.b, 0.08f), new Vector2(0.5f, 0f), new Vector2(0f, 85f), new Vector2(560f, 80f));
        var backText = NewText(backBg.transform, "Text", "BACK", 38, TextAnchor.MiddleCenter, Ink,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 80f));

        var popup = popupRoot.AddComponent<StagePopupUI>();
        popup.root = popupRoot;
        popup.labelText = label;
        popup.titleText = title;
        popup.descriptionText = desc;
        popup.playBackground = playBg.GetComponent<Image>();
        popup.backBackground = backBg.GetComponent<Image>();
        popup.playText = playText;
        popup.backText = backText;
        popupRoot.SetActive(false);

        // 進行の管理
        var flowGo = new GameObject("MapFlow");
        Undo.RegisterCreatedObjectUndo(flowGo, "Melomony");
        var flow = flowGo.AddComponent<MapFlow>();
        flow.player = mapPlayer;
        flow.cameraFollow = follow;
        flow.popup = popup;
        flow.fragments = new[] { fragment };
        flow.clearCountText = clear;
        flow.promptText = prompt;
        flow.toastText = toast;

        EditorSceneManager.MarkSceneDirty(flowGo.scene);
        Selection.activeGameObject = flowGo;
        Debug.Log("[Melomony] マップを組み立てました。MusicFragment の Stage に Stage Config が入っているか確認し、シーンを保存してください。");
        if (fragment.stage == null) Debug.LogWarning("[Melomony] Stage Config が見つからなかったので、MusicFragment の Stage は空です");
    }

    // ------------------------------------------------------------------ リザルト

    [MenuItem("Melomony/2. リザルトを組み立てる（リズムゲームのシーンで実行）")]
    static void BuildResult()
    {
        var rg = Object.FindFirstObjectByType<RhythmGame>();
        if (rg == null)
        {
            EditorUtility.DisplayDialog("Melomony", "このシーンに RhythmGame が見つかりません。リズムゲームのシーン（Performer）を開いてから実行してください。", "OK");
            return;
        }

        var canvas = NewCanvas("ResultCanvas", 50);
        var root = NewImage(canvas.transform, "ResultOverlay", new Color(0f, 0f, 0f, 0.5f), Vector2.zero, Vector2.zero, Vector2.zero, true);
        var card = NewImage(root.transform, "Card", Paper, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 700f));
        NewImage(card.transform, "TopLine", Gold, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(1100f, 8f));
        var heading = NewText(card.transform, "Heading", "STAGE CLEAR", 84, TextAnchor.MiddleCenter, Gold,
            new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1000f, 120f));
        heading.fontStyle = FontStyle.Bold;
        var score = NewText(card.transform, "Score", "", 36, TextAnchor.MiddleCenter, Ink,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1000f, 200f));
        var count = NewText(card.transform, "ClearCount", "ステージクリア回数　1", 34, TextAnchor.MiddleCenter, Blue,
            new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(1000f, 60f));
        var ret = NewText(card.transform, "Return", "A：RETURN TO MAP", 38, TextAnchor.MiddleCenter, Ink,
            new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1000f, 70f));

        var ui = root.AddComponent<ResultOverlayUI>();
        ui.root = root;
        ui.headingText = heading;
        ui.scoreText = score;
        ui.clearCountText = count;
        ui.returnText = ret;
        root.SetActive(false);

        var session = Object.FindFirstObjectByType<StageSession>();
        if (session == null)
        {
            var go = new GameObject("StageSession");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            session = go.AddComponent<StageSession>();
        }
        session.rhythmGame = rg;
        session.resultUI = ui;

        EditorSceneManager.MarkSceneDirty(rg.gameObject.scene);
        Selection.activeGameObject = session.gameObject;
        Debug.Log("[Melomony] リザルトと StageSession を組み立てました。シーンを保存してください。");
    }

    [MenuItem("Melomony/3. マップの見た目の大きさを直す（作ったあとに実行）")]
    static void FixSizes()
    {
        int n = 0;
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player != null && player.GetComponent<SpriteRenderer>() != null)
        {
            Undo.RecordObject(player.transform, "Melomony");
            FitWorldSize(player.gameObject, 0.8f);
            var col = player.GetComponent<CircleCollider2D>();
            if (col != null) { Undo.RecordObject(col, "Melomony"); col.radius = LocalHalfWidth(player.gameObject); }
            n++;
        }
        foreach (var f in Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None))
        {
            if (f.GetComponent<SpriteRenderer>() == null) continue;
            Undo.RecordObject(f.transform, "Melomony");
            FitWorldSize(f.gameObject, 0.7f);
            if (f.focusObject != null && f.focusObject.GetComponent<SpriteRenderer>() != null)
            {
                bool was = f.focusObject.activeSelf;
                f.focusObject.SetActive(true);   // 大きさを測るため一瞬だけ表示
                Undo.RecordObject(f.focusObject.transform, "Melomony");
                FitWorldSize(f.focusObject, 2.4f);
                f.focusObject.SetActive(was);
            }
            n++;
        }
        var ground = GameObject.Find("Ground");
        if (ground != null && ground.GetComponent<SpriteRenderer>() != null)
        {
            Undo.RecordObject(ground.transform, "Melomony");
            Undo.RecordObject(ground.GetComponent<SpriteRenderer>(), "Melomony");
            FitGround(ground, new Vector2(16f, 9f));
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"[Melomony] {n} 個の見た目の大きさを直しました。シーンを保存してください。");
    }

    /// <summary>画像の元の大きさに関係なく、ワールドでの幅が size になるように拡大する</summary>
    static void FitWorldSize(GameObject go, float size)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        float w = sr.sprite.bounds.size.x;
        if (w <= 0.0001f) return;
        float parent = go.transform.parent != null ? go.transform.parent.lossyScale.x : 1f;
        if (Mathf.Abs(parent) < 0.0001f) parent = 1f;
        float k = size / (w * parent);
        go.transform.localScale = new Vector3(k, k, 1f);
    }

    /// <summary>地面：枠のある画像なら角を保ったまま引き伸ばし、なければ拡大</summary>
    static void FitGround(GameObject go, Vector2 size)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        go.transform.localScale = Vector3.one;
        if (sr.sprite.border.sqrMagnitude > 0f)
        {
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
        }
        else
        {
            var b = sr.sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
        }
    }

    static float LocalHalfWidth(GameObject go)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        return sr != null && sr.sprite != null ? sr.sprite.bounds.extents.x : 0.5f;
    }

    // ------------------------------------------------------------------ 横スクロールのマップ

    const string BgName = "Map_Background";
    const string FgName = "Map_Foreground";
    const string FlowerName = "Flower_";
    const float WalkY = -1.5f;   // プレイヤー（の中心）が歩く高さ。あとで Player の Y を動かしてよい

    [MenuItem("Melomony/4. 横スクロールのマップに作り替える（マップのシーンで実行）")]
    static void BuildSideScroll()
    {
        var bg = FindSprite(BgName);
        var fg = FindSprite(FgName);
        if (bg == null) Debug.LogWarning($"[Melomony] 背景の画像 {BgName} が見つかりません。画像の名前を {BgName} にしてプロジェクトに入れてください");
        if (fg == null) Debug.LogWarning($"[Melomony] 手前の画像 {FgName} が見つかりません（なくても動きます）");

        // 1) 古い仮の地面と壁を止める（消さずに非表示）
        foreach (var n in new[] { "Ground", "MapBounds" })
        {
            var g = GameObject.Find(n);
            if (g != null) { Undo.RecordObject(g, "Melomony"); g.SetActive(false); }
        }

        // 2) 絵（背景と手前）
        var art = Object.FindFirstObjectByType<MapArt>();
        if (art == null)
        {
            var root = new GameObject("MapArt");
            Undo.RegisterCreatedObjectUndo(root, "Melomony");
            art = root.AddComponent<MapArt>();
            art.backgroundRenderer = new GameObject("Background").AddComponent<SpriteRenderer>();
            art.backgroundRenderer.transform.SetParent(root.transform, false);
            art.foregroundRenderer = new GameObject("Foreground").AddComponent<SpriteRenderer>();
            art.foregroundRenderer.transform.SetParent(root.transform, false);
        }
        Undo.RecordObject(art, "Melomony");
        if (bg != null) art.background = bg;
        if (fg != null) art.foreground = fg;
        art.Refresh();
        var b = art.WorldBounds;

        // 3) カメラ：横だけ追いかけ、絵の外は映さない
        var cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam, "Melomony");
            cam.orthographic = true;
            cam.orthographicSize = art.viewHeight * 0.5f;
            var follow = cam.GetComponent<MapCameraFollow>();
            if (follow == null) follow = Undo.AddComponent<MapCameraFollow>(cam.gameObject);
            Undo.RecordObject(follow, "Melomony");
            follow.art = art;
            follow.followY = false;
            follow.clamp = false;
        }

        // 4) プレイヤー：左右だけ、地面の高さに置く（にじませない＝普通のマテリアルのまま）
        var player = Object.FindFirstObjectByType<MapPlayer>();
        float startX = b.min.x + 3f;
        if (player != null)
        {
            Undo.RecordObject(player, "Melomony");
            Undo.RecordObject(player.transform, "Melomony");
            player.horizontalOnly = true;
            player.art = art;
            player.transform.position = new Vector3(startX, WalkY, 0f);
            var sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) { Undo.RecordObject(sr, "Melomony"); sr.sortingOrder = 10; }
        }

        // 5) ステージの目印：花の絵にして、にじみの見た目を付ける
        var mat = InkMaterialAsset();
        var flowers = new[] { FindSprite(FlowerName + "pink"), FindSprite(FlowerName + "green"), FindSprite(FlowerName + "white") };
        var frags = Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None);
        System.Array.Sort(frags, (x, y) => x.transform.position.x.CompareTo(y.transform.position.x));
        for (int i = 0; i < frags.Length; i++)
        {
            var f = frags[i];
            var sr = f.GetComponent<SpriteRenderer>();
            if (sr == null) continue;
            Undo.RecordObject(sr, "Melomony");
            Undo.RecordObject(f.transform, "Melomony");
            var fl = flowers[i % flowers.Length];
            if (fl != null) { sr.sprite = fl; sr.color = Color.white; }
            sr.sortingOrder = 5;
            float x = Mathf.Lerp(b.min.x + 7f, b.max.x - 5f, frags.Length <= 1 ? 0.25f : (float)i / (frags.Length - 1));
            f.transform.position = new Vector3(x, WalkY - 0.5f, 0f);
            FitWorldSize(f.gameObject, 2.0f);
            var look = f.GetComponent<StageInkLook>();
            if (look == null) look = Undo.AddComponent<StageInkLook>(f.gameObject);
            Undo.RecordObject(look, "Melomony");
            look.inkMaterial = mat;
            look.target = sr;
            if (mat != null) sr.sharedMaterial = mat;
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Selection.activeGameObject = art.gameObject;
        Debug.Log($"[Melomony] 横スクロールのマップに作り替えました（ステージの目印 {frags.Length} 個）。シーンを保存してください。");
    }

    [MenuItem("Melomony/5. プレイヤーを仮の四角にする（大きく・少し上に）")]
    static void PlaceholderPlayer()
    {
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player == null) { Debug.LogWarning("[Melomony] Player が見つかりません"); return; }
        var sr = player.GetComponent<SpriteRenderer>();
        var sprite = FindSprite("Player_placeholder");
        if (sr == null || sprite == null) { Debug.LogWarning("[Melomony] Player_placeholder の画像が見つかりません"); return; }
        Undo.RecordObject(sr, "Melomony");
        Undo.RecordObject(player.transform, "Melomony");
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = 10;
        FitWorldSize(player.gameObject, 1.4f);   // 幅 1.4（高さ 2.0）
        var p = player.transform.position;
        player.transform.position = new Vector3(p.x, WalkY, 0f);
        var col = player.GetComponent<CircleCollider2D>();
        if (col != null) { Undo.RecordObject(col, "Melomony"); col.radius = LocalHalfWidth(player.gameObject); }
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("[Melomony] プレイヤーを仮の四角にしました。シーンを保存してください。");
    }

    [MenuItem("Melomony/6. 手前のレイヤーを並べる（Map_Foreground と Map_Front2〜）")]
    static void BuildFrontLayers()
    {
        var art = Object.FindFirstObjectByType<MapArt>();
        if (art == null) { Debug.LogWarning("[Melomony] MapArt がありません。先にメニュー4を実行してください"); return; }
        Undo.RecordObject(art, "Melomony");
        var fg = FindSprite(FgName);
        if (fg != null) art.foreground = fg;
        art.foregroundParallax = 0.1f;

        var list = new System.Collections.Generic.List<MapArt.FrontLayer>();
        for (int n = 2; n <= 9; n++)
        {
            var s = FindSprite("Map_Front" + n);
            if (s == null) break;
            var old = art.moreForegrounds != null && art.moreForegrounds.Length > list.Count ? art.moreForegrounds[list.Count] : null;
            var r = old != null ? old.renderer : null;
            if (r == null)
            {
                var go = new GameObject("Front" + n);
                Undo.RegisterCreatedObjectUndo(go, "Melomony");
                go.transform.SetParent(art.transform, false);
                r = go.AddComponent<SpriteRenderer>();
            }
            list.Add(new MapArt.FrontLayer { sprite = s, renderer = r, parallax = 0.1f + 0.05f * (n - 1) });
        }
        art.moreForegrounds = list.ToArray();
        art.Refresh();
        EditorSceneManager.MarkSceneDirty(art.gameObject.scene);
        Debug.Log($"[Melomony] 手前のレイヤーを {1 + list.Count} 枚並べました。シーンを保存してください。");
    }

    [MenuItem("Melomony/7. 後景のレイヤーを並べる（Map_Background と Map_Back2〜）")]
    static void BuildBackLayers()
    {
        var art = Object.FindFirstObjectByType<MapArt>();
        if (art == null) { Debug.LogWarning("[Melomony] MapArt がありません。先にメニュー4を実行してください"); return; }
        Undo.RecordObject(art, "Melomony");
        var bg = FindSprite(BgName);
        if (bg != null) art.background = bg;
        art.backgroundFollow = 0.2f;   // 一番奥（塗り）：一番手前の後景と完全に同じ動き

        var sprites = new System.Collections.Generic.List<Sprite>();
        for (int n = 2; n <= 9; n++) { var s = FindSprite("Map_Back" + n); if (s == null) break; sprites.Add(s); }
        var list = new System.Collections.Generic.List<MapArt.BackLayer>();
        for (int i = 0; i < sprites.Count; i++)
        {
            var old = art.moreBackgrounds != null && art.moreBackgrounds.Length > i ? art.moreBackgrounds[i] : null;
            var r = old != null ? old.renderer : null;
            if (r == null)
            {
                var go = new GameObject("Back" + (i + 2));
                Undo.RegisterCreatedObjectUndo(go, "Melomony");
                go.transform.SetParent(art.transform, false);
                r = go.AddComponent<SpriteRenderer>();
            }
            // 一番奥と一番手前の後景は同じ動き（0.2）、間のものだけずれる
            bool front = i == sprites.Count - 1;
            float follow = front ? 0.2f : 0.3f;   // 一番手前の後景は奥と同じ。間のレイヤーだけ少しずらす
            list.Add(new MapArt.BackLayer { sprite = sprites[i], renderer = r, follow = follow });
        }
        art.moreBackgrounds = list.ToArray();
        art.Refresh();
        EditorSceneManager.MarkSceneDirty(art.gameObject.scene);
        Debug.Log($"[Melomony] 後景のレイヤーを {1 + list.Count} 枚並べました。シーンを保存してください。");
    }

    const float FeetY = -2.6f;          // プレイヤーの足もとの高さ
    const float PlayerHeight = 3.0f;    // プレイヤーの絵の高さ（ワールド単位）

    [MenuItem("Melomony/8. プレイヤーを差し替えられる形にする（Player_noel の絵）")]
    static void BuildPlayerVisual()
    {
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player == null) { Debug.LogWarning("[Melomony] Player が見つかりません"); return; }
        var sprite = FindSprite("Player_noel");
        if (sprite == null) { Debug.LogWarning("[Melomony] Player_noel の画像が見つかりません"); return; }
        SetPivotBottom(sprite);
        sprite = FindSprite("Player_noel");

        // 1) Player 本体の絵は消す（動きと当たり判定だけを持つ）
        var rootSr = player.GetComponent<SpriteRenderer>();
        if (rootSr != null) Undo.DestroyObjectImmediate(rootSr);

        // 2) 見た目は子の Visual に分ける（あとで Spine に置き換えるのはここだけ）
        var old = player.transform.Find("Visual");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var vis = new GameObject("Visual");
        Undo.RegisterCreatedObjectUndo(vis, "Melomony");
        vis.transform.SetParent(player.transform, false);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 10;
        float k = PlayerHeight / Mathf.Max(0.0001f, sprite.bounds.size.y);
        vis.transform.localScale = new Vector3(k, k, 1f);
        var pv = vis.AddComponent<PlayerSpriteVisual>();
        pv.spriteRenderer = sr;

        // 3) Player の位置＝足もと
        Undo.RecordObject(player, "Melomony");
        Undo.RecordObject(player.transform, "Melomony");
        player.transform.localScale = Vector3.one;
        var p = player.transform.position;
        float x = p.x;
        var art = Object.FindFirstObjectByType<MapArt>();
        if (art != null && Camera.main != null)
        {
            var vb = art.ViewableBounds(Camera.main);   // 画面の端で切れない位置に置く
            x = Mathf.Clamp(x, vb.min.x + 2f, vb.max.x - 2f);
        }
        player.transform.position = new Vector3(x, FeetY, 0f);
        player.visual = pv;
        player.spriteRenderer = null;
        var col = player.GetComponent<CircleCollider2D>();
        if (col != null) { Undo.RecordObject(col, "Melomony"); col.radius = 0.4f; col.offset = new Vector2(0f, 0.4f); }

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("[Melomony] プレイヤーの見た目を Visual に分けました。Spine に替えるときは Visual だけ置き換えます。シーンを保存してください。");
    }

    /// <summary>キャラの絵は足もとを基準点（Pivot）にする</summary>
    static void SetPivotBottom(Sprite s)
    {
        var path = AssetDatabase.GetAssetPath(s);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (st.spriteAlignment == (int)SpriteAlignment.BottomCenter) return;
        st.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
    }

    [MenuItem("Melomony/9. 世界の端の目印を置く（左右）")]
    static void BuildWorldEnds()
    {
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player == null) { Debug.LogWarning("[Melomony] Player が見つかりません"); return; }
        var art = Object.FindFirstObjectByType<MapArt>();
        float left = -8f, right = 8f;
        if (art != null && Camera.main != null)
        {
            // 最初は、今の自動の範囲（画面の端で切れないところ）に置く
            var vb = art.ViewableBounds(Camera.main);
            float half = player.visual != null ? player.visual.HalfWidth : 0.5f;
            left = vb.min.x + player.edgeMargin + half;
            right = vb.max.x - player.edgeMargin - half;
        }
        Undo.RecordObject(player, "Melomony");
        player.leftEnd = Marker("WorldEnd_Left", left, player.leftEnd);
        player.rightEnd = Marker("WorldEnd_Right", right, player.rightEnd);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject = player.rightEnd.gameObject;
        Debug.Log("[Melomony] 世界の端の目印を置きました。Scene ビューの赤い線を左右に動かして調整し、シーンを保存してください。");
    }

    static Transform Marker(string name, float x, Transform existing)
    {
        var t = existing;
        if (t == null) { var g = GameObject.Find(name); if (g != null) t = g.transform; }
        if (t == null)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            go.AddComponent<WorldEndMarker>();
            t = go.transform;
            t.position = new Vector3(x, 0f, 0f);
        }
        return t;
    }

    // 描いてもらった赤線（背景の絵の上）を、ワールド座標に直した点（左から順）
    static readonly Vector2[] PathPoints =
    {
        new Vector2(-6.6f, -0.65f),
        new Vector2(-1.1f, -2.4f),
        new Vector2(3.6f, -0.35f),
        new Vector2(5.3f, -0.17f),
        new Vector2(8.8f, -0.08f),
    };

    [MenuItem("Melomony/10. 動線（歩く道）を置く")]
    static void BuildWalkPath()
    {
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player == null) { Debug.LogWarning("[Melomony] Player が見つかりません"); return; }

        var path = Object.FindFirstObjectByType<WalkPath>();
        if (path == null)
        {
            var go = new GameObject("WalkPath");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            path = go.AddComponent<WalkPath>();
            for (int i = 0; i < PathPoints.Length; i++)
            {
                var pt = new GameObject("Point" + (i + 1));
                Undo.RegisterCreatedObjectUndo(pt, "Melomony");
                pt.transform.SetParent(go.transform, false);
                pt.transform.position = new Vector3(PathPoints[i].x, PathPoints[i].y, 0f);
            }
        }

        // プレイヤーを道の上に置く（世界の端の目印は、道の両端に任せるので外す）
        Undo.RecordObject(player, "Melomony");
        Undo.RecordObject(player.transform, "Melomony");
        player.path = path;
        player.leftEnd = null;
        player.rightEnd = null;
        foreach (var n in new[] { "WorldEnd_Left", "WorldEnd_Right" })
        {
            var g = GameObject.Find(n);
            if (g != null) { Undo.RecordObject(g, "Melomony"); g.SetActive(false); }
        }
        float sx = path.MinX + 1f;
        player.transform.position = new Vector3(sx, path.HeightAt(sx), 0f);

        // ステージの目印も、道のそばに寄せる
        foreach (var f in Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(f.transform, "Melomony");
            var fp = f.transform.position;
            float fx = Mathf.Clamp(fp.x, path.MinX + 0.5f, path.MaxX - 0.5f);
            f.transform.position = new Vector3(fx, path.HeightAt(fx) + 0.6f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject = path.gameObject;
        Debug.Log("[Melomony] 動線を置きました。Scene ビューの黄色い線の点（WalkPath の子）を動かして調整し、シーンを保存してください。");
    }

    [MenuItem("Melomony/11. 動線にパース（大きさ）を付けて、少し下げる")]
    static void PathPerspective()
    {
        var path = Object.FindFirstObjectByType<WalkPath>();
        if (path == null) { Debug.LogWarning("[Melomony] WalkPath がありません。先にメニュー10を実行してください"); return; }
        var t = path.transform;
        // 左から順に並べ替えて、手前（低いところ）は大きく、右の奥は小さく
        var list = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < t.childCount; i++) list.Add(t.GetChild(i));
        list.Sort((a, b) => a.position.x.CompareTo(b.position.x));
        float[] preset = { 1.0f, 1.15f, 0.95f, 0.88f, 0.78f };
        float topY = float.NegativeInfinity, lowY = float.PositiveInfinity;
        foreach (var c in list) { topY = Mathf.Max(topY, c.position.y); lowY = Mathf.Min(lowY, c.position.y); }
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            Undo.RecordObject(c, "Melomony");
            c.position += new Vector3(0f, -0.4f, 0f);   // 全体を少し下げる
            var pt = c.GetComponent<WalkPathPoint>();
            if (pt == null) pt = Undo.AddComponent<WalkPathPoint>(c.gameObject);
            Undo.RecordObject(pt, "Melomony");
            if (list.Count == preset.Length) pt.scale = preset[i];
            else pt.scale = Mathf.Lerp(1.15f, 0.8f, Mathf.InverseLerp(lowY, topY, c.position.y));
        }
        // ステージの花も一緒に下げる
        foreach (var f in Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(f.transform, "Melomony");
            var fp = f.transform.position;
            f.transform.position = new Vector3(fp.x, path.HeightAt(fp.x) + 0.6f, 0f);
        }
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player != null)
        {
            Undo.RecordObject(player.transform, "Melomony");
            var pp = player.transform.position;
            player.transform.position = new Vector3(pp.x, path.HeightAt(pp.x), 0f);   // 大きさ（Scale）はシーンの値のまま。パースは再生中に掛け算される
        }
        EditorSceneManager.MarkSceneDirty(path.gameObject.scene);
        Selection.activeGameObject = path.gameObject;
        Debug.Log("[Melomony] 動線にパースを付けて、0.4 下げました。WalkPath を選ぶと Scene ビューで点を動かせます。シーンを保存してください。");
    }

    [MenuItem("Melomony/12. リズムゲームの上に、ノエルと花の場面を置く")]
    static void BuildRhythmVignette()
    {
        var rg = Object.FindFirstObjectByType<RhythmGame>();
        string backTo = null;
        if (rg == null)
        {
            // 今のシーンにリズムゲームがなければ、Performer シーンを開いて組み立て、終わったら元のシーンに戻る
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            rg = Object.FindFirstObjectByType<RhythmGame>();
            if (rg == null) { Debug.LogWarning("[Melomony] Performer シーンに RhythmGame がありません"); return; }
        }
        var v = Object.FindFirstObjectByType<RhythmVignette>();
        if (v == null)
        {
            var go = new GameObject("RhythmVignette");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            v = go.AddComponent<RhythmVignette>();
        }
        Undo.RecordObject(v, "Melomony");
        v.rhythmGame = rg;
        var layers = new System.Collections.Generic.List<Sprite>();
        foreach (var n in new[] { BgName, "Map_Back2", "Map_Back3" }) { var sp = FindSprite(n); if (sp != null) layers.Add(sp); }
        v.mapLayers = layers.ToArray();
        v.noelSprite = FindSprite("Player_noel");
        v.flowerSprite = FindSprite(FlowerName + "pink");
        v.glowSprite = FindSprite("Glow_dot");
        var frame = FindSprite("Banner_Frame");
        if (frame != null) v.frameSprite = frame;
        var under = FindSprite("Banner_FrameUnder");
        if (under != null) v.underFrameSprite = under;
        v.inkMaterial = InkMaterialAsset();

        // 前の「上の画像」は使わない（重ならないように）
        Undo.RecordObject(rg, "Melomony");
        rg.topImage = null;

        EditorSceneManager.MarkSceneDirty(rg.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(rg.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
            Debug.Log("[Melomony] Performer シーンに場面を置いて保存し、元のシーンに戻りました。");
            return;
        }
        Selection.activeGameObject = v.gameObject;
        Debug.Log("[Melomony] リズムゲームの上に場面を置きました。再生すると見えます。位置や切り取りは RhythmVignette で調整し、シーンを保存してください。");
    }

    [MenuItem("Melomony/13. 判定を手描きの画像にする（Perfect・Good・Miss）")]
    static void BuildJudgeImages()
    {
        var rg = Object.FindFirstObjectByType<RhythmGame>();
        string backTo = null;
        if (rg == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            rg = Object.FindFirstObjectByType<RhythmGame>();
            if (rg == null) { Debug.LogWarning("[Melomony] Performer シーンに RhythmGame がありません"); return; }
        }
        var ji = Object.FindFirstObjectByType<JudgeImages>();
        if (ji == null)
        {
            var go = new GameObject("JudgeImages");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            ji = go.AddComponent<JudgeImages>();
        }
        Undo.RecordObject(ji, "Melomony");
        ji.rhythmGame = rg;
        ji.perfectSprite = FindSprite("Judge_Perfect");
        ji.goodSprite = FindSprite("Judge_Good");
        ji.missSprite = FindSprite("Judge_Miss");
        Undo.RecordObject(rg, "Melomony");
        rg.showJudgeText = false;   // 文字の判定は出さない（画像と重ならないように）
        EditorSceneManager.MarkSceneDirty(rg.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(rg.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
        }
        Debug.Log("[Melomony] 判定を手描きの画像にしました（Performer シーン）。");
    }

    [MenuItem("Melomony/14. 「A：しらべる」の下に水彩を敷く（マップのシーンで実行）")]
    static void BuildPromptBack()
    {
        var flow = Object.FindFirstObjectByType<MapFlow>();
        if (flow == null || flow.promptText == null) { Debug.LogWarning("[Melomony] MapFlow か「A：しらべる」の文字が見つかりません。Map シーンで実行してください"); return; }
        var back = FindSprite("UI_PromptBack");
        if (back == null) { Debug.LogWarning("[Melomony] UI_PromptBack の画像が見つかりません"); return; }
        var text = flow.promptText;
        var textRt = text.rectTransform;

        Undo.RecordObject(flow, "Melomony");
        var root = flow.promptRoot;
        if (root == null)
        {
            // 文字と同じ場所に親を作り、[水彩 → 文字] の順で入れる（あとのものが手前に描かれる）
            root = new GameObject("PromptRoot", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(root, "Melomony");
            var rrt = root.GetComponent<RectTransform>();
            rrt.SetParent(textRt.parent, false);
            rrt.anchorMin = textRt.anchorMin; rrt.anchorMax = textRt.anchorMax; rrt.pivot = textRt.pivot;
            rrt.anchoredPosition = textRt.anchoredPosition; rrt.sizeDelta = textRt.sizeDelta;
            rrt.SetSiblingIndex(textRt.GetSiblingIndex());
            Undo.SetTransformParent(textRt, rrt, "Melomony");
            textRt.anchorMin = textRt.anchorMax = textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = Vector2.zero;
            flow.promptRoot = root;
        }
        var backT = root.transform.Find("Back");
        Image img;
        if (backT == null)
        {
            var go = new GameObject("Back", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            go.transform.SetParent(root.transform, false);
            go.transform.SetAsFirstSibling();
            img = go.GetComponent<Image>();
        }
        else img = backT.GetComponent<Image>();
        Undo.RecordObject(img, "Melomony");
        img.sprite = back;
        img.preserveAspect = true;
        img.raycastTarget = false;
        var brt = img.rectTransform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        float w = 520f;
        brt.sizeDelta = new Vector2(w, w * back.rect.height / Mathf.Max(1f, back.rect.width));
        root.SetActive(false);
        EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
        Debug.Log("[Melomony] 「A：しらべる」の下に水彩を敷きました。シーンを保存してください。");
    }

    [MenuItem("Melomony/15. フォントをそろえる（Melomony Serif：EB Garamond ＋ しっぽり明朝）")]
    static void SetupFonts()
    {
        string mainPath = null, jpPath = null;
        foreach (var g in AssetDatabase.FindAssets("t:Font"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var file = System.IO.Path.GetFileNameWithoutExtension(path);
            if (file == "MelomonySerif") mainPath = path;
            if (file == "ShipporiMincho-Regular") jpPath = path;
        }
        if (mainPath == null || jpPath == null) { Debug.LogWarning("[Melomony] フォントのファイルが見つかりません（Resources/Fonts）"); return; }

        // しっぽり明朝は文字が多いので、使う文字だけその場で作る（Dynamic）
        var jpImp = AssetImporter.GetAtPath(jpPath) as TrueTypeFontImporter;
        if (jpImp != null) { jpImp.fontTextureCase = FontTextureCase.Dynamic; jpImp.includeFontData = true; jpImp.SaveAndReimport(); }
        var jp = AssetDatabase.LoadAssetAtPath<Font>(jpPath);

        // EB Garamond にない文字（日本語）は、しっぽり明朝で描く
        var mainImp = AssetImporter.GetAtPath(mainPath) as TrueTypeFontImporter;
        if (mainImp != null)
        {
            mainImp.fontTextureCase = FontTextureCase.Dynamic;
            mainImp.includeFontData = true;
            // Melomony Serif は英数字（EB Garamond）と日本語（しっぽり明朝）を1つにまとめたフォントなので、補いは要らない
            mainImp.SaveAndReimport();
        }
        var main = AssetDatabase.LoadAssetAtPath<Font>(mainPath);

        // 今開いているシーンの文字も差し替える（再生中は、どのシーンでも自動で差し替わる）
        int n = 0;
        foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(t, "Melomony");
            t.font = main;
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"[Melomony] フォントをそろえました（このシーンの文字 {n} 個）。シーンを保存してください。");
    }

    [MenuItem("Melomony/16. 譜面の両端に紙の断片のフレームを付ける")]
    static void BuildPaperEdges()
    {
        var rg = Object.FindFirstObjectByType<RhythmGame>();
        string backTo = null;
        if (rg == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            rg = Object.FindFirstObjectByType<RhythmGame>();
            if (rg == null) { Debug.LogWarning("[Melomony] Performer シーンに RhythmGame がありません"); return; }
        }
        var pe = Object.FindFirstObjectByType<PaperEdges>();
        if (pe == null)
        {
            var go = new GameObject("PaperEdges");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            pe = go.AddComponent<PaperEdges>();
        }
        Undo.RecordObject(pe, "Melomony");
        pe.rhythmGame = rg;
        pe.leftSprite = FindSprite("Paper_EdgeL");
        pe.rightSprite = FindSprite("Paper_EdgeR");
        EditorSceneManager.MarkSceneDirty(rg.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(rg.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
        }
        Debug.Log("[Melomony] 譜面の両端に紙の断片のフレームを付けました（Performer シーン）。");
    }

    [MenuItem("Melomony/17. ステージのポップアップを手描きの紙にする（マップのシーンで実行）")]
    static void BuildPopupCard()
    {
        var popup = Object.FindFirstObjectByType<StagePopupUI>(FindObjectsInactive.Include);
        if (popup == null || popup.root == null) { Debug.LogWarning("[Melomony] ステージのポップアップが見つかりません。Map シーンで実行してください"); return; }
        var sprite = FindSprite("UI_PopupCard");
        if (sprite == null) { Debug.LogWarning("[Melomony] UI_PopupCard の画像が見つかりません"); return; }
        var cardT = popup.root.transform.Find("Card");
        if (cardT == null) { Debug.LogWarning("[Melomony] ポップアップの Card が見つかりません"); return; }

        var brown = new Color(0.235f, 0.196f, 0.196f, 1f);
        var paper = new Color(0.98f, 0.97f, 0.95f, 1f);

        // 紙の絵（幅 1100、縦は絵の比率どおり）
        var card = cardT.GetComponent<Image>();
        Undo.RecordObject(card, "Melomony");
        Undo.RecordObject(card.rectTransform, "Melomony");
        card.sprite = sprite;
        card.color = Color.white;
        card.preserveAspect = true;
        float W = 1100f, H = W * sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
        card.rectTransform.sizeDelta = new Vector2(W, H);
        var top = cardT.Find("TopLine");
        if (top != null) { Undo.RecordObject(top.gameObject, "Melomony"); top.gameObject.SetActive(false); }

        // 左の破れた縁のぶん、中身は少し右に寄せる（PopupPlace の dx）
        PopupPlace(popup.labelText, H * 0.098f, 800f, 50f);
        PopupStyle(popup.labelText, 32, brown, TextAnchor.MiddleCenter);
        PopupPlace(popup.titleText, H * 0.235f, 900f, 90f);
        PopupStyle(popup.titleText, 64, brown, TextAnchor.MiddleCenter);
        PopupPlace(popup.descriptionText, H * 0.445f, 760f, 140f);
        PopupStyle(popup.descriptionText, 28, brown, TextAnchor.MiddleCenter);
        if (popup.descriptionText != null) popup.descriptionText.lineSpacing = 1.05f;

        float bw = 460f, bh = 80f;
        // 2つのボタンは隙間を詰めて、ひとかたまりに見せる
        const float gap = 12f;
        float mid = H * 0.724f;
        PopupPlace(popup.playBackground, mid - (bh + gap) * 0.5f, bw, bh);
        PopupPlace(popup.backBackground, mid + (bh + gap) * 0.5f, bw, bh);
        foreach (var t in new[] { popup.playText, popup.backText })
        {
            if (t == null) continue;
            Undo.RecordObject(t.rectTransform, "Melomony");
            t.rectTransform.sizeDelta = new Vector2(bw, bh);
            PopupStyle(t, 38, brown, TextAnchor.MiddleCenter);
        }

        // 選んでいない方は「枠だけ」、選んでいる方は塗りつぶし
        foreach (var bg in new[] { popup.playBackground, popup.backBackground })
        {
            if (bg == null) continue;
            var f = bg.transform.Find("Frame");
            GameObject frame;
            if (f == null)
            {
                frame = new GameObject("Frame", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(frame, "Melomony");
                frame.transform.SetParent(bg.transform, false);
                frame.transform.SetAsFirstSibling();
                var frt = frame.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
                const float k = 3f;
                MakeLine(frame.transform, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -k), Vector2.zero, brown);
                MakeLine(frame.transform, "Bottom", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, k), brown);
                MakeLine(frame.transform, "Left", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(k, 0), brown);
                MakeLine(frame.transform, "Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-k, 0), Vector2.zero, brown);
            }
        }

        Undo.RecordObject(popup, "Melomony");
        popup.selectedBackground = brown;
        popup.normalBackground = new Color(brown.r, brown.g, brown.b, 0f);
        popup.selectedText = paper;
        popup.normalText = brown;

        EditorSceneManager.MarkSceneDirty(popup.gameObject.scene);
        Selection.activeGameObject = cardT.gameObject;
        Debug.Log("[Melomony] ステージのポップアップを手描きの紙にしました。シーンを保存してください。");
    }

    const float PopupDx = 28f;
    static void PopupPlace(Graphic g, float centerFromTop, float w, float h)
    {
        if (g == null) return;
        var rt = g.rectTransform;
        Undo.RecordObject(rt, "Melomony");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(PopupDx, -centerFromTop);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void PopupStyle(Text t, int size, Color c, TextAnchor a)
    {
        if (t == null) return;
        Undo.RecordObject(t, "Melomony");
        t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = FontStyle.Normal;
    }

    static void MakeLine(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Melomony");
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
    }

    [MenuItem("Melomony/18. ステージの花を浮かせて、花とプレイヤーに落ち影を付ける（マップのシーンで実行）")]
    static void BuildFloatingFlowers()
    {
        var flowerSprite = FindSprite("Stage_Flower");
        var shadowSprite = FindSprite("Shadow_Drop");
        if (flowerSprite == null || shadowSprite == null) { Debug.LogWarning("[Melomony] Stage_Flower か Shadow_Drop の画像が見つかりません"); return; }
        var path = Object.FindFirstObjectByType<WalkPath>();
        const float flowerWidth = 0.75f;     // 花の大きさ（ワールド）
        const float hoverHeight = 1.5f;     // 地面から花の中心までの高さ（エネルギーの花なので宙に浮かせる）
        const float shadowWidth = 0.75f;
        int n = 0;
        // 花はプレイヤーより手前に描く（プレイヤーで隠れないように）
        var mp = Object.FindFirstObjectByType<MapPlayer>();
        var mpSr = mp != null && mp.visual != null ? mp.visual.GetComponentInChildren<Renderer>() : null;
        int playerOrder = mpSr != null ? mpSr.sortingOrder : 10;

        foreach (var f in Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None))
        {
            var root = f.transform;
            var rootSr = f.GetComponent<SpriteRenderer>();
            int order = rootSr != null ? rootSr.sortingOrder : 5;
            float groundY = path != null ? path.HeightAt(root.position.x) : root.position.y - 0.6f;

            // 花の絵（子）。もとの丸ごとの絵は隠す
            var fl = FindOrMakeChildSprite(root, "FlowerVisual");
            Undo.RecordObject(fl, "Melomony");
            Undo.RecordObject(fl.transform, "Melomony");
            fl.sprite = flowerSprite;
            fl.color = Color.white;
            fl.sortingOrder = Mathf.Max(order, playerOrder + 2);
            if (rootSr != null)
            {
                Undo.RecordObject(rootSr, "Melomony");
                if (rootSr.sharedMaterial != null && rootSr.sharedMaterial.shader != null && rootSr.sharedMaterial.shader.name == "Melomony/InkSprite")
                    fl.sharedMaterial = rootSr.sharedMaterial;
                rootSr.enabled = false;
            }
            FitWorldSize(fl.gameObject, flowerWidth);
            fl.transform.position = new Vector3(root.position.x, groundY + hoverHeight, root.position.z);
            fl.transform.localRotation = Quaternion.identity;

            // 落ち影（子・地面の高さ）
            var sh = FindOrMakeChildSprite(root, "Shadow");
            Undo.RecordObject(sh, "Melomony");
            Undo.RecordObject(sh.transform, "Melomony");
            sh.sprite = shadowSprite;
            sh.color = Color.white;
            sh.sortingOrder = order - 1;
            FitWorldSize(sh.gameObject, shadowWidth);
            sh.transform.position = new Vector3(root.position.x, groundY, root.position.z);

            // にじみ（クリア前の見た目）は花の絵に掛ける
            var look = f.GetComponent<StageInkLook>();
            if (look != null) { Undo.RecordObject(look, "Melomony"); look.target = fl; }

            var ff = f.GetComponent<FloatingFlower>();
            if (ff == null) ff = Undo.AddComponent<FloatingFlower>(f.gameObject);
            Undo.RecordObject(ff, "Melomony");
            ff.flower = fl.transform;
            ff.shadow = sh.transform;
            n++;
        }

        // プレイヤーの足もとにも落ち影
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player != null)
        {
            var sh = FindOrMakeChildSprite(player.transform, "Shadow");
            Undo.RecordObject(sh, "Melomony");
            Undo.RecordObject(sh.transform, "Melomony");
            sh.sprite = shadowSprite;
            sh.color = Color.white;
            float w = 1.1f;
            var vis = player.visual != null ? player.visual.GetComponentInChildren<SpriteRenderer>() : null;
            if (vis != null)
            {
                sh.sortingOrder = vis.sortingOrder - 1;
                w = Mathf.Clamp(vis.bounds.size.x * 0.75f, 0.6f, 2.5f);
            }
            else sh.sortingOrder = 9;
            FitWorldSize(sh.gameObject, w);
            sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);   // Player の位置＝足もと
            sh.transform.localRotation = Quaternion.identity;
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"[Melomony] ステージの花 {n} 個を浮かせ、落ち影を付けました（プレイヤーにも）。シーンを保存してください。");
    }

    static SpriteRenderer FindOrMakeChildSprite(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null && t.GetComponent<SpriteRenderer>() != null) return t.GetComponent<SpriteRenderer>();
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Melomony");
        go.transform.SetParent(parent, false);
        return go.AddComponent<SpriteRenderer>();
    }

    [MenuItem("Melomony/19. ステージの花を4つ並べる（1つ目だけ遊べる・ほかはロック）")]
    static void BuildFourFlowers()
    {
        const int Count = 4;
        var path = Object.FindFirstObjectByType<WalkPath>();
        if (path == null) { Debug.LogWarning("[Melomony] WalkPath がありません。Map シーンで実行してください"); return; }
        var note = FindSprite("Icon_Note");
        var lockIcon = FindSprite("Icon_Lock");
        if (note == null || lockIcon == null) { Debug.LogWarning("[Melomony] Icon_Note か Icon_Lock の画像が見つかりません"); return; }

        BuildFloatingFlowers();   // 花の絵・影・ぷかぷかを、まず1つ目にそろえる

        var list = new System.Collections.Generic.List<MusicFragment>(Object.FindObjectsByType<MusicFragment>(FindObjectsSortMode.None));
        if (list.Count == 0) { Debug.LogWarning("[Melomony] MusicFragment がありません"); return; }
        list.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        var first = list[0];
        while (list.Count < Count)
        {
            var go = (GameObject)Object.Instantiate(first.gameObject, first.transform.parent);
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            go.name = "MusicFragment_" + (list.Count + 1);
            list.Add(go.GetComponent<MusicFragment>());
        }

        float x0 = path.MinX + 4f, x1 = path.MaxX - 3f;
        for (int i = 0; i < list.Count; i++)
        {
            var f = list[i];
            Undo.RecordObject(f, "Melomony");
            Undo.RecordObject(f.transform, "Melomony");
            if (i >= Count) { Undo.RecordObject(f.gameObject, "Melomony"); f.gameObject.SetActive(false); continue; }

            float x = Mathf.Lerp(x0, x1, (float)i / (Count - 1));
            var p = f.transform.position;
            f.transform.position = new Vector3(x, path.HeightAt(x) + 0.6f, p.z);

            if (i == 0)
            {
                f.locked = false;
                if (f.stageId != "stage01") f.stageId = "stage01";
            }
            else
            {
                f.locked = true;
                f.stageId = $"stage0{i + 1}";
                f.stageLabel = $"STAGE 0{i + 1}";
                f.stageTitle = "？？？";
                f.stage = null;
            }
            var look = f.GetComponent<StageInkLook>();
            if (look != null) { Undo.RecordObject(look, "Melomony"); look.stageId = f.stageId; }

            // 近づいたときの印（♪ か 鍵）。前の光の輪は使わない
            if (f.focusObject != null) { Undo.RecordObject(f.focusObject, "Melomony"); f.focusObject.SetActive(false); f.focusObject = null; }
            var icon = FindOrMakeChildSprite(f.transform, "FocusIcon");
            Undo.RecordObject(icon, "Melomony");
            Undo.RecordObject(icon.transform, "Melomony");
            icon.sprite = f.locked ? lockIcon : note;
            icon.color = Color.white;
            var fl = f.transform.Find("FlowerVisual");
            var flSr = fl != null ? fl.GetComponent<SpriteRenderer>() : null;
            icon.sortingOrder = (flSr != null ? flSr.sortingOrder : 5) + 2;
            FitWorldSize(icon.gameObject, 0.6f);
            f.focusIcon = icon;
        }

        BuildFloatingFlowers();   // 動かした位置に合わせて、花と影の高さを直す
        foreach (var f in list)
        {
            var fl = f.transform.Find("FlowerVisual");
            if (f.focusIcon == null || fl == null) continue;
            f.focusIcon.transform.position = fl.position + new Vector3(0f, 0.75f, 0f);
        }

        var flow = Object.FindFirstObjectByType<MapFlow>();
        if (flow != null)
        {
            Undo.RecordObject(flow, "Melomony");
            flow.fragments = list.GetRange(0, Mathf.Min(Count, list.Count)).ToArray();
        }
        EditorSceneManager.MarkSceneDirty(path.gameObject.scene);
        Debug.Log("[Melomony] ステージの花を4つ並べました（いちばん左だけ遊べる）。シーンを保存してください。");
    }

    [MenuItem("Melomony/20. リズムゲームの上の花を新しい絵にして、ノエルと向き合う位置に置く")]
    static void VignetteFlower()
    {
        var sprite = FindSprite("Stage_Flower");
        if (sprite == null) { Debug.LogWarning("[Melomony] Stage_Flower の画像が見つかりません"); return; }
        var v = Object.FindFirstObjectByType<RhythmVignette>();
        string backTo = null;
        if (v == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            v = Object.FindFirstObjectByType<RhythmVignette>();
            if (v == null) { Debug.LogWarning("[Melomony] Performer シーンに RhythmVignette がありません（先にメニュー12）"); return; }
        }
        Undo.RecordObject(v, "Melomony");
        v.flowerSprite = sprite;
        // ノエルと左右対称（帯の中央をはさんで向かい合う）。高さはノエルの胸のあたり
        v.flowerPos = new Vector2(1f - v.noelFeet.x, 0.45f);
        v.flowerSize = 0.3f;
        EditorSceneManager.MarkSceneDirty(v.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(v.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
        }
        Debug.Log("[Melomony] リズムゲームの上の花を新しい絵にして、ノエルと向き合う位置に置きました（Performer シーン）。");
    }

    [MenuItem("Melomony/21. マップのBGMを置く（stageBGM をループ再生・マップのシーンで実行）")]
    static void BuildMapBgm()
    {
        if (Object.FindFirstObjectByType<MapFlow>() == null) { Debug.LogWarning("[Melomony] Map シーンで実行してください"); return; }
        AudioClip clip = null;
        foreach (var g in AssetDatabase.FindAssets("stageBGM t:AudioClip"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == "stageBGM") { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); break; }
        }
        if (clip == null) { Debug.LogWarning("[Melomony] stageBGM が見つかりません"); return; }

        var go = GameObject.Find("MapBGM");
        if (go == null)
        {
            go = new GameObject("MapBGM");
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
        }
        var src = go.GetComponent<AudioSource>();
        if (src == null) src = Undo.AddComponent<AudioSource>(go);
        Undo.RecordObject(src, "Melomony");
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = true;
        src.volume = 0.6f;
        src.spatialBlend = 0f;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("[Melomony] マップのBGM（stageBGM・ループ）を置きました。音量は MapBGM の AudioSource で変えられます。シーンを保存してください。");
    }

    [MenuItem("Melomony/ビルド：Mac用（Builds/Mac/Melomony.app）")]
    static void BuildMac()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var sc in EditorBuildSettings.scenes) if (sc.enabled) scenes.Add(sc.path);
        if (scenes.Count == 0) { Debug.LogWarning("[Melomony] Build Settings にシーンが入っていません"); return; }
        var opt = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = "Builds/Mac/Melomony.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opt);
        var sum = report.summary;
        if (sum.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            Debug.Log($"[Melomony] ビルド成功：{System.IO.Path.GetFullPath(opt.locationPathName)}（{sum.totalSize / (1024 * 1024)} MB・{sum.totalTime.TotalSeconds:0} 秒）シーン：{string.Join(", ", scenes)}");
        else
            Debug.LogError($"[Melomony] ビルド失敗：{sum.result}（エラー {sum.totalErrors} 件）");
    }

    [MenuItem("Melomony/22. リザルト（STAGE CLEAR）を手描きの紙にする")]
    static void ResultPaperCard()
    {
        var sprite = FindSprite("UI_PopupCard");
        if (sprite == null) { Debug.LogWarning("[Melomony] UI_PopupCard の画像が見つかりません"); return; }
        var ui = Object.FindFirstObjectByType<ResultOverlayUI>(FindObjectsInactive.Include);
        string backTo = null;
        if (ui == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            ui = Object.FindFirstObjectByType<ResultOverlayUI>(FindObjectsInactive.Include);
            if (ui == null) { Debug.LogWarning("[Melomony] リザルトが見つかりません（先にメニュー2）"); return; }
        }
        var root = ui.root != null ? ui.root.transform : ui.transform;
        var cardT = root.Find("Card");
        if (cardT == null) { Debug.LogWarning("[Melomony] リザルトの Card が見つかりません"); return; }
        var brown = new Color(0.235f, 0.196f, 0.196f, 1f);

        var card = cardT.GetComponent<Image>();
        Undo.RecordObject(card, "Melomony");
        Undo.RecordObject(card.rectTransform, "Melomony");
        card.sprite = sprite;
        card.color = Color.white;
        card.preserveAspect = true;
        float W = 1150f, H = W * sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
        card.rectTransform.sizeDelta = new Vector2(W, H);
        var top = cardT.Find("TopLine");
        if (top != null) { Undo.RecordObject(top.gameObject, "Melomony"); top.gameObject.SetActive(false); }

        // 左の破れた縁のぶん、中身を少し右へ。文字はブラウンでそろえる
        foreach (var t in new[] { ui.headingText, ui.scoreText, ui.clearCountText, ui.returnText })
        {
            if (t == null) continue;
            Undo.RecordObject(t, "Melomony");
            Undo.RecordObject(t.rectTransform, "Melomony");
            var p = t.rectTransform.anchoredPosition;
            t.rectTransform.anchoredPosition = new Vector2(28f, p.y);
            t.color = brown;
            t.fontStyle = FontStyle.Normal;
        }
        if (ui.headingText != null) ui.headingText.rectTransform.anchoredPosition = new Vector2(28f, -100f);
        if (ui.returnText != null) ui.returnText.rectTransform.anchoredPosition = new Vector2(28f, 80f);
        if (ui.clearCountText != null) ui.clearCountText.rectTransform.anchoredPosition = new Vector2(28f, 170f);

        EditorSceneManager.MarkSceneDirty(cardT.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(cardT.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
        }
        Debug.Log("[Melomony] リザルト（STAGE CLEAR）を手描きの紙にしました（Performer シーン）。");
    }

    [MenuItem("Melomony/23. 効果音の音量を入れ替える（Perfect と Good の音を入れ替えたとき）")]
    static void SwapSfxVolumes()
    {
        var rg = Object.FindFirstObjectByType<RhythmGame>();
        if (rg == null) { Debug.LogWarning("[Melomony] Performer シーンで実行してください"); return; }
        Undo.RecordObject(rg, "Melomony");
        (rg.perfectSfxVolume, rg.goodSfxVolume) = (rg.goodSfxVolume, rg.perfectSfxVolume);
        EditorSceneManager.MarkSceneDirty(rg.gameObject.scene);
        Debug.Log($"[Melomony] 効果音の音量を入れ替えました（Perfect {rg.perfectSfxVolume:0.###}／Good {rg.goodSfxVolume:0.###}）。シーンを保存してください。");
    }

    static SkeletonDataAsset FindNoelSpine()
    {
        foreach (var g in AssetDatabase.FindAssets("noel_SkeletonData t:SkeletonDataAsset"))
        {
            var a = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(AssetDatabase.GUIDToAssetPath(g));
            if (a != null) return a;
        }
        return null;
    }

    [MenuItem("Melomony/24. マップのプレイヤーを Spine のノエルにする（walk・idle）")]
    static void PlayerToSpine()
    {
        var data = FindNoelSpine();
        if (data == null) { Debug.LogWarning("[Melomony] noel_SkeletonData が見つかりません（Spine の書き出しを入れてください）"); return; }
        var player = Object.FindFirstObjectByType<MapPlayer>();
        if (player == null) { Debug.LogWarning("[Melomony] Map シーンで実行してください"); return; }

        // いまの見た目（1枚絵）の高さ・描く順番・向きを引き継ぐ
        float height = 2.6f; int order = 10; int artFacing = 1;
        var old = player.visual as PlayerSpriteVisual;
        if (old != null)
        {
            var sr = old.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null) { height = sr.bounds.size.y; order = sr.sortingOrder; }
            artFacing = old.artFacing;
        }

        var existing = player.transform.Find("NoelSpine");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            var comps = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            go = comps.skeletonAnimation.gameObject;
            go.name = "NoelSpine";
            Undo.RegisterCreatedObjectUndo(go, "Melomony");
            go.transform.SetParent(player.transform, false);
        }
        var anim = go.GetComponent<SkeletonAnimation>();
        Undo.RecordObject(anim, "Melomony");
        anim.loop = true;
        anim.AnimationName = "idle";

        var sd = data.GetSkeletonData(true);
        float world = sd.Height * data.scale;
        float parentY = Mathf.Max(0.0001f, Mathf.Abs(player.transform.lossyScale.y));
        float k = height / Mathf.Max(0.0001f, world) / parentY;
        Undo.RecordObject(go.transform, "Melomony");
        go.transform.localScale = new Vector3(k, k, 1f);
        go.transform.localPosition = new Vector3(0f, -sd.Y * data.scale * k, 0f);   // 足もと＝Player の位置
        go.transform.localRotation = Quaternion.identity;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) { Undo.RecordObject(mr, "Melomony"); mr.sortingOrder = order; }

        var vis = go.GetComponent<PlayerSpineVisual>();
        if (vis == null) vis = Undo.AddComponent<PlayerSpineVisual>(go);
        Undo.RecordObject(vis, "Melomony");
        vis.skeletonAnimation = anim;
        vis.idleAnimation = "idle";
        vis.walkAnimation = "walk";
        vis.artFacing = artFacing;

        if (old != null) { Undo.RecordObject(old.gameObject, "Melomony"); old.gameObject.SetActive(false); }
        Undo.RecordObject(player, "Melomony");
        player.visual = vis;

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject = go;
        Debug.Log($"[Melomony] マップのプレイヤーを Spine のノエルにしました（高さ {height:0.00}・描く順番 {order}）。シーンを保存してください。");
    }

    [MenuItem("Melomony/25. リズムゲームの上のノエルを Spine にする（idle_rhythm）")]
    static void VignetteNoelToSpine()
    {
        var data = FindNoelSpine();
        if (data == null) { Debug.LogWarning("[Melomony] noel_SkeletonData が見つかりません"); return; }
        var v = Object.FindFirstObjectByType<RhythmVignette>();
        string backTo = null;
        if (v == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string performer = null;
            foreach (var g in AssetDatabase.FindAssets("Performer t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == "Performer") { performer = path; break; }
            }
            if (performer == null) { Debug.LogWarning("[Melomony] Performer シーンが見つかりません"); return; }
            backTo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(performer);
            v = Object.FindFirstObjectByType<RhythmVignette>();
            if (v == null) { Debug.LogWarning("[Melomony] RhythmVignette がありません（先にメニュー12）"); return; }
        }
        Undo.RecordObject(v, "Melomony");
        v.noelSpine = data;
        v.noelAnimation = "idle_rhythm";
        EditorSceneManager.MarkSceneDirty(v.gameObject.scene);
        if (backTo != null)
        {
            EditorSceneManager.SaveScene(v.gameObject.scene);
            if (!string.IsNullOrEmpty(backTo)) EditorSceneManager.OpenScene(backTo);
        }
        Debug.Log("[Melomony] リズムゲームの上のノエルを Spine（idle_rhythm）にしました（Performer シーン）。");
    }

    [MenuItem("Melomony/シーンを開く：Map")]
    static void OpenMap() => OpenSceneByName("Map");
    [MenuItem("Melomony/シーンを開く：Performer（リズムゲーム）")]
    static void OpenPerformer() => OpenSceneByName("Performer");

    static void OpenSceneByName(string name)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (var g in AssetDatabase.FindAssets(name + " t:Scene"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name) { EditorSceneManager.OpenScene(path); return; }
        }
        Debug.LogWarning($"[Melomony] {name} シーンが見つかりません");
    }

    [MenuItem("Melomony/選んだ画像をマップ用に設定する（Sprite・Full Rect）")]
    static void SetupSelectedTextures()
    {
        int n = 0;
        foreach (var o in Selection.objects)
        {
            var path = AssetDatabase.GetAssetPath(o);
            if (SetupTexture(path)) n++;
        }
        Debug.Log($"[Melomony] {n} 枚の画像を設定しました");
    }

    /// <summary>名前で画像を探して、マップ用の設定（Sprite・Full Rect・大きいサイズ）にしてから読み込む</summary>
    static Sprite FindSprite(string name)
    {
        // 名前がぴったり同じものを優先し（Banner_Frame と Banner_FrameUnder を取り違えない）、なければ前方一致
        var guids = AssetDatabase.FindAssets(name + " t:Texture2D");
        for (int pass = 0; pass < 2; pass++)
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (pass == 0 ? file != name : !file.StartsWith(name)) continue;
                SetupTexture(path);
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) return s;
            }
        return null;
    }

    static bool SetupTexture(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return false;
        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (imp.maxTextureSize < 4096) { imp.maxTextureSize = 4096; changed = true; }
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        if (st.spriteMeshType != SpriteMeshType.FullRect)
        {
            st.spriteMeshType = SpriteMeshType.FullRect;   // にじみが絵の外まで広がれるように
            imp.SetTextureSettings(st);
            changed = true;
        }
        if (changed) imp.SaveAndReimport();
        return true;
    }

    /// <summary>にじみ用のマテリアルを Assets/Melomony/InkSprite.mat に作る（あれば使う）</summary>
    static Material InkMaterialAsset()
    {
        const string path = "Assets/Melomony/InkSprite.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        var sh = Shader.Find("Melomony/InkSprite");
        if (sh == null) { Debug.LogWarning("[Melomony] シェーダー Melomony/InkSprite が見つかりません。InkSprite.shader がプロジェクトに入っているか確認してください"); return null; }
        if (!AssetDatabase.IsValidFolder("Assets/Melomony")) AssetDatabase.CreateFolder("Assets", "Melomony");
        mat = new Material(sh);
        AssetDatabase.CreateAsset(mat, path);
        AssetDatabase.SaveAssets();
        return mat;
    }

    [MenuItem("Melomony/クリア回数を消す（stage01）")]
    static void ResetCount()
    {
        ClearCountStore.Reset("stage01");
        Debug.Log("[Melomony] stage01 のクリア回数を消しました");
    }

    // ------------------------------------------------------------------ 部品

    static GameObject NewSprite(string name, Sprite sprite, Color color, Vector3 pos, Vector3 scale, int order)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Melomony");
        go.transform.position = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }

    static void Wall(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider2D>().size = size;
    }

    static GameObject NewCanvas(string name, int order)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Melomony");
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return go;
    }

    static RectTransform Rect(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool stretch)
    {
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (anchor.x == 0f) rt.pivot = new Vector2(0f, rt.pivot.y);
            if (anchor.x == 1f) rt.pivot = new Vector2(1f, rt.pivot.y);
            if (anchor.y == 0f) rt.pivot = new Vector2(rt.pivot.x, 0f);
            if (anchor.y == 1f) rt.pivot = new Vector2(rt.pivot.x, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
        return rt;
    }

    static GameObject NewImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool stretch = false)
    {
        var go = new GameObject(name);
        Rect(go, parent, anchor, pos, size, stretch);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    static Text NewText(Transform parent, string name, string text, int size, TextAnchor align, Color color, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        var go = new GameObject(name);
        Rect(go, parent, anchor, pos, boxSize, false);
        var t = go.AddComponent<Text>();
        t.font = MelomonyFonts.Main != null ? MelomonyFonts.Main : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
