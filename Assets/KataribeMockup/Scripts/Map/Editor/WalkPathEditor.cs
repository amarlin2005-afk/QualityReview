using UnityEditor;
using UnityEngine;

/// <summary>
/// 動線（WalkPath）を Scene ビューで直接いじるための画面。
/// WalkPath を選ぶと、全部の点に丸が出てドラッグで動かせる。点の横の数字はプレイヤーの大きさ。
/// Inspector では、点の追加・削除、全体の上下移動、大きさの数値入力ができる。
/// </summary>
[CustomEditor(typeof(WalkPath))]
public class WalkPathEditor : Editor
{
    int selected = -1;

    void OnSceneGUI()
    {
        var path = (WalkPath)target;
        var t = path.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            var pos = c.position;
            float size = HandleUtility.GetHandleSize(pos) * 0.12f;
            Handles.color = i == selected ? new Color(1f, 0.4f, 0.1f) : new Color(1f, 0.85f, 0.1f);
            EditorGUI.BeginChangeCheck();
            var fmh_newPos = Handles.FreeMoveHandle(pos, size, Vector3.zero, Handles.CircleHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(c, "動線の点を動かす");
                c.position = new Vector3(fmh_newPos.x, fmh_newPos.y, 0f);
                selected = i;
                Repaint();
            }
            var pt = c.GetComponent<WalkPathPoint>();
            string label = $"  {i + 1}" + (pt != null ? $"  ×{pt.scale:0.00}" : "");
            Handles.Label(pos + Vector3.up * size * 2f, label, EditorStyles.boldLabel);
        }

        // 選んだ点の大きさを、プレイヤーの絵の高さの枠で見せる（大きさの目安）
        if (selected >= 0 && selected < t.childCount)
        {
            var c = t.GetChild(selected);
            var pt = c.GetComponent<WalkPathPoint>();
            float k = pt != null ? pt.scale : 1f;
            var player = Object.FindFirstObjectByType<MapPlayer>();
            float h = 3f;
            if (player != null && player.visual != null)
            {
                var r = player.visual.GetComponentInChildren<Renderer>();
                if (r != null) h = r.bounds.size.y / Mathf.Max(0.01f, Mathf.Abs(player.transform.localScale.y));
            }
            float w = h * 0.45f;
            var b = c.position;
            Handles.color = new Color(1f, 0.4f, 0.1f, 0.8f);
            Handles.DrawAAPolyLine(2f, b + new Vector3(-w * k / 2, 0), b + new Vector3(-w * k / 2, h * k), b + new Vector3(w * k / 2, h * k), b + new Vector3(w * k / 2, 0), b + new Vector3(-w * k / 2, 0));
        }
    }

    public override void OnInspectorGUI()
    {
        var path = (WalkPath)target;
        DrawDefaultInspector();
        var t = path.transform;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("点（Scene ビューの丸をドラッグでも動かせる）", EditorStyles.boldLabel);
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            var pt = c.GetComponent<WalkPathPoint>();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Toggle(selected == i, $"{i + 1}", "Button", GUILayout.Width(28))) { if (selected != i) { selected = i; SceneView.RepaintAll(); } }
            EditorGUI.BeginChangeCheck();
            var p = c.position;
            float x = EditorGUILayout.FloatField(p.x, GUILayout.Width(60));
            float y = EditorGUILayout.FloatField(p.y, GUILayout.Width(60));
            if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(c, "動線の点"); c.position = new Vector3(x, y, 0f); }
            if (pt == null)
            {
                if (GUILayout.Button("大きさを付ける")) Undo.AddComponent<WalkPathPoint>(c.gameObject);
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                float k = EditorGUILayout.Slider(pt.scale, 0.3f, 2f);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(pt, "プレイヤーの大きさ"); pt.scale = k; }
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("点を追加（右端の先）")) AddPoint(path);
        GUI.enabled = selected >= 0 && selected < t.childCount && t.childCount > 2;
        if (GUILayout.Button("選んだ点を消す"))
        {
            Undo.DestroyObjectImmediate(t.GetChild(selected).gameObject);
            selected = -1;
        }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("全体を上下に", GUILayout.Width(80));
        if (GUILayout.Button("▲ 上へ 0.1")) Shift(path, 0.1f);
        if (GUILayout.Button("▼ 下へ 0.1")) Shift(path, -0.1f);
        EditorGUILayout.EndHorizontal();
    }

    static void Shift(WalkPath path, float dy)
    {
        for (int i = 0; i < path.transform.childCount; i++) Undo.RecordObject(path.transform.GetChild(i), "動線を上下に");
        path.ShiftAll(dy);
        SceneView.RepaintAll();
    }

    static void AddPoint(WalkPath path)
    {
        var t = path.transform;
        Vector3 last = Vector3.zero; float lastScale = 1f; float maxX = float.NegativeInfinity;
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            if (c.position.x > maxX) { maxX = c.position.x; last = c.position; var pt = c.GetComponent<WalkPathPoint>(); lastScale = pt != null ? pt.scale : 1f; }
        }
        var go = new GameObject("Point" + (t.childCount + 1));
        Undo.RegisterCreatedObjectUndo(go, "点を追加");
        go.transform.SetParent(t, false);
        go.transform.position = last + new Vector3(1.5f, 0f, 0f);
        go.AddComponent<WalkPathPoint>().scale = lastScale;
    }
}
