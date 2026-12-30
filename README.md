# PC8001emu

Forth Sigma でPC-8001、PC-8001mkII、PC-8001mkIISRを再現するエミュレーターです。現在開発中です。
機種とBASICモードは `--model`・`--mode` または起動スクリプトの `MODEL`・`MODE` で選べます。
mkIISRはYM2203/ymfm音源機能を有効にしたSigmaで起動できます。ヘッドレス起動にも、この音源機能が必要です。
実装対象は本体、PC-80S31、PCG-8100、本体ブザー、単音・3音サウンド、
テープ・ディスク・[SDカード](docs/disk.md#sdカード)の読み書きです。実装と検証の範囲は[実装状況](docs/status.md)を参照してください。

## 現時点での確認

Sigma 0.15.2および0.15.3のWindows実行ファイルで、以下を確認しています。

- N-BASIC v1.10 の起動、文字・属性・セミグラフィック・PCG の描画。
- キーマトリクスによる入力、`PRINT 2+3` の結果 `5`、登録した BASIC プログラムの実行。
- 実 ROM を使った CMT/T88 の `CSAVE → NEW → CLOAD → LIST → RUN`。
- WAV音声の復調と、実ROMによる `CLOAD`・BASICプログラム実行。
- PC-8011/PC-8012の拡張RAM、バンク切替、実ROM起動とDMA。
- PCG の単音・3音切り替え、本体ブザー、48 kHz の PCM 標本生成。
- 本体・ディスク装置の独立 Z80 と8255による通信、装置 CPU からの FDC 転送。
- D88 の読み書き、書き込み禁止、フォーマット、壊れた画像の検出。
- Windows のウィンドウで180フレームを実行し、181回分の描画処理完了と PCM 接続を確認。
- 利用者配置のCacormをD88・CMT・WAVから起動し、タイトル表示とSPACEによる開始を確認（入力はキーマトリクス経由）。

装置側の実ROMによるDisk BASICの起動・保存・再読込も確認しました。
ホスト側のキー入力は利用者の手動操作で、BASIC計算、従来のF11メニュー、Escでの復帰、F12終了を確認済みです。
自動入力試験はキーマトリクスを通しています。
詳しい実装状況と確認待ち事項は [docs/status.md](docs/status.md) を参照してください。

作業キューは tque #1868「PC-8001」です。

### mkIIの確認（Sigma 0.15.3）

N/N80-BASICの起動とキーマトリクス経由の計算、裏RAMと増設バンク、
640×200/320×200の描画、実ROMの`CMD LINE`・`CMD PSET`を確認しました。
実ウィンドウ180フレームでも描画181/181、PCM underrun・標本破棄0でした。
採用モデルと対象別の結果は [mkII統合検証](docs/mk2-validation.md) を参照してください。
Sigma 0.15.7では機種・BASICモード別の媒体読書きも検証しました。
結果と対象は[媒体・周辺機器検証](docs/mk2-sr-media-validation.md)を参照してください。

### SR音源の確認（Sigma 0.15.7）

native YM2203を本体のI/O・割り込み・PCMへ接続し、実時間動作とunderrun・標本破棄0を確認しました。
自作FM/SSG音階を利用者が聴き、現在の音量・音色・テンポと混合比を了承しました。
[本体への音源接続](docs/sr-audio-machine.md)と[試聴結果](docs/sr-audio-audition.md)を参照してください。

SRのN/N80/N80SR起動、4画面モード、かなCG、描画優先順位、割り込み、GET@/PUT@を検証済みです。
初代・mkII/SRの対象モードで媒体読書きと周辺機器を検証しました。
選定したmkIIのMario Bros. SpecialとSRのMappyは、実キーによる開始・移動と音を利用者が確認し、
両作品ともPCM underrun・標本破棄0でした。範囲は[選定ソフト検証](docs/selected-games-validation.md)を参照してください。

| 機種 | 使用できるBASICモード | 省略時 |
|---|---|---|
| `8001` | `n` | `n` |
| `8001mk2` | `n`, `n80` | `n80` |
| `8001mk2sr` | `n`, `n80`, `n80sr` | `n80sr` |

## 現在の開発版を起動する

Windows・macOS・Linux共通の起動方法です。各OS用のSigmaをPATHに配置し、リポジトリのルートから直接実行します。

```sh
sigma pc8001.fs
# FORTH SIGMA EX を自動でロードし、起動したら手動操作に戻す
sigma pc8001.fs --script roms/scripts/forth-sigma.boot
# 初代PC-8001でSDから起動する場合（ファイルは利用者が用意）
sigma pc8001.fs --sd sd.img --sd-loader loader.bin
# mkIIのN80-BASICをディスク装置なしで起動する場合
sigma pc8001.fs --model 8001mk2 --mode n80 --no-disk
# SRのN80SR-BASICを起動する場合（音源機能付きSigma）
sigma pc8001.fs --model 8001mk2sr --mode n80sr --no-disk
# WAVを接続して起動する場合
sigma pc8001.fs --tape 'roms/tape/example.wav'
# CMT/T88に録音する場合（BASICでCSAVEを実行し、F12で終了）
sigma pc8001.fs --record 'roms/tape/new.t88'
```

**SDカードの変更を残す場合**は、起動時に `--sd-output next.img` のように新しいファイル名を指定します。F11の「別名保存」はD88用です。SDカードは終了時に保存先を選べません。
[SDカードの使い方](docs/disk.md#sdカード)を参照してください。

[起動スクリプト](docs/boot-script.md#sdカードと拡張ramを指定する)では、SDローダーや拡張RAMも指定できます。

個人用の起動スクリプトはGit管理対象外の `roms/scripts/` に置きます。上の例では `roms/FORTH-SIGMA-EX.cmt` を使います。
[起動スクリプトの書き方](docs/boot-script.md) にBASICの自動実行とD88の交換例もあります。

オプションは [CLIの説明](docs/cli.md)、SAVESYSによる単独版とInno Setupの作成は
[ビルド手順](docs/build.md) を参照してください。Sigma 0.15.3で署名付きアプリの起動とインストーラー作成を確認済みです。
署名ビルドにはSigma 0.15.3以降が必要です。0.15.2には署名付きSAVESYSの読込に問題があり、
`-Sign` は非対応ランタイムを検出すると署名前に停止します。

F1〜F5 は PC-8001 のファンクションキー、Esc は PC-8001 の ESC として使います。
通常キー・修飾キー・記号・テンキーの対応は[キーマップ](docs/keyboard.md)を参照してください。
物理キー位置による固定割り当てで、完全なJIS配列対応ではありません。JISの`¥`・`ろ`は未割当です。
ゲームのテンキー操作には数字列ではなくテンキーを使用します。機種・BASICモードは起動引数で選び、
F10は選択中の構成をリセットします。F6/F7はPCGの操作で、SRのFM音源の有効・無効は切り替えません。
ホストの操作は次のとおりです。

| キー | 操作 |
|---|---|
| F6 | PCG の表示を切り替え |
| F7 | 単音・3音を切り替え |
| F8 | テープを巻き戻し |
| F9 | 一時停止・再開 |
| F10 | 本体と各装置をリセット |
| F11 | ディスク・テープ・[ゲームパッド](docs/keyboard.md#ゲームパッド)の設定画面を開く |
| F12 | 終了 |

テープ・ディスクを接続する Forth API は [テープ](docs/tape.md) と
[ディスク](docs/disk.md) の文書にあります。CLIで入力媒体とCMT/T88の録音先を指定できます。
**F11** を押すと本体と音声出力が一時停止します。ドライブ0・1またはテープの「挿入…」「交換…」からファイルを選択します。
ディスクはD88、テープはCMT・T88・WAVに対応します。テープは巻き戻しもできます。Esc、F11、または「閉じる」で戻ります。
ファイルの選択だけでは実行しません。必要に応じてディスクはF10でリセットし、テープはBASICの `CLOAD` などで読み込みます。

画面起動ではテープの高速読込が既定で有効です。加速中は音声が止まります。
通常速度で読み込むには、F11の「高速読込（読込中は消音）」をオフにするか、起動時に `--tape-realtime` を指定してください。

設定画面にはSigmaから起動できるTcl/Tk（`wish`）が必要です。PATHまたは環境変数 `SIGMA_WISH` で指定します。
起動できない場合は従来のキーボード式ディスクメニューを表示します。テープは起動時に `--tape` で指定できます。

D88の書き込みはメモリに保持します。保存するには対象ドライブの「別名保存…」を選びます。
未保存の変更がある場合は、画面起動での終了・交換・取り出し時に保存・破棄・キャンセルを確認します。
操作の詳細とヘッドレス実行の制限は[ディスクの説明](docs/disk.md)を参照してください。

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
mkIIには共通の`font.rom`と`roms/system/pc8001mk2/n80_2.rom`（32,768バイト）を使います。
`--rom-dir`は機種フォルダの親となる`roms/system`相当のディレクトリを指定します。

## コアの検証

PowerShell で実行します。Sigma のパスは環境に合わせて変更してください。
WAVの試験データ生成にはPythonを使います。エミュレーターの実行には不要です。

```powershell
sigma tests/cpu.fs
sigma tests/core.fs
.\scripts\test.ps1
# 実際のウィンドウ・PCM デバイスも確認する場合（180フレームで自動終了）
.\scripts\test.ps1 -Window
# native YM2203と、手元のBASICシステムディスクを使った機種別の媒体検証
.\scripts\test.ps1 -Window -NativeOpn -Media
# 利用者配置の選定2作品で起動・操作・PCMを検査する場合
.\scripts\test.ps1 -NativeOpn -Games
```

`-Media`は`-NativeOpn`と、[媒体検証](docs/mk2-sr-media-validation.md)に記載したROM・
BASICシステムディスクを必要とします。自作BASICの保存先は`.work`で、元の媒体を保持します。
`-Games`は[選定ソフト検証](docs/selected-games-validation.md)の私有媒体を必要とします。
機能試験と実OSキー入力の検査範囲は同文書に記録しています。

生成した配布フォルダーは `scripts/test-release.ps1` でソース・全文ライセンスと起動を検証できます。
手順と結果の区別は[ビルド手順](docs/build.md)と[配布統合の検証](docs/mk2-sr-distribution-validation.md)を参照してください。

## ライセンス

GPL-3.0-or-later。再利用した Z80 コアは MIT ライセンスです。
詳細は [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
