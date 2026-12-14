# PC8001emu

Forth Sigma で初代 PC-8001 を再現するエミュレーターです。現在開発中です。
実装対象は本体、PC-80S31、PCG-8100、本体ブザー、単音・3音サウンド、
テープ・ディスクの読み書きです。完成済みの機能と未検証の機能は分けて記録します。

## 現時点での確認

Sigma 0.15.2 の Windows 実行ファイルで、以下を確認しています。

- N-BASIC v1.10 の起動、文字・属性・セミグラフィック・PCG の描画。
- キーマトリクスによる入力、`PRINT 2+3` の結果 `5`、登録した BASIC プログラムの実行。
- 実 ROM を使った CMT/T88 の `CSAVE → NEW → CLOAD → LIST → RUN`。
- WAV音声の復調と、実ROMによる `CLOAD`・BASICプログラム実行。
- PC-8011/PC-8012の拡張RAM、バンク切替、実ROM起動とDMA。
- PCG の単音・3音切り替え、本体ブザー、48 kHz の PCM 標本生成。
- 本体・ディスク装置の独立 Z80 と8255による通信、装置 CPU からの FDC 転送。
- D88 の読み書き、書き込み禁止、フォーマット、壊れた画像の検出。
- Windows のウィンドウで180フレームを実行し、181回分の描画処理完了と PCM 接続を確認。

装置側の実 ROM によるディスク起動、実機とのタイミング比較、実音声の聴取、
ホスト側からの物理キー入力は未検証です。自動入力試験はキーマトリクスを通しています。
詳しい実装状況と確認待ち事項は [docs/status.md](docs/status.md) を参照してください。

作業キューは tque #1868「PC-8001」です。

## 現在の開発版を起動する

PowerShell でリポジトリのルートへ移動し、Sigma のパスを指定して実行します。

```powershell
.\scripts\run.ps1 -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe'
# WAVを接続して起動する場合
.\scripts\run.ps1 -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' --tape 'roms/tape/example.wav'
# CMT/T88に録音する場合（BASICでCSAVEを実行し、F12で終了）
.\scripts\run.ps1 -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' --record 'roms/tape/new.t88'
```

オプションは [CLIの説明](docs/cli.md)、SAVESYSによる単独版とInno Setupの作成は
[ビルド手順](docs/build.md) を参照してください。未署名の機能確認は成功しています。
Sigma 0.15.2では署名付きSAVESYSの読込に問題があるため、`-Sign` は署名前に停止します。

F1〜F5 は PC-8001 のファンクションキー、Esc は PC-8001 の ESC として使います。
ホストの操作は次のとおりです。

| キー | 操作 |
|---|---|
| F6 | PCG の表示を切り替え |
| F7 | 単音・3音を切り替え |
| F8 | テープを巻き戻し |
| F9 | 一時停止・再開 |
| F10 | 本体と各装置をリセット |
| F12 | 終了 |

テープ・ディスクを接続する Forth API は [テープ](docs/tape.md) と
[ディスク](docs/disk.md) の文書にあります。CLIで入力媒体とCMT/T88の録音先を指定できます。
D88の保存操作は、保存方式の確認待ちです。

WAVはPCM 8/16ビット、モノラル／ステレオの入力に対応します。
600 bpsが初期値です。1200 bpsは読み込む前に指定します。

```forth
600 TAPE-CMT-BAUD !
S" roms/tape/example.wav" TAPE-LOAD
```

読み込み後、BASICで `CLOAD` を実行します。WAV出力は未対応です。
詳しくは [WAV読込](docs/wav.md)、[拡張RAM](docs/expansion.md) を参照してください。

## ROM

リポジトリのルートから実行します。
`roms/system/n80v110.rom`（24,576バイト）と
`roms/system/font.rom`（2,048バイト）を利用者が用意してください。
`roms` は Git 対象外です。ディスク装置の ROM は別途必要です。

## コアの検証

PowerShell で実行します。Sigma のパスは環境に合わせて変更してください。
WAVの試験データ生成にはPythonを使います。エミュレーターの実行には不要です。

```powershell
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/cpu.fs
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/core.fs
.\scripts\test.ps1 -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe'
# 実際のウィンドウ・PCM デバイスも確認する場合（180フレームで自動終了）
.\scripts\test.ps1 -SigmaPath 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' -Window
```

## ライセンス

GPL-3.0-or-later。再利用した Z80 コアは MIT ライセンスです。
詳細は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
