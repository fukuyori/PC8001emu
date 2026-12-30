# Sigma の署名付き SAVESYS 対応案

## 現在の対応状況（2026-12-14）

以下は修正前に作成した提案と当時の検証記録です。
Sigma側では提案パッチをコミット`10cf580`として適用し、0.15.3で対応済みと報告されています。
[ForthSigma #6の完了報告](https://github.com/fukuyori/ForthSigma/issues/6#issuecomment-7698213190)には、
実証明書での署名後のAPP-ENTRY起動、再SAVESYS、再署名後の起動まで記録されています。
32bit Windowsアプリの実起動の確認は tque #4339 に登録しています。
PC8001emuでもSigma 0.15.3を使った`build-installer.ps1 -Sign -Smoke`が成功しました。
アプリ・配布Sigma・Setupの署名とタイムスタンプ、署名後の起動、Inno Setupで生成したアンインストーラーの署名記録を確認済みです。
その後、検証用ディレクトリへの実インストール、起動、実際のunins000.exeの署名検証、アンインストールと利用者ファイル保持も確認しました。
[実署名の検証記録](build.md#sigma-0153での実署名確認2026-12-14)を参照してください。
このリポジトリからSigma本体への追加適用は不要です。

## 当時の提案

この文書と [パッチ](patches/sigma-signed-savesys.patch) は **未適用の修正提案**です。対象は `D:\home\source\zig\forthz` の `275b87a093d45bf54ea132588363ce8d55e8ec83`（Sigma 0.15.2）。外部リポジトリを変更せず、本リポジトリの `.work/sigma-signed-draft/tree` へ読み取りコピーして検証しました。外部リポジトリへの適用・コミット・配布更新はこの提案には含みません。

## 問題と修正範囲

現行の `src/main.zig` は実行ファイル末尾の20byteだけから `SIGEND01` を読みます。署名の証明書テーブルを SAVESYS の後ろに付けると画像を見つけられず、APP-ENTRY を起動できません。SAVESYS の再保存も同じ EOF 固定判定を使っています。

修正案は `src/host_saved_image.zig` に共通の画像位置判定を置き、起動側と再保存側から呼び出します。

- 通常の末尾 footer を優先し、既存の未署名 SAVESYS と非 PE 実行ファイルの経路を保つ。
- PE32 / PE32+ の宣言された Optional Header サイズと Directory 数を確認し、Security Directory の**ファイルオフセット**とサイズを読む。
- 証明書テーブルの範囲、8byte 境界、各 WIN_CERTIFICATE の長さと丸めた長さを検査する。さらに SizeOfHeaders とセクションテーブルの範囲を検証し、証明書がヘッダや各セクションの raw data の末尾より前にないことを確認する。画像の中を証明書として指す構成や、末尾証明書の後ろに説明できないデータがある構成を拒否する。
- 証明書直前の0～7byteのゼロ padding の範囲だけで footer を探す。`SIGEND01` が見つかった後の不整合は `InvalidImage` とし、任意の位置を全文検索しない。
- 8byte以上の間隔や非ゼロの区切りを持つ非標準配置のfooterは検出しない。この場合は画像なしの通常CLIと判定される。対応範囲を広げる探索は行っていない。
- 再保存では既存画像と末尾証明書をコピーせず、新しい未署名画像を作る。PE の Security Directory と CheckSum は0にする。旧方式で署名付き runtime の証明書が base 内に残った画像は、base 内の証明書バイトを保持し、ディレクトリを無効化する。実行コードやセクション位置は移動しない。これは手動の実行試験でも確認した。
- 保存先の安全性検査、一時ファイル、原子的な公開、既存の故障注入テストを維持する。

証明書の位置・長さの根拠は [Microsoft PE Format](https://learn.microsoft.com/en-us/windows/win32/debug/pe-format#the-attribute-certificate-table-image-only)。Certificate Table は RVA ではなくファイル位置を使い、各項目を8byte単位に配置します。この変更は証明書コンテナの位置判定であり、署名の信頼性や発行者を検証する処理ではありません。標準の署名配置以外（footer と証明書の間に8byte以上ある場合、非ゼロの区切り、証明書後の追加データ）は対応範囲外です。長い任意の領域を検索して古い画像を復元する処理は行いません。

署名検証は既存ビルドスクリプトの `Get-AuthenticodeSignature` / SignTool 検証が担当します。

## 検証

2026-12-14、Windows x64 / Zig 0.17.1 で実施しました。秘密鍵の署名操作、PIN入力、実証明書の使用は行っていません。自作 SAVESYS app についてここでいう「証明書付き」は、長さ8byte等の自作 WIN_CERTIFICATE コンテナを付けた配置テストです。実際に信頼できる署名があることを意味しません。

| 確認 | 結果 |
|---|---|
| 元リポジトリで `git apply --check` | 成功。適用していない |
| コピー先で `zig build -Doptimize=ReleaseFast` | 成功 |
| コピー先で `zig build test -Doptimize=ReleaseFast` | 境界検証強化後も全体成功（exit 0）。初回はコピー先の tests/data 不足で2項目のコンパイル失敗し、fixture コピー後に解消 |
| ロケータ単体ハーネス | 5テスト群成功。PE32/PE32+、padding 全8通り、複数証明書、不正範囲、画像・ヘッダ・セクションとの重複、探索範囲制限、破損 footer |
| 公開署名済みの既存 pwsh.exe | 署名状態 Valid。301,344byte、証明書位置291,328byte。実ファイルの読取コピーを同一ロケータに通して画像なし・証明書ありの判定成功 |
| 実際に生成した SAVESYS app の起動 | 成功 |
| app にコンテナを追記し `Assert-PC8001SignedImageSupport` | 成功。APP が起動 |
| コンテナ付き app から再 SAVESYS →起動 | 成功。base 長が元と同じで Security Directory は0 |
| コンテナ付き runtime から SAVESYS →起動 | 成功 |
| 旧構成の base 内コンテナを持つ app の起動・再保存・再起動 | 成功 |
| 自作 app / installer の実証明書による署名・タイムスタンプ・信頼検証 | この試験では対象外。後にPC8001emuで確認（[ビルド](build.md)） |

起動試験の単純な APP-ENTRY は `signed saved app ready` 等を出力する自作コードです。ROM、テープ、ディスクは読み込んでいません。通常 app の base 長は 2,708,992byte、署名配置テスト後の再保存でも同じでした。未署名 app と再保存 app はともに2,796,783byteで Security Directory が0でした。

追加した Sigma ホスト回帰テストは、署名コンテナ付き runtime からの保存、CheckSum / Directory のクリア、証明書付き画像の読込、再保存後の画像一致と base 長の維持を検査します。パッチには合計6テスト群（ロケータ5群、ホスト1群）を含めています。

Claude Code による読取レビューでは、適用を阻止すべき確定不具合の指摘はありませんでした。レビューで示された証明書位置の下限不足は SizeOfHeaders / section raw end の検証と回帰テストを追加しました。実署名ファイルとの互換性懸念は既存の署名済み pwsh.exe で配置判定を確認しましたが、この結果だけで自作 app の実署名後の動作を検証したとは扱いません。PE32 はロケータの合成テストで検査しており、32bit Windows アプリの起動試験は行っていません。

## 適用前に残る確認

Sigma 側でのレビューと適用許可が必要です。適用する場合は最新 HEAD と作業ツリーを再確認し、パッチを確認した後に通常の Sigma テストとリリースビルドを実行します。旧形式で base 内に証明書が残る app は、修正済み Sigma で一度再 SAVESYS してから署名します。その後、利用者の署名環境で app・installer・uninstaller を `-Sign` で作成し、署名後の起動と署名検証を確認する必要があります。現在配布されている Sigma 実行ファイルは変更していません。

## ライセンス

Sigma は MIT License、Copyright (c) 2026 fukuyori です。この提案パッチの Sigma 向け追加コードも MIT License とします。ライセンス全文は [vendor/sigma/LICENSE](../vendor/sigma/LICENSE) に保持しています。適用・再配布時も Sigma の `LICENSE` を保持してください。本リポジトリには Sigma 全ソースや検証用実行ファイルを追加していません。
