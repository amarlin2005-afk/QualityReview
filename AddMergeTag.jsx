// 開いている PSD で、中にグループを持たない「一番内側のグループ」の名前に [merge] を付ける
// 取り消しは「編集 → 取り消し」1回でまとめて戻せる
#target photoshop
var mmCount = 0;
function mmWalk(container) {
    for (var i = 0; i < container.layerSets.length; i++) {
        var g = container.layerSets[i];
        if (g.layerSets.length > 0) mmWalk(g);
        else if (g.name.indexOf("[merge]") < 0) { g.name = g.name + " [merge]"; mmCount++; }
    }
}
if (app.documents.length === 0) alert("PSD が開かれていません");
else {
    app.activeDocument.suspendHistory("グループに [merge] を付ける", "mmWalk(app.activeDocument)");
    alert(mmCount + " 個のグループに [merge] を付けました");
}
