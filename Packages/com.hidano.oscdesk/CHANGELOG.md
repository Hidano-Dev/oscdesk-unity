# Changelog

`com.hidano.oscdesk` の変更履歴です。版は [Semantic Versioning](https://semver.org/lang/ja/) に従い、Unity との契約(oscdesk リポジトリの `docs/UNITY_PROTOCOL.md`)の Unity 側の振る舞いを互換でなく変える変更は major を上げます。版と契約の対応は [README.md](README.md) の「版と契約の対応」を参照してください。

## Unreleased

- 撤去: サーフェス定義 JSON を前提にした機能(oscdesk の DESIGN.md D-184、HID-566)。OscDesk は D-175 でサーフェス定義と実行時の一覧(`keysFrom`)を撤去した。`OscReceiver.definitionFile`(インスペクタの「定義ファイル」)と、定義と比べる警告 A1・A5〜A7、「定義にあって行が無いアドレスの行を追加」「Record の行のフィールド id を定義に合わせる」「定義から配線」、`OscDefinitionReader`・`OscDefinitionRows`・`OscDefinitionParameter`・`OscDefinitionRecord`・`OscDefinitionRecordField`・`OscExpectedBinding`・`OscBindingAudit.AuditWithDefinition`、`OscReceiverWiring.WireFromDefinition`・`AddMissingRows`・`SyncRecordRows`、UI で管理する行の帳簿 `OscUiRowBook` / `OscUiRowBook<T>`、サンプルの `MinimalReceiver.surface.json`。`OscBindingAudit.Audit` は定義の引数を取らなくなった(`Audit(rows)`)。`OscReceiverWiring.WireListeners` は `expected` を取らなくなった
- 追加: インスペクタの「[OscAddress] から行を追加して配線」と `OscReceiverWiring.WireFromDeclarations` / `AddDeclaredRows`。`[OscAddress]` の宣言のうち登録できるものについて、行の無いアドレスの行を引数の型で足し、宣言した関数を行のイベントへ登録する(定義 JSON の代わり。D-184)
- 変更: `OscCodec.EncodeMessage` は C# の `bool` を `i` の 0/1 でなく OSC 1.0 の `T` / `F`(引数のバイトを持たない)で書く(oscdesk の DESIGN.md D-183、HID-494)。エコーは今までどおり 0/1 の `int` で返す(`OscDispatcher.NormalizeForEcho`、D-172)ので、ブリッジへ届くバイト列は変わらない。`OscCodec` に bool を直接渡しているコードは、型タグが `i` から `T` / `F` に変わる。見本の写し `osc-binary-samples.json` の `messages` に `T` / `F` の見本が入った
- 撤去: 受信の途絶から再送を推測する窓 `OscResendWindow` / `OscResendWindowReason` / `OscResendWindowClose`(oscdesk の DESIGN.md D-182、HID-565)。その再送はブリッジから無くなり(D-175)、保持値は同期の合図の間に届く。トリガ待ちのアプリは `onSyncBegan` / `onSyncEnded` の間に届いた値を同期として扱う(oscdesk の `docs/UNITY_PROTOCOL.md`「トリガ待ちのアプリでの同期の扱い」)。公開前に足して公開前に外したもの
- 追加: MIT ライセンス(`LICENSE.md`、`package.json` の `license`。oscdesk の DESIGN.md D-180、HID-562)。`package.json` の `repository` を oscdesk-unity に直した
- 追加: OSCQuery のサーバー(DESIGN.md D-164、HID-490)。`OscReceiver` が Registry の登録を OSCQuery の名前空間として HTTP / WebSocket(`TcpListener` で自前。`PATH_ADDED` / `PATH_REMOVED` / `PATH_CHANGED`)で公開し、mDNS(`_oscjson._tcp`、5353 を `ReuseAddress` で共有)で告知する(`Serve Osc Query`・`Osc Query Port`・`Advertise Mdns`・`Osc Query Name`)。中核に `OscQueryTree`(名前空間の木と差分)・`OscQueryHostInfo`・`OscHttp` / `OscWebSocket` / `OscQueryCommand`・`OscMdns` / `OscMdnsService`・`OscQueryServer`・`OscQueryJson`
- 追加: 起動ごとの ID `OscBootId`(Play の開始ごとに作り直す)。HOST_INFO の `X_OSCDESK_BOOT_ID` と `/sys/pong` の第 2 引数に載せる。**契約の変更**: `/sys/pong` は `,i seq` から `,is seq bootId` になった
- 追加: 同期の合図の枠組み `OscSyncTracker` / `OscSyncSession` と、`OscReceiver` の `onSyncBegan` / `onSyncEnded`・`SyncBegan` / `SyncEnded`(DESIGN.md D-166)。合図のアドレスは `/sys/sync/begin` / `/sys/sync/end`(oscdesk の HID-487 で確定)
- 追加: `OscTarget` の `Display Name`(`DisplayName`)。OSCQuery の名前空間で対象の段の `DESCRIPTION` に載る。`OscRegistryEntry.TargetDescription`
- 撤去: 設計図(Catalog)の送信(`/sys/catalog/*`、`OscCatalog` / `OscCatalogDigest` / `OscCatalogSyncBudget`、`OscReceiver` の `Send Catalog` / `Catalog Name` / `RequestCatalogSync`)と、一覧の応答(`optionsFrom` / `keysFrom` へ返す `OscNameListPublisher` / `OscNameList` / `OscNameListFeed` / `OscStringList`、`OscReceiver.SendStrings`)。OSCQuery の名前空間(`RANGE` の `VALS` と行ごとのアドレス)に置き換えた(D-164)。見本の写し `catalog-samples.json` も外した
- 変更: 定義 JSON から求める行の `OscDefinitionRows` を `OscStringList.cs` から `OscDefinitionRows.cs` へ移した(振る舞いは変わらない)
- 追加: 拡張パッケージが定義する型(DESIGN.md D-121)。中核の `OscValueType` / `OscValueField`(基本型 `Int` / `Float` / `String` / `Bool`・`Record`・`Array` の組み合わせ + 制約 + 表示ヒント `WithHint`)と `OscOperationList.Composite(名前, 型, Action<OscRecord>)`。基本型だけの Record の値を、フィールドを宣言順に並べた引数で受けて Key が空の `OscRecord` で渡し、合わない受信は `type mismatch` で知らせる。OSCQuery の名前空間には、フィールドの型タグを並べた `TYPE` とフィールドごとの `RANGE` で載せる(型のスキーマの JSON は `ToSchemaJson` で作れる)。入れ子・可変長の型はスキーマを作れるが、値はまだ受けられない(HID-397)
- レコードの保持値と適用待ちの帳簿を足した(DESIGN.md D-099)。`OscKeyedBook<T>`(`keysFrom` が Unity 側の一覧のレコード。キーごとの直近の値・窓(同期の間など)の中で届いたキー・対象が現れるまでの適用待ち・居ないキーの警告を 1 回に絞る印。キーは初めて受けた順)、`OscUiRowBook<T>`(`keysFrom.source` が `"ui"` のレコード。行 ID の一覧が並びと削除の正、行 ID ごとの値と Name、行 ID ごとに一度振った連番)、`OscRecordReader`(フィールド id があれば id で、無ければ位置で読み、読めなかった理由をまとめて返す)。いずれも `Runtime/Core/`(`OscDesk.Receiver`)
- 受ける関数に `[OscAddress("/アドレス")]`(`OscAddressAttribute`、中核の `OscDesk.Receiver`)を付けておくと、インスペクタの「定義から配線([OscAddress] の関数を登録)」が、宣言したアドレスの行のうち型が引数と合う行のイベントへ永続リスナーとして登録する。エディタのスクリプトからは `OscReceiverWiring.WireFromDefinition` / `WireListeners` で同じことができ、結果を `OscWiringReport` で返す。同じ関数は足さず、手で登録した関数は消さない(DESIGN.md D-100)
- 変更: 行の無いアドレスの受信で既定では警告を出さないようにした(DESIGN.md D-102)。自分に無い対象への命令は通常の運用で届くため。`OscReceiver` の `Log Unhandled` を `Log Mismatches`(型・Record の不一致と読めないデータグラム。既定オン)に改名し(保存済みの値は `FormerlySerializedAs` で引き継ぐ)、行の無いアドレスは新しい `Log Unbound Addresses`(既定オフ。オンでも同じアドレスは 1 回だけ)で出す。エコー・pong の振る舞いは変わらない。出し分けは中核の `OscReceiveWarnings`(`Runtime/Core/`)
- 追加: 実行時に受け手を登録・解除する Registry(DESIGN.md D-107)。中核に `OscRegistry`(遅延生成の `Shared`、`Registered` / `Unregistered` / `Rejected` の event、`Deliver`)・操作の宣言 `OscOperation` / `OscOperationList`・アドレスの補助 `OscAddressNames`、`Runtime/` に拡張パッケージが継承する基底 `OscTarget`(`OnEnable` で登録、`OnDisable` で解除。アドレスは `/パッケージ名/対象名/操作名`)と、名前を付けて Prefab を生成・破棄する `OscSpawner`、インスペクタ `OscTargetEditor`。`Shared` は Play の開始ごとに `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` で空にする
- 追加: 届いたアドレスの OSC 1.0 のパターン(`*` `?` `[...]` `[!...]` `{a,b}`)の解釈(`OscAddressPattern`、DESIGN.md D-106)。パターンに一致した登録すべてへ渡す(1 つのパターンで 256 件まで)。記法を含まないアドレスは今までどおり完全一致
- 変更: `OscReceiver` の振り分けを Registry 経由にした(DESIGN.md D-108)。受信(`OscUdpTransport`)・接続確認とエコー(`OscLink`)・振り分け(`OscRouter`)を中核に分け、対応表の行をアドレスごとに Registry へ載せる。`OscReceiver` のシリアライズするフィールドと GUID は変わらない。同じアドレスの行を複数の `OscReceiver` に持たせた構成では、後から有効になった方の行が呼ばれなくなる(警告が出る)
- 追加: シーンに置いた `OscTarget` のアドレスが同じシーンの中で重なったら、保存時と Play の開始時に後に並ぶ方の対象名へ `_2` などを足して付け直す `OscTargetNameDeduplicator`(`Editor/`、DESIGN.md D-109)。Console とインスペクタに知らせ、Undo で戻せる。シーンをまたいだ重なりは警告だけ
- 変更: 定義 JSON の読み取り(`OscDefinitionReader`)が版 2(本体と `bindings.osc` を分けた形。DESIGN.md D-117)を読めるようにした。パラメータ・レコードのアドレスと一覧の要求は `bindings.osc` から引く。版 1 も今までどおり読める。サンプル `Minimal Receiver` の定義 JSON を版 2 にした
- PlayMode テストのアセンブリ `OscDesk.Receiver.PlayModeTests`(`Tests/PlayMode/`)を足した
- テストの受け側の MonoBehaviour を置くテスト専用のアセンブリ `OscDesk.Receiver.Tests.Fixtures`(`Tests/Runtime/`。テストのアセンブリなので `testables` に入れたときだけコンパイルされる)を足した

## [1.0.0] - 未公開

最初の版。oscdesk リポジトリの `OscSurface/Assets/OscReceiver/` を UPM パッケージにしたもの(DESIGN.md D-096)。

- 対応する契約: `docs/UNITY_PROTOCOL.md` の D-096 時点(`/sys/ping`・`/sys/pong`、同一アドレスへのエコー、UI で管理する行の `[s:ID, s:Name, ...]`(D-087)、自前の UDP / OSC(D-095))
- 構成: `Runtime/Core/`(`OscDesk.Receiver`、`UnityEngine` 非依存)、`Runtime/`(`OscDesk.Receiver.Runtime`、`OscReceiver`)、`Editor/`(`OscDesk.Receiver.Editor`)、`Tests/Editor/`(`OscDesk.Receiver.Tests`)、サンプル `Minimal Receiver`
- `Assets/OscReceiver/` にあった頃と、名前空間 `OscDesk.Receiver`・asmdef `OscDesk.Receiver`・スクリプトの GUID は変わらない。`OscReceiver` と `OscReceiverEditor` は `Assembly-CSharp` から専用のアセンブリ(`OscDesk.Receiver.Runtime` / `OscDesk.Receiver.Editor`)へ移った。`Assembly-CSharp` のスクリプトからはこれまでどおり参照でき、自前の asmdef からも `references` に `OscDesk.Receiver.Runtime` を足せば参照できるようになった
- EditMode テストが読む OSC のバイト列の見本は、リポジトリの `protocol/` を辿らずパッケージに同梱した写しを読む(利用側の `testables` でも通る)
