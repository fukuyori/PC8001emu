# 初代の基準試験と性能測定

2026-12-21、tque #3383。PowerShellからリポジトリ内のSigma 0.15.3で実行した。
新しいパッケージは作成していない。

```powershell
$sigmaPath = '.\build\installer-585fab14064d4a7883c4817ebe3f522b\release\sigma.exe'
& $sigmaPath --version
.\scripts\test.ps1 -SigmaPath $sigmaPath -Window
& $sigmaPath scripts/benchmark.fs
```

## 回帰試験

全体試験と実ウィンドウ試験は終了コード0で成功した。
CPU 74、core 19、video 34、keyboard 11、sound 70、tape 56、tape-rom 11、
WAV 602、wav-rom 8、expansion 71、disk 1346、disk-menu 63、wait 43、
RTC基本52/実ROM込み59、DMA 90、host 25、integration 20、app 59、disk-rom 17。

実ウィンドウは180ゲストフレーム、181/181描画完了、PCM underrun 0、標本破棄0。
ディスクメニューは2ゲストフレーム、8/8描画完了でスモーク試験に成功した。
ログは `.work/mk2-sr-baseline-0153.log`。

## 区間別の性能

`scripts/benchmark.fs` は、各回とも実ROM起動後120フレームを準備に使い、
続く300フレームのFRAMEとRENDERをUTIMEで計測する。
音声同期はFRAMEの内数として計測し、生成した標本は都度消費する。
ウィンドウ・実音声出力・ペース制御を含まない。

| 回 | FRAME (μs) | RENDER (μs) | 音源同期、FRAMEの内数 (μs) | 音声標本 | 破棄 |
|---|---:|---:|---:|---:|---:|
| 1 | 1,050,575 | 956,346 | 222,589 | 234,288 | 0 |
| 2 | 1,073,737 | 973,964 | 226,600 | 234,288 | 0 |
| 3 | 1,059,523 | 970,238 | 224,524 | 234,288 | 0 |
| 中央値 | 1,059,523 | 970,238 | 224,524 | 234,288 | 0 |

300フレームの公称ゲスト時間は4,881,000 μs。
FRAME+RENDERの合計時間は3回ともゲスト時間を下回った。
各FRAMEにはCPU以外にDMA・WAIT・音源等を含み、計時処理自体の時間も含む。
CPU単独のプロファイルとは解釈しない。

各回の終了時に音声とCPUの時刻一致、標本破棄0、Forthスタックの釣り合いを検査した。
ログは `.work/mk2-sr-performance-baseline.log`。
この基準は初代のBASIC画面の結果であり、SRのグラフィックやFM音源の性能判断には
対象機能を実装した時点で同じ方法による追加測定を使う。
