# メモリアクセスの WAIT

`src/wait.fs` は初代 PC-8001 のメモリアクセスに待ち時間を加えるモジュールです。現時点では、**CSCP の初代 PC-8001 実装と同じ待ち時間モデル**を採用しています。実機の WAIT 回路をクロック端まで再現したものとしては検証していません。

| CPUのバス動作 | 追加するTステート |
|---|---:|
| M1命令フェッチ | 1 |
| メモリのデータ読み込み | 1 |
| メモリへの書き込み | 0 |
| メモリを使わない内部サイクル | 0 |
| I/O読み書き | 0 |

この表はアドレス範囲によらず適用します。例えば、`LD A,n` は通常の7Tにフェッチと即値の2回分を加えて9T、`LD (nn),HL` は通常の16Tにフェッチとアドレス即値2バイトの3回分を加えて19Tになります。HALT中の繰り返しM1にも1Tを加えます。

DMAによるバスの占有時間は、このメモリWAITとは別の処理です。

## 根拠と未解決の点

[CSCP `src/vm/pc8801/pc88.cpp`](https://github.com/SHARPENTIERS/Common-Source-Code-Project/blob/ece87fb8fafa3892a7328d536636464b28439764/src/vm/pc8801/pc88.cpp) の初代PC-8001用設定では `mem_wait_on=true` になり、`get_main_wait(true)` が4MHzの読み込みに1Tを加えます。`fetch_op` は `read_data8w` を通るため、命令フェッチにも同じ1Tが含まれます。書き込みには加えません。`get_m1_wait` だけを読むとフェッチ待ち時間を見落とすため、読み込みの呼び出し経路まで確認しています。

[PC-8001 回路図の第4ページ](https://www.oguchi-rd.com/PC8001/PC8001%20Schematics.pdf#page=4) には、M1・A15・読み込み信号とIC51、IC35、IC43による1WAIT生成回路があります。※仮説です：この回路からは「命令フェッチは全域、データ読み込みは8000h未満のみ1WAIT」である可能性が読み取れます。ただし信号線の交差箇所とWAITのサンプリング位相を、この資料だけで確定できていません。

[MiSTer PC-8001 の検討記録](https://github.com/MiSTer-devel/PC-8001_MiSTer/blob/main/TODO.md) にも同じ相違が記録されており、同実装ではCSCP互換の待ち時間を維持しています。複数の実装が同じモデルを採用していることと、そのモデルが実機で実証されたことは分けて扱います。実機の計測、または鮮明な回路図と信号タイミングの追跡は残作業です。

CSCPの配布条件は [README](https://github.com/SHARPENTIERS/Common-Source-Code-Project/blob/ece87fb8fafa3892a7328d536636464b28439764/readme.txt) と `license/COPYING.txt` でGPLv2と確認しました。このプロジェクトにはCSCPのソースコードをコピー・翻訳して取り込んでいません。上表の動作を確認したうえで、待ち時間ポリシーは独立した短いForthコードとして実装しています。

## CPUコアの拡張

元のForth SigmaのMITライセンスを維持して `vendor/sigma/cpu.fs` に次の局所変更を加えています。

- `MEMORY-WAIT-XT ( address kind -- additional-T-states )` を追加。kindは0がM1、1がデータ読み込み、2がデータ書き込みです。戻り値は0以上とします。
- `OPCODE`、`RD`、`WR` の実際のメモリバス動作の直前に呼びます。
- HALTの繰り返しM1でも呼びます。データ読み込みの副作用は新たに発生させません。HALT中にメモリマップI/Oを読む副作用がない点は、元のコアと同じです。
- `PORTS-RESET` はフックを待ち時間0に戻します。フックが既定の0でページ競合もないHALTでは、元の一括実行経路を維持します。
- 内部の `IDLE` とI/Oサイクルには呼びません。既存の `CONTEND-XT` と併存しますが、内部サイクルにも呼ばれる `CONTEND-XT` をメモリWAITの代用にはしていません。

PC-80S31用の独立CPUにも同じコアを使いますが、そのWAITは既定の0のままです。本体のポリシーがディスク側に混入しないことを試験しています。

## 組み込み

`src/machine.fs` の後に `src/wait.fs` を読み込みます。以下は `PC8001` 語彙です。

| 語 | 用途 |
|---|---|
| `WAIT-RESET` | 本体のCPUに待ち時間フックを接続する。`RESET-MACHINE` の後に呼ぶ |
| `WAIT-ENABLE` | 真が既定。偽にすると本体ポリシーの追加WAITを0にする。診断用 |

モジュールを読み込む時点でも、本体への接続を1回行います。CPUのリセット後は `WAIT-RESET` が必要です。`WAIT-ENABLE` の切り替えは、機種のDIPスイッチを再現したものではありません。

## 検証

PowerShellからリポジトリのルートで実行します。

```powershell
$sigma = 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe'
& $sigma tests/cpu.fs
& $sigma tests/wait.fs
# 実機ROMをroms/systemに用意した場合の追加試験
& $sigma -e 'CREATE WAIT-ROM-TEST INCLUDE tests/wait.fs'
```

既存CPU試験は61項目に合格し、既定の待ち時間0での動作を維持しています。WAIT専用試験では、フェッチ・データ読み書き・内部サイクル・I/Oの区別、プレフィックス、HALT、フックに渡すアドレス、リセット、本体とディスクCPUの分離を検査します。ROMを使う追加試験では、N-BASICの起動画面、Ok、キー入力からの`PRINT 2+3`の結果を確認します。
