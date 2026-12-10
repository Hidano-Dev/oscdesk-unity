// OscReceiverEditor.cs — OscReceiver のインスペクタ。[OscAddress] からの配線と対応表の検査を足す。
// エディタ表示のみの補助で、実行時の動作には関与しない。
// 名前空間を OscDesk.Receiver.Editor にしないのは、基底クラス UnityEditor.Editor の名前が名前空間に隠されるため。
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OscDesk.Receiver
{
    [CustomEditor(typeof(OscReceiver))]
    public sealed class OscReceiverEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var receiver = (OscReceiver)target;

            EditorGUILayout.HelpBox(
                "受信したアドレスと完全一致する行の UnityEvent を呼びます。値は同じアドレスへエコーバックされ、"
                + "OscDesk の画面に反映されます。行は OSCQuery の名前空間として公開され、OscDesk のパレットから置けます。"
                + "スクリプトの関数に [OscAddress(\"/アドレス\")] を付けておくと、「[OscAddress] から行を追加して配線」で"
                + "行を作り、そのイベントに登録できます。",
                MessageType.Info);

            DrawLegacyTransport(receiver);
            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (GUILayout.Button(new GUIContent("[OscAddress] から行を追加して配線",
                "この GameObject とその子のスクリプトの [OscAddress] を付けた関数について、行の無いアドレスの行を引数の型で足し、"
                + "宣言したアドレスの行のイベントへ関数を登録します。手で登録した関数と、宣言の無い行は消しません。")))
            {
                lastReport = OscReceiverWiring.WireFromDeclarations(receiver, OscReceiverWiring.FindTargets(receiver));
                lastReport.LogToConsole(receiver);
            }

            DrawReport();
            DrawWarnings(receiver);
        }

        // 直前の「[OscAddress] から行を追加して配線」の結果。押した後に何が変わり何が残ったかをその場で見せる(Console にも出す)。
        // 取り消し・やり直しで対応表が変わったら、古い結果を見せ続けないよう消す
        private OscWiringReport lastReport;

        private void OnEnable()
        {
            Undo.undoRedoPerformed += ClearReport;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= ClearReport;
        }

        private void ClearReport()
        {
            lastReport = null;
            Repaint();
        }

        private void DrawReport()
        {
            if (lastReport == null)
            {
                return;
            }

            EditorGUILayout.HelpBox(lastReport.Changes.Count == 0
                    ? "[OscAddress] から配線: 変更はありません。"
                    : "[OscAddress] から配線: " + lastReport.Changes.Count + " 件の変更\n" + string.Join("\n", lastReport.Changes),
                MessageType.Info);
            foreach (var warning in lastReport.Warnings)
            {
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
            }
        }

        // 旧版(uOSC 経由、D-095 より前)で同じ GameObject に付けていた uOscServer / uOscClient の設定を取り込んで外す。
        // uOSC の型を参照しないよう(受け口を依存ゼロに保つため)、型名で探して SerializedObject で読む。
        // 残すと uOscServer が同じポートを掴み、OscReceiver が待ち受けられない
        private const string LegacyServerType = "uOSC.uOscServer";
        private const string LegacyClientType = "uOSC.uOscClient";

        private void DrawLegacyTransport(OscReceiver receiver)
        {
            Component server = null;
            Component client = null;
            var missingScripts = false;
            foreach (var component in receiver.GetComponents<Component>())
            {
                missingScripts |= component == null;
                var typeName = component != null ? component.GetType().FullName : null;
                if (typeName == LegacyServerType)
                {
                    server = component;
                }
                else if (typeName == LegacyClientType)
                {
                    client = component;
                }
            }

            if (server == null && client == null)
            {
                if (missingScripts)
                {
                    // uOSC を先に外すと設定を読めない。黙って既定値(7090 / 127.0.0.1:7091)で動かないよう知らせる
                    EditorGUILayout.HelpBox(
                        "この GameObject に Missing Script があります。uOSC を外した後の uOscServer / uOscClient なら設定は読めないので、"
                        + "Listen Port / Reply Host / Reply Port を以前の値に合わせて手で入れ、Missing Script を外してください。",
                        MessageType.Warning);
                }

                return;
            }

            EditorGUILayout.HelpBox(
                "この GameObject に uOSC の uOscServer / uOscClient が残っています。OscReceiver は自分で UDP を扱うようになりました(D-095)。"
                + "下のボタンで待ち受け・返信先の設定を取り込み、uOSC のコンポーネントを外してください(残すと同じポートを奪い合います)。",
                MessageType.Warning);
            if (!GUILayout.Button("uOSC の設定を取り込んでコンポーネントを外す"))
            {
                return;
            }

            serializedObject.Update();
            if (server != null)
            {
                var port = new SerializedObject(server).FindProperty("port");
                if (port != null)
                {
                    serializedObject.FindProperty("listenPort").intValue = port.intValue;
                }
            }

            if (client != null)
            {
                var clientObject = new SerializedObject(client);
                var address = clientObject.FindProperty("address");
                var port = clientObject.FindProperty("port");
                if (address != null)
                {
                    serializedObject.FindProperty("replyHost").stringValue = address.stringValue;
                }

                if (port != null)
                {
                    serializedObject.FindProperty("replyPort").intValue = port.intValue;
                }
            }

            serializedObject.ApplyModifiedProperties();
            if (server != null)
            {
                Undo.DestroyObjectImmediate(server);
            }

            if (client != null)
            {
                Undo.DestroyObjectImmediate(client);
            }

            GUIUtility.ExitGUI(); // 外したコンポーネントの描画を続けない
        }

        private void DrawWarnings(OscReceiver receiver)
        {
            var rows = new List<OscBindingRow>(receiver.bindings.Count);
            foreach (var binding in receiver.bindings)
            {
                rows.Add(binding.ToRow());
            }

            foreach (var warning in OscBindingAudit.Audit(rows))
            {
                EditorGUILayout.HelpBox(warning.Message, MessageType.Warning);
            }
        }
    }
}
