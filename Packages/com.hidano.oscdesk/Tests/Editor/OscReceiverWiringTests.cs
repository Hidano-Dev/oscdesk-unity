using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace OscDesk.Receiver.Tests
{
    /// <summary>
    /// [OscAddress] の宣言からの配線(D-100・D-184)。利用側のホストがアドレスごとの switch で組んでいた配線
    /// (レコードの値と Update、行の一覧、要求、単一値)を、宣言だけで行ごと組めることを確かめる。
    /// </summary>
    public sealed class OscReceiverWiringTests
    {
        // OscWiringTestHost の宣言のアドレスの数(SendOptionLists が 2 つ宣言するので、宣言は 13・アドレスは 12)
        private const int DeclaredAddresses = 12;

        private readonly List<GameObject> objects = new List<GameObject>();
        private OscReceiver receiver;
        private OscWiringTestHost host;

        [SetUp]
        public void SetUp()
        {
            // 利用側の testables で開いているシーンを汚さないよう、保存されない隠しオブジェクトにする
            var gameObject = NewObject("OscReceiverWiringTests");
            receiver = gameObject.AddComponent<OscReceiver>();
            host = gameObject.AddComponent<OscWiringTestHost>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in objects)
            {
                if (gameObject != null) Object.DestroyImmediate(gameObject);
            }

            objects.Clear();
        }

        private GameObject NewObject(string name)
        {
            var gameObject = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
            objects.Add(gameObject);
            return gameObject;
        }

        private OscWiringReport Wire(params Object[] targets)
        {
            return OscReceiverWiring.WireFromDeclarations(receiver, targets);
        }

        private OscReceiver.Binding Row(string address)
        {
            return receiver.bindings.Find(binding => binding.address == address);
        }

        private void AddRow(string address, OscBindingKind kind)
        {
            receiver.bindings.Add(new OscReceiver.Binding { address = address, kind = kind });
        }

        private static void AssertListener(UnityEventBase unityEvent, Object target, string method)
        {
            Assert.That(unityEvent.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(unityEvent.GetPersistentTarget(0), Is.SameAs(target));
            Assert.That(unityEvent.GetPersistentMethodName(0), Is.EqualTo(method));
        }

        private static string Lines(IEnumerable<string> messages)
        {
            return string.Join("\n", messages);
        }

        private static void AssertWarning(OscWiringReport report, params string[] parts)
        {
            Assert.That(report.Warnings.Any(warning => parts.All(warning.Contains)), Is.True,
                "[" + string.Join(", ", parts) + "] を含む警告がありません:\n" + Lines(report.Warnings));
        }

        [Test]
        public void Declarations_alone_add_and_wire_a_row_for_every_declared_address()
        {
            var report = Wire(host);

            Assert.That(receiver.bindings, Has.Count.EqualTo(DeclaredAddresses));
            Assert.That(report.Warnings, Is.Empty, Lines(report.Warnings));

            // 行の型はメソッドの引数から決まる
            Assert.That(Row("/app/member/values").kind, Is.EqualTo(OscBindingKind.Record));
            Assert.That(Row("/app/members/request").kind, Is.EqualTo(OscBindingKind.Trigger));
            Assert.That(Row("/app/device/keys").kind, Is.EqualTo(OscBindingKind.Strings));
            Assert.That(Row("/app/volume").kind, Is.EqualTo(OscBindingKind.Float));
            // Record の行はフィールド id を空・Record Row Ids をオフで足す(送り手の形は宣言から分からない)
            Assert.That(Row("/app/device/values").recordFields, Is.Empty);
            Assert.That(Row("/app/device/values").recordRowIds, Is.False);

            AssertListener(Row("/app/member/values").onRecord, host, nameof(OscWiringTestHost.ReceiveMemberValues));
            AssertListener(Row("/app/member/update").onRecord, host, nameof(OscWiringTestHost.ReceiveMemberUpdate));
            AssertListener(Row("/app/members/request").onTrigger, host, nameof(OscWiringTestHost.SendMemberList));
            AssertListener(Row("/app/device/keys").onStrings, host, nameof(OscWiringTestHost.ReceiveDeviceKeys));
            AssertListener(Row("/app/device/values").onRecord, host, nameof(OscWiringTestHost.ReceiveDeviceValues));
            AssertListener(Row("/app/device/update").onRecord, host, nameof(OscWiringTestHost.ReceiveDeviceUpdate));
            AssertListener(Row("/app/segments/request").onTrigger, host, nameof(OscWiringTestHost.SendOptionLists));
            AssertListener(Row("/app/lipdevices/request").onTrigger, host, nameof(OscWiringTestHost.SendOptionLists));
            AssertListener(Row("/app/volume").onFloat, host, nameof(OscWiringTestHost.SetVolume));
            AssertListener(Row("/app/count").onInt, host, nameof(OscWiringTestHost.SetCount));
            AssertListener(Row("/app/title").onString, host, nameof(OscWiringTestHost.SetTitle));
            AssertListener(Row("/app/mute").onBool, host, nameof(OscWiringTestHost.SetMute));

            // 受信値をそのまま渡す Dynamic で登録する(Static の固定値では受信値が届かない)
            Assert.That(Row("/app/volume").onFloat.GetPersistentListenerState(0), Is.EqualTo(UnityEventCallState.RuntimeOnly));
            Assert.That(report.Changes.Count(change => change.StartsWith("リスナーを登録")), Is.EqualTo(DeclaredAddresses));
            Assert.That(report.Changes.Count(change => change.StartsWith("行を追加")), Is.EqualTo(DeclaredAddresses));

            // 受け口の検査(A2〜A4)も通る
            var rows = receiver.bindings.Select(binding => binding.ToRow()).ToList();
            Assert.That(OscBindingAudit.Audit(rows), Is.Empty);
        }

        [Test]
        public void Wiring_twice_changes_nothing()
        {
            Wire(host);
            var second = Wire(host, host);

            Assert.That(second.Changes, Is.Empty, Lines(second.Changes));
            Assert.That(second.Warnings, Is.Empty, Lines(second.Warnings));
            Assert.That(receiver.bindings, Has.Count.EqualTo(DeclaredAddresses));
            Assert.That(receiver.bindings.All(binding => binding.ListenerCount == 1), Is.True);
        }

        [Test]
        public void Listeners_registered_by_hand_are_kept()
        {
            var request = new OscReceiver.Binding { address = "/app/members/request", kind = OscBindingKind.Trigger };
            UnityEventTools.AddPersistentListener(request.onTrigger, host.Manual);
            receiver.bindings.Add(request);

            Wire(host);

            Assert.That(request.onTrigger.GetPersistentEventCount(), Is.EqualTo(2));
            Assert.That(request.onTrigger.GetPersistentMethodName(0), Is.EqualTo(nameof(OscWiringTestHost.Manual)));
            Assert.That(request.onTrigger.GetPersistentMethodName(1), Is.EqualTo(nameof(OscWiringTestHost.SendMemberList)));
            Assert.That(receiver.bindings.Count(binding => binding.address == "/app/members/request"), Is.EqualTo(1));
        }

        [Test]
        public void An_existing_row_of_another_kind_is_not_duplicated_but_warned()
        {
            AddRow("/app/volume", OscBindingKind.Int);

            var report = Wire(host);

            Assert.That(receiver.bindings.Count(binding => binding.address == "/app/volume"), Is.EqualTo(1));
            Assert.That(Row("/app/volume").onInt.GetPersistentEventCount(), Is.Zero);
            AssertWarning(report, "OscWiringTestHost.SetVolume", "型は Int", "Float の行");
        }

        [Test]
        public void Rows_without_a_declaration_are_warned_unless_registered_by_hand()
        {
            var volume = new OscReceiver.Binding { address = "/app/volume", kind = OscBindingKind.Float };
            UnityEventTools.AddVoidPersistentListener(volume.onFloat, host.Manual);
            receiver.bindings.Add(volume);
            AddRow("/app/other", OscBindingKind.Trigger);

            var report = Wire();

            Assert.That(report.Changes, Is.Empty, Lines(report.Changes));
            Assert.That(report.Warnings, Has.Count.EqualTo(1), Lines(report.Warnings));
            Assert.That(report.Warnings, Has.Some.StartsWith("行 /app/other (Trigger) に登録する関数がありません"));
        }

        [Test]
        public void Declarations_that_cannot_be_registered_are_warned_and_not_wired()
        {
            AddRow("/app/volume", OscBindingKind.Float);
            AddRow("/app/count", OscBindingKind.Int);
            var mistakes = receiver.gameObject.AddComponent<OscWiringTestMistakes>();

            var report = Wire(mistakes);

            Assert.That(receiver.bindings, Has.Count.EqualTo(2));
            Assert.That(Row("/app/volume").onFloat.GetPersistentEventCount(), Is.Zero);
            Assert.That(Row("/app/count").onInt.GetPersistentEventCount(), Is.Zero);
            Assert.That(report.Changes, Is.Empty, Lines(report.Changes));

            var warnings = Lines(report.Warnings);
            AssertWarning(report, "OscWiringTestMistakes.VolumeAsInt", "型は Float", "Int の行");
            AssertWarning(report, "OscWiringTestMistakes.NotPublic", "public");
            AssertWarning(report, "OscWiringTestMistakes.IsStatic", "static");
            AssertWarning(report, "OscWiringTestMistakes.ReturnsValue", "void");
            AssertWarning(report, "OscWiringTestMistakes.TwoArguments", "引数");
            AssertWarning(report, "OscWiringTestMistakes.UnsupportedArgument", "引数");
            AssertWarning(report, "OscWiringTestMistakes.InvalidAddress", "no slash");

            // 宣言はあるので、その行には「登録する関数がありません」を重ねない
            Assert.That(report.Warnings, Has.None.StartsWith("行 /app/volume (Float) に登録する関数がありません"), warnings);
            Assert.That(report.Warnings, Has.None.StartsWith("行 /app/count (Int) に登録する関数がありません"), warnings);
        }

        [Test]
        public void Rows_are_added_only_for_declarations_that_can_be_registered()
        {
            var mistakes = receiver.gameObject.AddComponent<OscWiringTestMistakes>();

            Wire(mistakes);

            // 登録できる形は VolumeAsInt(int)だけ。/app/count の宣言はどれも登録できず、no slash はアドレスとして使えない
            Assert.That(receiver.bindings.Select(binding => binding.address + ":" + binding.kind),
                Is.EqualTo(new[] { "/app/volume:Int" }));
        }

        [Test]
        public void Listeners_only_wiring_does_not_add_rows()
        {
            // 行の取捨を自分で行う利用側は WireListeners だけを呼ぶ。行は足さず、無い行への宣言を警告する
            AddRow("/app/volume", OscBindingKind.Float);

            var report = OscReceiverWiring.WireListeners(receiver, new Object[] { host });

            Assert.That(receiver.bindings, Has.Count.EqualTo(1));
            AssertListener(Row("/app/volume").onFloat, host, nameof(OscWiringTestHost.SetVolume));
            AssertWarning(report, "OscWiringTestHost.SetCount", "/app/count の行がありません");
        }

        [Test]
        public void Targets_are_the_scripts_with_declarations_on_the_object_and_its_children()
        {
            var child = NewObject("child");
            child.transform.SetParent(receiver.transform, false);
            var mistakes = child.AddComponent<OscWiringTestMistakes>();
            child.AddComponent<BoxCollider>(); // 宣言の無い部品は含めない

            var targets = OscReceiverWiring.FindTargets(receiver);

            Assert.That(targets, Is.EquivalentTo(new Object[] { host, mistakes }));
        }

        [Test]
        public void Duplicate_rows_get_the_listener_once()
        {
            // 同じアドレスと型の行が 2 本(A3)。両方に登録すると 1 回の受信で 2 回呼ばれる
            receiver.bindings.Add(new OscReceiver.Binding { address = "/app/volume", kind = OscBindingKind.Float });
            receiver.bindings.Add(new OscReceiver.Binding { address = "/app/volume", kind = OscBindingKind.Float });

            var report = Wire(host);
            var second = Wire(host);

            var volumes = receiver.bindings.Where(binding => binding.address == "/app/volume").ToList();
            Assert.That(volumes.Sum(binding => binding.onFloat.GetPersistentEventCount()), Is.EqualTo(1));
            AssertWarning(report, "/app/volume", "2 本");
            Assert.That(second.Changes, Is.Empty, Lines(second.Changes));
        }

        [Test]
        public void Targets_under_a_nested_receiver_belong_to_that_receiver()
        {
            var child = NewObject("nested");
            child.transform.SetParent(receiver.transform, false);
            child.AddComponent<OscReceiver>();
            child.AddComponent<OscWiringTestMistakes>();

            Assert.That(OscReceiverWiring.FindTargets(receiver), Is.EquivalentTo(new Object[] { host }));
        }

        [Test]
        public void Kind_follows_the_method_arguments()
        {
            OscBindingKind Kind(string name)
            {
                Assert.That(OscReceiverWiring.TryGetKind(typeof(OscWiringTestHost).GetMethod(name), out var kind), Is.True, name);
                return kind;
            }

            Assert.That(Kind(nameof(OscWiringTestHost.SendMemberList)), Is.EqualTo(OscBindingKind.Trigger));
            Assert.That(Kind(nameof(OscWiringTestHost.SetCount)), Is.EqualTo(OscBindingKind.Int));
            Assert.That(Kind(nameof(OscWiringTestHost.SetVolume)), Is.EqualTo(OscBindingKind.Float));
            Assert.That(Kind(nameof(OscWiringTestHost.SetTitle)), Is.EqualTo(OscBindingKind.String));
            Assert.That(Kind(nameof(OscWiringTestHost.SetMute)), Is.EqualTo(OscBindingKind.Bool));
            Assert.That(Kind(nameof(OscWiringTestHost.ReceiveMemberValues)), Is.EqualTo(OscBindingKind.Record));
            Assert.That(Kind(nameof(OscWiringTestHost.ReceiveDeviceKeys)), Is.EqualTo(OscBindingKind.Strings));
            Assert.That(OscReceiverWiring.TryGetKind(typeof(OscWiringTestMistakes).GetMethod(nameof(OscWiringTestMistakes.TwoArguments)), out _), Is.False);
        }
    }
}
