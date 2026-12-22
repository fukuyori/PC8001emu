# 機種別構成の基盤

tque #3370 / #3393〜#3396、2026-12-21。

## 指定方法と現在の範囲

CLIは `--model 8001|8001mk2|8001mk2sr` と `--mode n|n80|n80sr` を受け付ける。
指定順序は自由。モデルだけを指定すると、初代=n、mkII=n80、SR=n80srを選ぶ。
`--basic 101|102|110` は初代のROM版だけに適用する。

初代のN、mkIIのN/N80、SRのN/N80/N80SRを通常起動できる。
SRはYM2203/ymfm音源APIを有効にしたSigmaを必要とし、音源APIがない場合は起動前に拒否する。
拒否時は機種・モードの既存設定、媒体、PCMの状態を維持する。
mkIIの結果は [統合検証](mk2-validation.md)、SRは[音源と本体の統合](sr-audio-machine.md)を参照。
以下の工程1時点の試験件数と、音源を読み込まない本体単独試験の起動ガードは、通常アプリの対応範囲と区別する。

## 構成とROM

`src/model.fs` は本体種別とBASICモードを管理する。
`MODEL! ( model mode -- )` は組合せを検証してから設定を更新し、リセットや媒体操作をしない。
初代はN、mkIIはN/N80、SRはN/N80/N80SRを設定できる。

ROMローダーは共通の `--rom-dir` 以下の機種別フォルダを使い、サイズを厳密に検証する。
SRのCG領域はfont80srをoffset0、fonthiraを4096、既存font.romを6144へ配置する。
漢字ROMはこのローダーの対象に含めず、オプションの採否を対象工程で決める。
`MODEL-ROMS-LOAD` によるROM配置と、`POWER` による機種全体の起動を区別する。

`CHECK-MODEL-RUNNABLE` はPOWER/RESETの副作用より前に動く。
CLIの選択でも、起動拒否時には以前の機種・モードを戻す。

## メモリ・I/O・リセットの接続

| 接続点 | 役割 |
|---|---|
| MACHINE-IN / MACHINE-OUT | 本体側I/Oのデコード。初期値は従来の初代処理 |
| MACHINE-MEMORY-RESET | リセット時の本体メモリ処理 |
| MACHINE-MEMORY-MAP | 本体の全ページ表とメモリアクセスのフォールバックを構築 |
| MACHINE-RESET | 共通レジスター初期化後、周辺装置リセット前の本体固有処理 |
| AFTER-MEMORY-MAP | 通常のメモリ切替後に拡張RAMを再適用 |

通常のバンク切替には `REMAP-MACHINE` を使う。
本体マップを再構築した後、`EXPANSION-REBASE` が新しいマップを保存し、
拡張RAMの読書き設定を再適用する。CPU時刻、フレーム数、RAM内容をリセットしない。
保存するI/O書込みコールバックが拡張RAM自身のラッパーにならないようにしている。

## 検証入口

- `tests/model.fs`: ROMを必要としない構成・拒否時保持・リセット順・マップ切替の試験。
- `tests/model-rom.fs`: 利用者配置ROMの全領域比較とスタック検査。
- `tests/app.fs`: モデル・モード・引数順序・拒否後の設定保持を含むCLI試験。
- `scripts/test.ps1`: modelを常時実行し、必要な機種ROMがそろうとmodel-romも実行する。
  不足時は必要なファイル名を表示する。

Sigma 0.15.3でmodel 41、model-rom 10、app 89項目と既存全体試験が成功した。
実ウィンドウ180フレーム、181/181描画完了、PCM underrun 0、標本破棄0、
メニュー8/8描画完了を確認した。
EXP-ROM-TESTを有効にした拡張RAMの実ROM込み83項目も成功した。
全体ログは `.work/model-phase1-regression.log`。
Git反映とリモート一致の結果はtque #3396へ記録する。
