# Windows のビルドとインストーラー

アプリの実装は Forth です。Windows の単独実行ファイルは Forth Sigma の `APP-ENTRY!` と `SAVESYS` で作ります。同じ配布フォルダーには、Sigma で `pc8001.fs` を実行するためのソースとランタイムも入れます。

未署名のビルドとインストーラー作成は確認済みです。確認した原版 Sigma 0.15.2 には署名付き SAVESYS の読み込みに問題があり、署名ビルドにはランタイム側の対応が必要です。`-Sign` はこの不足を検出すると、実際の署名を始める前に停止します。

ビルド時は定義を読み込むだけで、電源投入・ROM 読み込み・メディア読み込み・画面・音声デバイスの作成は行いません。`roms`、ゲーム、テープ、ディスク画像は配布物に含めません。

## 必要なもの

- PowerShell 7。
- Windows x64 版 Sigma。確認に使ったのは0.15.2です。`sigma.exe` の隣の `SDL3.dll` と `SDL3-LICENSE.txt`、配布元の MIT `LICENSE` と `THIRD_PARTY_NOTICES.md` も必要です。
- インストーラーには Inno Setup 6 の `ISCC.exe`。
- `-Sign` を使う場合は Windows SDK の `signtool.exe` と、証明書を選ぶための環境変数 `CODESIGN_CERT`。この値は証明書の Subject を `/n` で指定するために使います。

## 単独実行ファイルとソース配布

```powershell
.\scripts\build-release.ps1 `
  -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' `
  -OutputDirectory 'dist\release-0.1.0' `
  -Sign -Smoke
```

`OutputDirectory` は空のディレクトリを指定してください。既存ファイルを削除する処理はありません。失敗したビルドをやり直す場合も、新しい出力先を選ぶか、内容を確認して利用者側で片付けてください。

`-Smoke` は、別の作業ディレクトリから単独実行ファイルの `--help` と `--app-version`、配布フォルダーから Sigma のソース起動の `--help` を確認します。ROM を要求せず、ウィンドウも開きません。

配布フォルダーには `PC8001emu.exe`、`sigma.exe`、SDL3、`pc8001.fs`、Forth のソース、テスト用ソース、ビルドスクリプト、利用手順、各ライセンスを入れます。WAV のテスト用 Python スクリプトも含めますが、エミュレーターの実行時には Python を使いません。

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
  -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' `
  -OutputDirectory 'dist\installer-0.1.0' `
  -Sign -Smoke
```

リリース用の作業フォルダーを新しく作り、単独版とソース配布を作ってから Inno Setup に渡します。出力名は `PC8001emu-0.1.0-windows-x64-setup.exe` です。必要なら `-IsccPath` と `-SignToolPath` でツールを明示できます。

インストール先の既定値は利用者ごとの `%LOCALAPPDATA%\Programs\PC8001emu` です。単独版・Sigma ソース版・アンインストールのショートカットを作ります。ROM やメディアの配置・上書きは行いません。

## 署名

**確認した Sigma 0.15.2 の制限**：SAVESYS の読み込み処理が物理的なファイル末尾だけを調べるため、Authenticode の証明書トレーラーが後ろに付くと保存アプリを認識できません。実証明書を使わず、PE の証明書テーブルを模擬して、この問題を再現しています。`-Sign` は実際の署名に入る前にこの配置で起動できるか検査し、対応しないランタイムでは停止します。署名して配布するには、署名付き SAVESYS に対応した Sigma が必要です。
[Sigma修正案](sigma-signing.md)をコピー上で検証しています。元のSigmaリポジトリと配布ランタイムには未適用です。

`-Sign` を指定すると、リリーススクリプトはアプリの EXE と配布する Sigma の EXE を署名します。インストーラースクリプトは Inno Setup の `SignTool` と `SignedUninstaller=yes` を使い、Setup と Uninstall の署名を行います。Inno Setup が作る一時的な自己コピーの署名も同じ仕組みで扱います。[Inno Setup の SignTool](https://jrsoftware.org/inno-setup/documentation/topic_setup_signtool.htm)、[SignedUninstaller](https://jrsoftware.org/inno-setup/documentation/topic_setup_signeduninstaller.htm)

署名用のダイジェストは SHA-256、タイムスタンプは RFC 3161 / SHA-256 を指定します。タイムスタンプ先の既定値は `http://timestamp.digicert.com` で、`CODESIGN_TIMESTAMP_URL` で変更できます。署名ツール・証明書の指定が欠けていれば、署名を省略して続けずエラーにします。

Inno Setup から呼ぶ `scripts/sign.ps1` は証明書の指定を環境変数から読み、通常のログや Inno Setup の引数にその値を出しません。各ファイルの署名とタイムスタンプを確認し、ファイル名・SHA-256・検証結果だけの記録をビルド用フォルダーに残します。インストーラーの作成後、Setup と Uninstall の署名処理が呼ばれた記録も確認します。`-Sign` 時は `-Smoke` を省略しても署名後のアプリ起動確認を行います。

SDL3 の DLL は元のファイルとライセンスをそのまま配布します。Sigma 自体と付属ライブラリのライセンスは `licenses/sigma` に保持します。

## 検証の範囲

スクリプトの動作確認として、一時フォルダーで unsigned のビルドと Inno Setup コンパイルを実行しています。インストーラーを実行して Windows にインストールする操作と、実証明書での署名は行っていません。署名引数・環境変数・検証記録・指定不足時の停止はダミーの署名ツールで試験します。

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
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/build-smoke.fs `
  -e 'SAVESYS .work/build-smoke.exe BYE'
.\.work\build-smoke.exe
```

バージョンを更新するときは [version-update-checklist.md](version-update-checklist.md) を参照してください。
