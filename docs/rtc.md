# 時計（uPD1990A/C）

`src/rtc.fs` は PC-8001 のシリアル時計を実装します。本体のポート `$10`～`$1F`、`$40`～`$4F` を通して、N-BASIC の `TIME$` と `DATE$` から読み書きできます。ホスト OS の時計は変更しません。

## 時刻と操作

電源投入時の `RTC-RESET` はホストの地方時を `TIME&DATE` で一度読み、時計を初期化します。その後は Z80 の 4 MHz の経過時間で進みます。エミュレーターを停止している間やホストの時計を変更した場合、RTC はホスト時刻に追従しません。

CPU の温リセットでは時計を初期化しません。uPD1990A/C には CPU のリセットを受ける端子がないため、ゲストが設定した日時、シフトレジスター、コマンド、分周位相を保持します。CPU 時刻を戻す前に `RTC-SYNC`、戻した後に `RTC-CPU-RESET` を呼び、外部のポートラッチと時刻の基準だけをリセットします。

試験用に、次の語で決まった日時を設定できます。曜日は日曜 `0`～土曜 `6` です。

```forth
ALSO Z80 ALSO PC8001
50 34 12 14 12 1 RTC-SET  \ 12月14日(月) 12:34:50
```

| 語 | スタック | 内容 |
|---|---|---|
| `RTC-RESET` | `( -- )` | ホストの地方時で初期化し、ピンとシフトレジスターをリセットする |
| `RTC-CPU-RESET` | `( -- )` | CPU リセット後に時刻の基準と外部ポートラッチをリセットする。時計・分周位相は保持する |
| `RTC-SET` | `( sec min hour day month weekday -- )` | 試験用に日時と分周位相を設定する。不正な値では `-4612` |
| `RTC-SYNC` | `( -- )` | 最後のアクセスから経過した CPU 時間を時計に反映する |
| `RTC-TP?` | `( -- bit )` | タイミング出力 TP を読む。PC-8001 本体の入力ポートには接続していない |

RTC への全アクセスで `RTC-SYNC` を実行します。別途フレームごとに呼び出す必要はありません。`RTC-RESET` は電源投入用で、CPU の温リセットには使いません。

## ハードウェア動作

- 40 ビットの下位から秒・分・時・日が各 8 ビットの BCD、曜日が 4 ビット、月が 4 ビットです。月は 1～12 の二進数です。
- 年は RTC にありません。2 月は自動では 28 日までで、うるう年を自動判定しません。ホストから 2 月29日を設定することはできます。N-BASIC の `DATE$` に表示する年は RTC のシリアルデータには含まれません。
- ポート `$10` のビット 0～2 がコマンド、ビット 3 が DATA IN です。ポート `$40` のビット 1 が STB、ビット 2 が CLK で、入力のビット 4 に DATA OUT が出ます。
- STB の立ち上がりでコマンドを取り込み、SHIFT 中は CLK の立ち上がりで 1 ビットずつ右にシフトします。DATA IN はビット39に入ります。
- REGISTER HOLD、SHIFT、TIME SET & COUNTER HOLD、TIME READ と、64/256/2048 Hz の TP 指定に対応します。TIME SET は時計を止め、HOLD・SHIFT・TIME READ で再開します。設定解除時には 32 Hz の下位分周位相を残します。
- REGISTER HOLD の DATA OUT は 1 Hz、通常の TIME READ 中は 0.5 Hz です。TIME READ のスナップショットは SHIFT に切り替えても保持し、時計本体は進み続けます。

工場試験用 TEST コマンドは MAME の uPD1990A 実装を参照して、1024 Hz の二進カウンター更新と関連 TP 動作を実装しています。この TEST 動作は実機とは比較していません。アナログ発振精度、STB ラッチのマイクロ秒単位の遅延、電源断中の電池保持は再現していません。

## 試験

PowerShell から実行します。

```powershell
& D:\home\source\zig\forthz\dist\release\bin\sigma.exe tests/rtc.fs
```

ポート経由の40ビット読書き、STB/CLK のエッジ、時計保持と再開、分周位相、日付・月・曜日の繰り上がり、出力周波数を待機なしで確認します。利用者の ROM がある場合は、さらに N-BASIC の `TIME$` / `DATE$` をキーマトリクス経由で読み書きする試験を実行します。

2026-12-14 に単体試験52項目、実ROMの追加試験を含む59項目が合格しました。CPU リセット前に1.5秒進め、リセット後の残り0.5秒で次の秒に進むことも確認しています。N-BASIC v1.10 の `PRINT TIME$` と `PRINT DATE$` の読み出し、`TIME$="01:02:03"` と `DATE$="26/04/30"` の書き込みを実際のキーマトリクス・ROM・I/Oポート経由で確認しています。ROM と BASIC の処理は置き換えていません。

## 参照資料

- [PC8001 Schematics](https://www.oguchi-rd.com/PC8001/PC8001%20Schematics.pdf)、4ページ：uPD1990C と本体のポート配線。
- [NEC/Renesas uPD4990A User's Manual](https://www.renesas.com/en/document/mat/serial-io-real-time-clock-ic-upd4990a-users-manual)、並列モードと uPD1990A との差分。uPD4990A の年・うるう年・シリアルコマンド機能は今回の実装には含めません。
- [MAME upd1990a.cpp](https://github.com/mamedev/mame/blob/master/src/devices/machine/upd1990a.cpp)、BSD-3-Clause、Curt Coder / hap：エッジ、分周位相と TEST の動作を照合。
- [PC8001FabGL pd1990.cpp](https://github.com/basara767676/PC8001FabGL/blob/8e3c59d81474a459cf4573953ab09503b1a5eae2/src/pd1990.cpp)、GPL-3.0-or-later、Copyright (C) 2022 Basara767676：PC-8001 の接続とデータ配置を参照。STB/CLK の判定はこの実装の立ち下がりではなく、NEC の資料と MAME に合わせた立ち上がりです。

新規の Forth 実装と試験は GPL-3.0-or-later です。
