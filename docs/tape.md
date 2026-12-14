# テープ

`src/tape.fs` は Forth Sigma で実行する PC-8001 のテープ装置と 8251 のバイト入出力です。CMT と T88 を読み書きします。`src/all.fs` には [WAV入力](wav.md) も含まれています。

## 接続と操作

本体を読み込んでから `src/tape.fs` を読み込み、`Z80`、`PC8001` の語彙を検索順序に追加します。パスはリポジトリのルートから指定します。

```forth
INCLUDE src/machine.fs
INCLUDE src/tape.fs
ALSO Z80 ALSO PC8001
POWER TAPE-RESET
S" roms/example.cmt" TAPE-LOAD
```

| 語 | スタック | 操作 |
|---|---|---|
| `TAPE-LOAD` | `( a n -- )` | CMT/T88をマウントして巻き戻す。WAVモジュール読込時はWAVも受け付ける。不正なファイルでは現在のマウントを保持する |
| `TAPE-RECORD` | `( a n -- )` | 指定ファイルに録音を開始する。既存ファイルは置き換える。末尾が `.t88` なら T88（大文字小文字を区別しない）、`.wav` は入力専用なので拒否し、それ以外は CMT |
| `TAPE-CLOSE` | `( -- )` | 録音を終了しファイルを閉じる。T88 の終了タグも書く |
| `TAPE-REWIND` | `( -- )` | マウント済みイメージを巻き戻し、受信待ちのバイトを消す |
| `TAPE-PAUSE` / `TAPE-PLAY` | `( -- )` | 再生を一時停止／再開する。停止中は仮想テープ位置が進まない |
| `TAPE-EJECT` | `( -- )` | 再生イメージを外す。録音終了には別途 `TAPE-CLOSE` が必要 |
| `TAPE-RESET` | `( -- )` | USART の状態を初期化する。マウントとテープ位置は保持する |
| `TAPE-CMT-BAUD` | `( -- address )` | CMT/WAVの再生速度。読み込み前に `600`（初期値）または `1200` を設定する |

録音例です。BASIC から `CSAVE` を実行し、終了してから `TAPE-CLOSE` を呼びます。読み込み時には BASIC の `CLOAD` またはモニターのロード操作を使います。ROM の処理は置き換えません。

```forth
S" roms/recording.t88" TAPE-RECORD
\ BASIC 側で CSAVE を実行する
TAPE-CLOSE
```

## 時刻と実装範囲

- CPU の 4 MHz の時刻に合わせてバイトを送受信します。例えば 600 baud・8N2 は 11 ビットなので、1 バイトに 73,333 T ステートかかります。各区間の整数化による 1 T ステート未満の端数は切り捨てます。
- ポート `$30` のモーター、600/1200 baud、CMT/RS-232 選択と、ポート `$20`/`$21` のデータ・モード・コマンドに従います。モーター停止中はテープ位置が進みません。
- T88 のバージョン、ブランク、マーク、スペース、データ、終了タグを認識し、時刻とデータ種別を使います。未知のタグは範囲を検査して飛ばします。マーク／スペース領域の開始・終了はポート `$40` の CDIN に反映します。
- CMT には時刻やモードがないため、8N2 と読み込み時に指定した速度を使い、先頭に 1 秒のマークを補います。個別のレコード間の無音・キャリア長は復元できません。
- T88 録音は USART が送信を受け付けたバイトを 1 バイトずつのデータタグにし、送信間のキャリアを記録します。アナログ波形やノイズは保存しません。
- 受信許可、受信準備、読み取り時の準備フラグ解除、受信オーバーラン、エラー解除、送信時間を実装しています。送信は 1 バイト分のバッファーで、独立した送信保持レジスターはありません。ビット単位のパリティ／フレーミング誤り、外部 RS-232 接続、同期通信の動作は未実装です。
- 読み込み・録音ファイルは最大 2 MiB、T88 の時刻は 90 分までです。途中で切れたタグ、データ数の不一致、不正なモード、逆順・重複する時間領域、過大な時刻を拒否します。

## 確認

PowerShell から次を実行します。`.work` には試験で生成したファイルだけを置きます。

```powershell
New-Item -ItemType Directory -Force .work | Out-Null
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/tape.fs
# 利用者の ROM が roms/system にある場合
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/tape-rom.fs
```

UART のモード初期化、600/1200 baud の受信・送信時刻、オーバーランと解除、モーター停止、一時停止、巻き戻し、CMT/T88 の録音往復、T88 のマーク／データ領域の時刻、破損イメージの拒否を試験します。2026-12-14 に `tests/tape.fs` の 54 項目が合格しました。

同日、N-BASIC v1.10 を使い、実際のキーマトリクス経由で入力したプログラムを ROM の `CSAVE "TEST"` で保存し、`NEW`、`CLOAD "TEST"`、`LIST`、`RUN` の順に操作して復元と実行を確認しました。CMT と T88 の両方で `Found:TEST` とプログラムの実行結果を確認しています。`tests/tape-rom.fs` は、入力文字列にない計算結果 `24690` を画面 RAM から検出する自動試験です。実機由来の市販ソフトや WAV は試験していません。

## 参照

- [Manuke: T88 テープイメージファイルフォーマット Ver. 1.0](https://quagma.sakura.ne.jp/manuke/t88format.html)
- [MAME: pc88_t88.cpp](https://github.com/mamedev/mame/blob/master/src/lib/formats/pc88_t88.cpp)（BSD-3-Clause、Fabio Priuli）。T88 のデータ種別とシリアルフレームの確認に使用。
- [PC8001FabGL: dr320.cpp](https://github.com/basara767676/PC8001FabGL/blob/8e3c59d81474a459cf4573953ab09503b1a5eae2/src/dr320.cpp)（GPL-3.0-or-later、Copyright (C) 2022 Basara767676）。ポート制御・USART 接続の参考。

`src/tape.fs` とテープの試験は GPL-3.0-or-later です。
# 追加の境界検証（2026-12-14）

Claude Code の読み取り専用レビュー後、録音中のモーター停止・再開でもデータタグの開始時刻を
前のフレームの終端以降に保つよう修正しました。容量上限では末尾の任意ギャップを省略して
終端タグを必ず残します。2 MiB のファイルを使う試験で再読込を確認しています。
読み込みは先に構造・時刻・イベント数を検証し、イベント領域を必要数だけ確保します。
基本試験は56項目、実ROM試験は11項目です。
