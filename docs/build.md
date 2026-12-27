# Windows のビルドとインストーラー

アプリの実装は Forth です。Windows の単独実行ファイルは Forth Sigma の `APP-ENTRY!` と `SAVESYS` で作ります。同じ配布フォルダーには、Sigma で `pc8001.fs` を実行するためのソースとランタイムも入れます。

署名付きのビルドとインストーラー作成をSigma 0.15.3で確認済みです。署名ビルドにはSigma 0.15.3以降を使用してください。
署名付きSAVESYSへの対応は[ForthSigma #6の完了報告](https://github.com/fukuyori/ForthSigma/issues/6#issuecomment-7698213190)で確認しました。
PC8001emuでも実証明書による署名・タイムスタンプ・署名後の起動を確認しました。`-Sign` は非対応ランタイムを検出すると、実際の署名を始める前に停止します。

ビルド時は定義を読み込むだけで、電源投入・ROM 読み込み・メディア読み込み・画面・音声デバイスの作成は行いません。`roms`、ゲーム、テープ、ディスク画像は配布物に含めません。

## 必要なもの

F11のディスク・テープ設定には、実行時にSigmaから起動できるTcl/Tkの `wish` が必要です。
PATHまたは `SIGMA_WISH` で指定します。Tcl/Tk本体は同梱しません。
ビューの `src/media-settings.tcl` はソース読み込み時に辞書へ取り込み、SAVESYSにも格納します。
保存版は実行時の作業フォルダーからTclソースを読み込みません。
設定画面の試験を加える場合は `./scripts/test.ps1 -MediaUI` を実行します。

SR対応の保存アプリには、YM2203/ymfm音源APIを有効にしたSigmaが必要です。
今回のソース起動とSAVESYS起動の確認にはSigma 0.15.7を使用しました。
初代・mkIIの起動条件と、署名付きSAVESYSに必要な従来の条件は変わりません。

- PowerShell 7。
- Windows x64 版 Sigma。署名ビルドは0.15.3以降。署名ビルド確認には0.15.3を使用しました。`sigma.exe` の隣の `SDL3.dll` と `SDL3-LICENSE.txt`、配布元の MIT `LICENSE` と `THIRD_PARTY_NOTICES.md` も必要です。
- インストーラーには Inno Setup 6 の `ISCC.exe`。
- `-Sign` を使う場合は Windows SDK の `signtool.exe` と、証明書を選ぶための環境変数 `CODESIGN_CERT`。この値は証明書の Subject を `/n` で指定するために使います。

## 単独実行ファイルとソース配布

```powershell
.\scripts\build-release.ps1 `
  -SigmaPath sigma `
  -OutputDirectory 'dist\release-0.1.0' `
  -Sign -Smoke
```

`OutputDirectory` は空のディレクトリを指定してください。既存ファイルを削除する処理はありません。失敗したビルドをやり直す場合も、新しい出力先を選ぶか、内容を確認して利用者側で片付けてください。

`-Smoke` は、別の作業ディレクトリから単独実行ファイルの `--help` と `--app-version`、配布フォルダーから Sigma のソース起動の `--help` を確認します。ROM を要求せず、ウィンドウも開きません。

配布フォルダーには `PC8001emu.exe`、`sigma.exe`、SDL3、`pc8001.fs`、Forth のソース、テスト用ソース、ビルドスクリプト、利用手順、各ライセンスを入れます。
`vendor/ym2203`の16個のForthソース・出典README・MIT/BSD-3-Clause全文も保持します。
`scripts/*.fs`の音源試聴・性能測定例と、`tests/*.py`のWAV/描画試験用生成器・波形レポートを含めますが、
エミュレーターの実行時にはPythonを使いません。Inno Setupも同じ拡張子・ファイルの許可リストを使います。
署名の経緯を説明する文書が参照する`docs/patches/*.patch`も保持します。適用は行いません。

```powershell
# 単独版のアプリの版番号
.\dist\release-0.1.0\PC8001emu.exe --app-version
# Sigma で同じソースを起動する例
Set-Location .\dist\release-0.1.0
.\sigma.exe pc8001.fs --help
```

Sigma 0.15.2 は、保存アプリに渡した単独の `--version` を先に処理して Sigma 自体の番号を返します。アプリの番号は `--app-version` で確認します。

`build-app.fs` は起動抑止の `NO-APP-START` を定義してからアプリの定義を読み込み、完成した `APP-MAIN` を登録します。`SAVESYS` がファイル名を1トークンで読むため、ビルドスクリプトは空白を含まない相対パスにいったん保存してから出力先へコピーします。リポジトリや出力先のパスに空白があっても扱えます。

## インストーラー

```powershell
.\scripts\build-installer.ps1 `
  -SigmaPath sigma `
  -OutputDirectory 'dist\installer-0.1.0' `
  -Sign -Smoke
```

リリース用の作業フォルダーを新しく作り、単独版とソース配布を作ってから Inno Setup に渡します。出力名は `PC8001emu-0.1.0-windows-x64-setup.exe` です。必要なら `-IsccPath` と `-SignToolPath` でツールを明示できます。

インストール先の既定値は利用者ごとの `%LOCALAPPDATA%\Programs\PC8001emu` です。単独版・Sigma ソース版・アンインストールのショートカットを作ります。ROM やメディアの配置・上書きは行いません。

## 署名

**確認した Sigma 0.15.2 の制限**：SAVESYS の読み込み処理が物理的なファイル末尾だけを調べるため、Authenticode の証明書トレーラーが後ろに付くと保存アプリを認識できません。実証明書を使わず、PE の証明書テーブルを模擬して、この問題を再現しています。`-Sign` は実際の署名に入る前にこの配置で起動できるか検査し、対応しないランタイムでは停止します。署名して配布するには、署名付き SAVESYS に対応した Sigma が必要です。
[Sigma修正案](sigma-signing.md)は、Sigma側でコミット`10cf580`として適用され、0.15.3で対応済みと報告されています。
Sigma側では実証明書での署名後の起動と再保存・再署名も検証済みです。PC8001emu側の署名ビルド確認結果は下記に記録します。

`-Sign` を指定すると、リリーススクリプトはアプリの EXE と配布する Sigma の EXE を署名します。インストーラースクリプトは Inno Setup の `SignTool` と `SignedUninstaller=yes` を使い、Setup と Uninstall の署名を行います。Inno Setup が作る一時的な自己コピーの署名も同じ仕組みで扱います。[Inno Setup の SignTool](https://jrsoftware.org/inno-setup/documentation/topic_setup_signtool.htm)、[SignedUninstaller](https://jrsoftware.org/inno-setup/documentation/topic_setup_signeduninstaller.htm)

署名用のダイジェストは SHA-256、タイムスタンプは RFC 3161 / SHA-256 を指定します。タイムスタンプ先の既定値は `http://timestamp.digicert.com` で、`CODESIGN_TIMESTAMP_URL` で変更できます。署名ツール・証明書の指定が欠けていれば、署名を省略して続けずエラーにします。

Inno Setup から呼ぶ `scripts/sign.ps1` は証明書の指定を環境変数から読み、通常のログや Inno Setup の引数にその値を出しません。各ファイルの署名とタイムスタンプを確認し、ファイル名・SHA-256・検証結果だけの記録をビルド用フォルダーに残します。インストーラーの作成後、Setup と Uninstall の署名処理が呼ばれた記録も確認します。`-Sign` 時は `-Smoke` を省略しても署名後のアプリ起動確認を行います。

SDL3 の DLL は元のファイルとライセンスをそのまま配布します。Sigma 自体と付属ライブラリのライセンスは `licenses/sigma` に保持します。
音源機能付きSigmaの`THIRD_PARTY_NOTICES.md`にはnative ymfmのBSD-3-Clause全文が含まれます。
これはForth製音源の`vendor/ym2203`に保持するライセンスと、双方を配布する理由が異なります。

## 配布内容と機種別起動の検証

次の検証はリポジトリ側のスクリプトから、生成した配布フォルダーに対して実行します。

```powershell
.\scripts\test-release.ps1 -ReleaseDirectory 'dist\release-0.1.0'
# 利用者のROMを明示して6構成のソース版・単独版を検証する場合
.\scripts\test-release.ps1 -ReleaseDirectory 'dist\release-0.1.0' `
  -RomDirectory 'roms\system' -Window -ReportPath '.work\release-check.json'
```

ROM・媒体・作業用ディレクトリの混入、リポジトリの対象ソース・全文ライセンスとのハッシュ一致、
native ymfmの通知、別作業ディレクトリからのhelp/versionを検査します。
配布runtimeだけでCLIとForth/native音源のROM不要試験を実行し、依存ソースの欠落も検出します。
`-RomDirectory`指定時は初代N、mkII N/N80、SR N/N80/N80SRを各120フレーム実行します。
`-Window`では同じ構成を各180フレーム、実ウィンドウ・PCMでも起動します。
ROMを配布先へコピーせず、インストーラーの実行やシステムへのインストールも行いません。
この検査のための生成物は公開リリースではありません。
mkII/SRの統合結果は[配布統合の検証](mk2-sr-distribution-validation.md)を参照してください。

## 検証の範囲

スクリプトの動作確認として、検証用フォルダーで未署名と実証明書による署名付きビルドを実行しました。
検証用ディレクトリへの実インストール、インストール後の起動とアンインストールも確認済みです。
署名引数・環境変数・検証記録・指定不足時の停止については、過去のダミーツール試験と今回の実署名の結果を分けて記録します。

### Sigma 0.15.3での実署名確認（2026-12-14）

`scripts/build-installer.ps1 -Sign -Smoke`を実行し、次の結果を確認しました。
環境変数`CODESIGN_CERT`の値、証明書の詳細、秘密鍵情報は記録しません。

| 確認 | 結果 |
|---|---|
| 使用runtime | `sigma`、0.15.3。ソースHEADは`1ebef4a` |
| `PC8001emu.exe`と配布用`sigma.exe` | SignTool検証成功、Authenticode `Valid`、タイムスタンプあり |
| 署名後のスモーク試験 | 別ディレクトリから単独版help/app-version、署名済みSigmaによるソース版helpが成功 |
| 署名後の実ROM起動 | 単独版で3フレーム、195,241 Tステートで正常終了（ヘッドレス・ディスクなし） |
| 署名付きInno Setupコンパイル | 成功。Setupの署名は`Valid`、タイムスタンプあり |
| アンインストーラーの署名 | Inno Setupが生成した`uninst.e32.tmp`の署名とタイムスタンプを署名時に検証し、SHA-256付き記録を保存 |
| 配布物のROM除外 | スモーク試験でROMディレクトリがないことを確認 |
| 署名済みSigma 0.15.3で全体試験 | `scripts/test.ps1 -Window`成功。実ROM試験を含む。ウィンドウ181/181描画完了、PCM underrun 0、標本破棄0、ディスクメニュー8/8描画完了 |

検証用インストーラーは`.work/installer-signed-20261214/PC8001emu-0.1.0-windows-x64-setup.exe`です。
単独版・配布用Sigma・ソースは`build/installer-585fab14064d4a7883c4817ebe3f522b/release`、
署名記録は同じ作業フォルダーの`sign-receipts`にあります。公開リリースではありません。
その後、次のライフサイクル試験で実際の`unins000.exe`も検証・実行しました。

### インストールとアンインストールの確認

```powershell
.\scripts\test-installer.ps1 -InstallerPath '.work\installer-signed-20261214\PC8001emu-0.1.0-windows-x64-setup.exe'
```

このスクリプトは既存のPC8001emuの登録や既定インストール先がある場合は停止します。
リポジトリ内の新しい検証用フォルダーへインストールし、ショートカットは作成しません。
アプリ・Sigma・インストールされた`unins000.exe`の署名とタイムスタンプ、別の作業ディレクトリからの
単独版/ソース版の起動と版番号、ROM非同梱を確認してからアンインストールします。
削除対象がこの検証ディレクトリ内であることを検査し、完了後に登録・配布ファイルが消え、
試験用に追加した利用者ファイルが保持されることを確認します。

結果は`build/install-test-1c4365e4bc234cfe8494aee94beb0be0/result.json`、
同じディレクトリの`install.log`と`uninstall.log`に保持しています。
初回の試験は一時ファイルから動く第二段階のアンインストーラーの完了を待たずに判定して失敗しました。
ログで第二段階の正常終了を確認し、登録・配布ファイルの消失を最大10秒待つよう試験スクリプトを修正した後に成功しました。

### 以前の検証記録

2026-12-14 の確認結果は次のとおりです。

| 確認 | 結果 |
|---|---|
| 実アプリの SAVESYS と `build-release.ps1 -Smoke` | 成功。別ディレクトリからの単独版 help/app-version とソース版 help を確認 |
| 単独版・配布ソース版を別ディレクトリから起動 | 明示した利用者の ROM フォルダーを使い、各3フレーム・195,241 Tステートで正常終了 |
| 実アプリの unsigned Inno Setup コンパイル | Inno Setup 6.7.3 で成功。インストーラー自体は実行していない |
| コアの SAVESYS | 10項目、失敗0。ROM・メディア・音声未接続、両 CPU と I/O 呼び出しを確認 |
| 署名処理のダミーツール試験 | 引数、環境変数だけでの証明書指定、検証記録、証明書指定不足時の拒否を確認 |
| ダミーツールが成功を返した未署名ファイル | Authenticode 検証で拒否することを確認 |
| Sigma 0.15.2 の模擬 PE 証明書トレーラー | 保存アプリを認識しない問題を再現。`-Sign` の能力検査は署名ツールを一度も呼ばず停止 |

確認用の生成物は `.work/release real app 20261214` と `.work/installer real app 20261214` に置きました。いずれも機能確認用の未署名ファイルで、公開リリースではありません。
CLIレビュー修正後にも `build-installer.ps1 -Smoke` を実行し、`.work/installer-cli-reviewed` に未署名インストーラーを作成しました。
この処理内で作成した単独版でも、明示したROMフォルダー・WAV・PC-8012を使って3フレーム正常終了しました。
`--record`追加後は `.work/installer-record-reviewed` へ再作成し、単独版のT88録音終了・再読込も確認しました。

コアだけの SAVESYS 検証は次のように実行できます。このテストは ROM を読みません。

```powershell
New-Item -ItemType Directory -Path .work -Force | Out-Null
& sigma tests/build-smoke.fs `
  -e 'SAVESYS .work/build-smoke.exe BYE'
.\.work\build-smoke.exe
```

バージョンを更新するときは [version-update-checklist.md](version-update-checklist.md) を参照してください。
