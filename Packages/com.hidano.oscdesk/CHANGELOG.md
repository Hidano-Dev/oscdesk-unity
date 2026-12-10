# Changelog

`com.hidano.oscdesk` の変更履歴です。版は [Semantic Versioning](https://semver.org/lang/ja/) に従い、Unity との契約(oscdesk リポジトリの `docs/UNITY_PROTOCOL.md`)の Unity 側の振る舞いを互換でなく変える変更は major を上げます。版と契約の対応は [README.md](README.md) の「版と契約の対応」を参照してください。

## [1.0.0] - 2026-12-10

最初の公開版。oscdesk リポジトリの `OscSurface/Assets/OscReceiver/` を UPM パッケージにしたもの(oscdesk の DESIGN.md D-096)で、別リポジトリ oscdesk-unity に移した(D-136)。公開までの開発中の変更(足してから公開前に外したものを含む)は、この版にまとめた。経緯は oscdesk の DESIGN.md と oscdesk-unity の git の履歴にある。

- 対応する契約: oscdesk の `docs/UNITY_PROTOCOL.md` の D-184 時点(下の README の「版と契約の対応」)
- 受信と振り分け: `OscReceiver` が受けた OSC のアドレスを、インスペクタで組む対応表の行(Trigger / Int / Float / String / Bool / Record / Strings)の UnityEvent へ振り分ける。実行時の受け手の登録簿 `OscRegistry` と、拡張パッケージが継承する `OscTarget`・生成担当の `OscSpawner`(D-107・D-108)。OSC 1.0 のアドレスのパターン(D-106)。拡張パッケージが定義する組み合わせの型 `OscValueType`(D-121)
- 接続確認とエコー: `/sys/ping` に `/sys/pong ,is seq bootId`(起動ごとの ID `OscBootId`)を返し、`/sys/` 以外の受信は同じアドレスへ受けた値を返す(bool は `i` の 0/1。D-172)。`/sys/stats/request` への応答、`/sys/ignored`・`/sys/failed`(D-105)
- 同期の合図: `/sys/sync/begin` / `/sys/sync/end` を `onSyncBegan` / `onSyncEnded`・`SyncBegan` / `SyncEnded`(`OscSyncTracker` / `OscSyncSession`)で知らせる(D-166)
- OSCQuery: 登録した行と操作を OSCQuery の名前空間として HTTP / WebSocket で公開し、mDNS(`_oscjson._tcp`)で告知する(D-164)
- OSC と UDP: 外部パッケージに依存しない OSC 1.0 のコーデック `OscCodec`(bool は `T` / `F` で書く。D-183)と IPv4 の UDP `OscUdpTransport`(D-095)
- 補助: 関数の登録の宣言 `[OscAddress]` と、インスペクタの「[OscAddress] から行を追加して配線」(D-100・D-184)。レコードの帳簿 `OscKeyedBook<T>` と読み取りの補助 `OscRecordReader`(D-099)。受信の観測と途絶・再開のイベント(D-052・D-060)
- 構成: `Runtime/Core/`(`OscDesk.Receiver`、`UnityEngine` 非依存)、`Runtime/`(`OscDesk.Receiver.Runtime`)、`Editor/`(`OscDesk.Receiver.Editor`)、`Tests/Editor/`・`Tests/PlayMode/`・`Tests/Runtime/`(テストのアセンブリ。`testables` に入れたときだけコンパイルされる)、サンプル `Minimal Receiver`。名前空間はすべて `OscDesk.Receiver`
- `Assets/OscReceiver/` にあった頃と、名前空間・asmdef `OscDesk.Receiver`・`OscReceiver` のスクリプトの GUID は変わらない。`OscReceiver` と `OscReceiverEditor` は `Assembly-CSharp` から専用のアセンブリへ移った
- MIT ライセンス(`LICENSE.md`。D-180)
