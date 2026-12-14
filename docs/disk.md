# PC-80S31 / D88

`src/disk.fs` は本体と独立した Z80、8255 の接続、uPD765 のコマンド処理を Forth で実装します。`src/machine.fs` の後に読み込みます。ディスク装置側の CPU に本体と別のレジスター・メモリ・命令表を割り当て、ROM の代わりにホスト側でディスク通信を処理する方法は使っていません。

## ROM と接続

装置側 ROM は **2,048 バイト**のファイルを利用者が用意します。本体の N-BASIC ROM とは別です。ROM ファイルをソースや配布物に含めません。

```forth
INCLUDE src/machine.fs
INCLUDE src/disk.fs
ALSO PC8001
S" roms/system/disk.rom" DISK-START
S" roms/disks/work.d88" 0 D88-MOUNT
```

本体からは `$FC`～`$FF` の 8255 を接続します。ポート A と相手側 B、C の上位と相手側 C の下位を接続しています。モード 0 と BSR を扱います。モード 1/2 はエラー `-4621` にします。

装置内のメモリは `$0000`～`$07FF` が ROM、`$4000`～`$7FFF` が RAM です。ほかの番地の読み出しは `$FF`、ROM と未割り当て領域への書き込みは無視します。サブ CPU は本体と同じ 4 MHz の累積 T ステートに追随します。本体の `SLICE` から呼び出し、最大 256 T ステート程度で交互に実行します。

| 語 | スタック | 内容 |
|---|---|---|
| `DISK-START` | `( name len -- )` | ROM のサイズを確認してロードし、装置をリセット・接続する |
| `DISK-RESET` | `( -- )` | CPU、PPI、FDC をリセットする。挿入中のメディアは保持する |
| `DISK-OFF` | `( -- )` | 装置を切り離す |
| `DISK-RUN` | `( cycle -- )` | 指定する本体の累積 T ステートまでサブ CPU を実行する |
| `DISK-HOST@` / `DISK-HOST!` | `( port -- byte )` / `( byte port -- )` | 本体側の PPI。切断中の読み出しは `$FF` |
| `SUB-PC` / `SUB-CYCLES` | `( -- value )` | サブ CPU の状態を調べる |
| `SUB-READ` / `SUB-WRITE` | `( address -- byte )` / `( byte address -- )` | サブ CPU のメモリマップを介したアクセス |

本体をリセットするときは装置側も `DISK-RESET` してください。`DISK-CONNECTED` は装置の接続有無を本体のステータスポートに伝えます。

## D88 と書き込み

2D の D88 を2台のドライブ（番号 `0` と `1`）に挿入できます。ファイルは最大16 MiB、1ファイルにつき1枚のイメージを受け付けます。ヘッダー、ディスクサイズ、164個のトラックオフセット、各セクターのヘッダーとデータ範囲を検査し、範囲外アクセスにつながるファイルは拒否します。2DD/2HD は `-4624`、壊れた構造は `-4623` です。

`D88-MOUNT` はメモリに作業用コピーを読み込みます。ゲストが書き込んでも、元のファイルは自動で変更しません。保存するときに `D88-SAVE` でパスを指定します。マウント時の書込可否は D88 ヘッダーの書込保護に従います。`D88-WRITABLE!` で追加の書込禁止を設定できますが、ヘッダーの書込保護を解除することはできません。

```forth
FALSE 0 D88-WRITABLE!                 \ ドライブ0を書込禁止にする
S" roms/disks/work-result.d88" 0 D88-SAVE
0 D88-EJECT                           \ 作業用コピーを解放する。自動保存はしない
```

| 語 | スタック | 内容 |
|---|---|---|
| `D88-MOUNT` | `( name len drive -- )` | 検査後に挿入する。失敗した場合、元のマウントを保持する |
| `D88-SAVE` | `( name len drive -- )` | 作業用コピーを明示したパスに保存する |
| `D88-EJECT` | `( drive -- )` | メモリを解放して取り出す |
| `D88-WRITABLE!` | `( flag drive -- )` | 作業用コピーの書込可否を設定する |
| `DRIVE-DIRTY` | `( -- address )` | 2セル。各ドライブの未保存変更フラグ |

保存先に既存ファイルを指定した場合、そのファイルを置き換えます。

## FDC の対応範囲

Read Data、Read Deleted Data、Read Track、Write Data、Write Deleted Data、Read ID、Specify、Sense Drive Status、Recalibrate、Sense Interrupt Status、Seek、Format Track、Scan Equal / Low or Equal / High or Equal を処理します。MT による両面転送、SK による削除セクターの読み飛ばし、削除マークの不一致、D88 の代表的な CRC / アドレスマーク異常を結果ステータスに反映します。端子 TC は装置側 `$F8` の読み出しで転送終了にします。

Read Track は D88 に並ぶ物理的な順序で、先頭から指定セクター数までデータフィールドを返します。Scan は各バイトを比較し、STP（1 または 2）と MT に従って探索を進め、ST2 の SH / SN を設定します。比較はディスク側の値を基準とする NEC / Intel 資料の定義に従います。実チップの Scan の不具合まで一致することは確認していません。

Format Track はセクター数とデータ長が変わる場合や、未作成のトラックも扱います。D88 を別の領域に再構築し、他のトラックのバイト列とディスクのメタデータを保ち、オフセット・サイズを書き換えて構造を再検査してから交換します。失敗した場合、以前の作業用コピーを保持します。データ長は Format コマンドの N、各 ID はホストから渡された CHRN を使用します。

FDC の時刻は装置側 Z80 の累積 T ステートを基準にします。8 MHz の FDC、4 MHz の CPU、300 rpm、MFM 250 kbit/s の構成を用います。MFM のバイト間隔は128 Tステート（32 µs）、FM は256 Tステートです。転送待ちの間は RQM を下げ、非 DMA モードではバイトごとに IRQ を出します。未処理のまま次のバイト時刻に達すると Overrun で終了します。データを処理すると同じ I/O 命令内で IRQ を解除します。

Specify の SRT に従って1～16 ms単位でヘッドを1トラックずつ動かし、ドライブ別の Busy と完了割り込みを扱います。2台を同時にシークできます。HLT によるヘッドロード待ち、HUT によるコマンド間のヘッド保持と解除、読み書き後の CRC 待ちも入れています。HLT の0設定は参照実装に合わせ待ち0として扱いますが、この設定での実機挙動は未確認です。TC がないまま EOT に到達した転送は ST1 の EN で終了し、CRC 待ち中に TC を受けた場合は正常終了します。装置側 `$F8` への書き込みのビット0・1でモーターを制御します。停止中の転送要求は Not Ready、転送中の取り出しやイメージ交換は Ready の変化として終了します。ID が見つからない場合や記録密度が一致しない場合は2回転の探索待ち後にエラーを返します。

**角度のモデルに関する仮定**：D88 は実際のセクター角度や磁束データを持たないため、トラック内のヘッダーを等角度に並べ、回転待ちを計算しています。実機の配置を測定した値ではありません。また、765 内部の全マイクロコード所要時間、ヘッドの物理的な整定・加減速は再現していません。

2種類の実装置 ROM で初期化と本体の N-BASIC `Ok` への復帰を確認しました。[実 ROM の検証記録](disk-rom.md)を参照してください。実 ROM による D88 の読み書きと Disk BASIC の起動は **未検証**です。CPU/PPI 接続の試験と FDC 単体試験が通っても、Disk BASIC が起動できることを意味しません。

## 検証

```powershell
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/disk.fs
```

自己作成の Z80 プログラムと D88 を使います。実機 ROM や他者のゲームを試験データに含めません。CPU の OUT と HALT、PPI 配線と BSR、ROM/RAM の保護、画像の境界検査、読み書きと明示保存、元ファイルの維持、書込保護、未挿入、Seek/Recalibrate/Sense/Read ID、既存領域のフォーマット、削除マークと CRC、データスタックの釣り合いを検査します。

2026-12-14、Sigma 0.15.2 の Windows リリース実行ファイルで **1,346項目、失敗0**を確認しました。結合試験では、本体 CPU と装置 CPU がそれぞれ命令を実行して PPI 経由で往復通信すること、装置 CPU が RQM をポーリングして2セクターと結果ステータスを RAM に取り込むこと、IM 1 の割り込み処理で8バイトを読み TC を発行することを確認しました。Read Track の物理順序、Scan の一致・大小・STP/MT 探索、可変サイズのトラック再構築と失敗時のデータ維持も検査しています。時刻の境界、Overrun、FM/MFM、DMA/非 DMA、HLT/HUT、モーター、2台の並行シーク、探索時間切れ、転送中のメディア交換も検査します。自作プログラムによる試験であり、PC-80S31 の実 ROM での起動結果ではありません。

## 参照元とライセンス

- [PC8001FabGL](https://github.com/basara767676/PC8001FabGL/tree/8e3c59d81474a459cf4573953ab09503b1a5eae2/src) の `pc80s31.cpp`、`i8255.cpp`、`pd765c.cpp`、`d88.cpp`。Copyright (C) 2022 Basara767676、GPL-3.0-or-later。装置の配線、ポート、D88 のレイアウトを調べ、Forth に実装しました。このファイル群の利用条件に合わせ、本実装を GPL-3.0-or-later とします。
- [Forth Sigma](https://github.com/fukuyori/ForthSigma) の Z80 とメモリバス。ローカル参照元は `D:\home\source\zig\forthz`、コミット `275b87a093d45bf54ea132588363ce8d55e8ec83`。MIT ライセンスを `vendor/sigma/LICENSE` に保持します。
- [NEC uPD765A / uPD765B データシート](https://hxc2001.com/download/datasheet/floppy/thirdparty/FDC/NEC/UPD765_Datasheet_OCRed.pdf) と [Intel 8272 の資料](https://www.cpctech.cpcwiki.de/docs/i8272/8272sp.htm)。コマンドとステータスの意味を確認しました。
- [MAME の PC-80S31 実装](https://github.com/mamedev/mame/blob/master/src/devices/bus/nec_fdd/pc80s31k.cpp)。8 MHz / 4 MHz の構成、回転数300 rpm、データレート250 kbit/s、モーターポートを確認しました。クロック構成は参照実装にも確認待ちの注記があるため、実機測定済みの値としては扱いません。
- [NEC uPD765 の機能説明](https://datasheets.pl/elementy_czynne/IC/UPD/UPD765-2.pdf)。Specify のタイマー、Scan と TC の動作を確認しました。
