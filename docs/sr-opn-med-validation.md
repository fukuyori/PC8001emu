# MED版の受入再検証

後続のWindows終了時末尾修正も、更新済みruntimeで確認した。
排出後の追加待機なしで5秒全量の左右一致を3回確認。[末尾排出の確認](audio-tail-validation.md)を参照。
以下はMEDと80ms先渡しを受け入れた時点の記録。

2026-12-22、tque #3474 / #3475。Windows x64で、利用者が更新したPATH上のSigmaだけを使用した。

## runtimeと時刻照合

実行体は`C:\Program Files\FORTH Sigma\sigma.exe`、版表示は0.15.7。
SHA256は`E0BF80DD3042890724BCCF972483DEF9750F231F0D03A97939FD226704F0BAB1`で、
検証開始・終了とも一致した。同じ0.15.7でも以前のMIN版とは区別する。

Sigmaソースの参照対象はMED変更`981d06a`、Windows音声出力変更`74abc78`。
実行体のビルド元コミットをメタデータで証明したのではなく、ハッシュと動作で識別する。
Sigmaのビルドやインストール変更、接続層での期限補正は行っていない。

```powershell
sigma -e 'TRUE CONSTANT REQUIRE-TIMER-MATCH INCLUDE tests/sr-opn-timer-phase.fs'
```

| 検査 | 結果 |
|---|---|
| 開始tick0〜1152 × prescaler6/3/2 | 全3459条件一致、周期不一致0 |
| prescaler3最小再現 | deadline146872、tick146928のstatus2 |
| 既存厳密比較 | 112比較すべて一致 |
| 自作Z80のCPU影響試験 | prescaler3/6/2すべてでForth/nativeの出力全文一致 |

CPU影響試験のprescaler3では、両版とも始動532、期限146872、ISR保存HL9146、
tick146928のstatus保存2となった。以前の192条件・最大135μsの差は今回の全条件で解消した。
これはPC8001emuのForthアダプターそのものとの照合で、Sigma側の式比較を流用した値ではない。

`tests/sr-opn-native.fs`にprescaler3の期限/status/IRQ/次周期を固定する4項目を追加した。
`tests/sr-opn-timer-phase.fs`には任意の`REQUIRE-TIMER-MATCH`を追加し、
MED受入時は不一致が1件でもあれば失敗させる。従来の差を記録する診断モードも残す。

## 機能回帰と新たに見つかった起動時不足

`scripts/test.ps1 -Window -NativeOpn`で、CPU・メモリ・媒体・ROM・CLIと音源の回帰は成功した。
音源機能58、FIFO/イベント再開4823、境界30、厳密112、QUIT7、保存画像8項目が成功。
Forth機能66、音源同値4922、画素マスク6732比較も成功した。

ただし、この最初の実行では、初代とmkIIの実ウィンドウで起動直後のunderrunを各1回記録した。
独立OPNを実PCMへ送る180frame試験でもunderrun1を再現し、試験は失敗した。
underrunを検査しない既存ウィンドウ試験の終了0だけで、音声の合格とは扱わない。
原記録は`.work/sr-opn-native-regression-med.log`と`.work/sr-opn-native-stream-med-repro.log`に保持する。

### 先入れ・キュー目標の調整

アプリの`HOST-PCM-GOAL`は2400frame（50ms）だった。
SigmaのWindows出力は、8個×10ms分をまとめて渡して開始する80ms先渡しへ変わっている。
検証用コピーで目標だけを4800frame（100ms）にすると、同じ180frame試験の3回すべてで
140572標本・underrun0・標本破棄0・描画待機成功となった。

この結果を受け`src/host.fs`の目標を4800へ調整した。
音量、ゲストの時計、音源レジスター、PCMの標本数やゲインは変えていない。
**アプリ側のキュー目標は50ms分増える。** Sigma側の装置先渡しも40→80msへ変わっているため、
旧版と同じ出力遅延ではない。実際のA/V遅延は今回測定していない。

調整後、変更の影響範囲を再実行した結果:

| 検査 | 結果 |
|---|---|
| host | 25項目成功 |
| 初代・mkII実ウィンドウ | 各181/181描画、underrun0、標本破棄0 |
| 独立OPN実PCM出力 | 180frame/140572標本、underrun0、標本破棄0、描画待機成功 |
| ディスクメニュー | 63項目成功、実ウィンドウ8/8描画 |
| app | 90項目成功 |

全体一括試験はキュー調整前の実行であり、調整後は上記の影響範囲を再検証した。
CPU・媒体等の未変更箇所の成功記録は取り直していない。

## MEDの性能

他のSigma処理と重ねず、従来と同じ音源単独・既存mkII込み試験を実行した。

| 条件 | 3回の時間μs | ゲスト時間μs |
|---|---|---:|
| 音源単独1秒 | 24837 / 24581 / 24639 | 1000000 |
| mkII＋文字＋音源300frame | 2188765 / 2180800 / 2203111 | 4881001 |
| mkII＋文字・グラフィック＋音源300frame | 2594568 / 2606869 / 2602231 | 4881001 |

全回234288標本、OPN/従来音源の標本破棄0、PCMバイト和62848385で一致。
前倒し性能条件はMEDでも通過した。上記はウィンドウ転送・装置出力・ペース制御を含まない。
キュー調整で変わる`src/host.fs`を読み込まない試験なので、調整後の性能取り直しは行っていない。
CPU動作周波数の継続ログも採取していない。

## PCM・ROMと実出力

YM2608の独立リズムROM試験56項目は成功した。ROMは利用者配置のまま変更せずGit除外を維持した。
Forth/Sigma各144000frameとリズム72000frameの比較再生は、全3本underrun0。
比較PCM/WAVをMEDで再生成し、旧MIN版は`.work/opn4-native-before-med.*`へ残した。

| 区間 | Forth RMS | MED RMS | 差分RMS | 不一致frame | 飽和標本 |
|---|---:|---:|---:|---:|---:|
| FM | 312.666 | 312.666 | 0 | 0 | 0 |
| SSG | 339.669 | 337.250 | 39.543 | 28488 | 0 |
| 混合 | 461.012 | 459.176 | 39.543 | 28488 | 0 |

客観値は音質の聴取評価に代用しない。MEDの3秒PCM SHA256は
`e7afb647af9f32f722d123cd050c5ea087e114544a47dbd464391ffc1e60fe8a`。

### WASAPIループバックによる出力捕捉

underrun0だけでは装置出力後の無音区間を否定できないため、既定render endpointをWASAPI loopbackで捕捉した。
マイク録音や物理スピーカーの聴取ではない。システム音量・mute・既定デバイスを変更するAPIは使っていない。
追加ライブラリーをインストールせず、私有のPython/ctypes診断でWindows COM APIを呼び出した。
シグネチャは[IAudioClient](https://github.com/naudio/NAudio/blob/master/NAudio.Wasapi/CoreAudioApi/Interfaces/IAudioClient.cs)、
[IAudioCaptureClient](https://github.com/naudio/NAudio/blob/master/NAudio.Wasapi/CoreAudioApi/Interfaces/IAudioCaptureClient.cs)の宣言で照合した。

100msの先入れ後に、振幅±32の非ゼロ試験信号を5秒（240000frame）送った。
先頭64標本に既知の符号マーカーを入れ、その位置から240000frameを比較した。
捕捉は48kHz/2ch/float32。マーカー前の起動過渡・先入れ無音は信号区間へ混ぜない。

| 検査 | 結果（1実行、5秒区間） |
|---|---|
| 送信 | 先入れ含む244800frameを全量受理、underrun0 |
| 途中の0値区間 | 左右とも0標本 |
| 入力int16をfloat32へ変換した期待値との差 | 左右各240000frameすべて一致、残差RMS0 |
| パケット位置の欠落 | 信号区間内0 |
| discontinuity / timestamp errorフラグ | 信号区間内0 |

SILENTフラグの付いた実在パケットだけを0として扱い、未観測時間を架空の無音で埋めていない。
これは当環境のこの実行での確認であり、長時間・高負荷・全デバイス・物理出力や終了経路すべての保証ではない。
旧runtimeでの同条件の捕捉は行っていないため、この比較だけから修正の因果を証明したとはしない。

診断コードとraw捕捉は私有`.work/wasapi-loopback-probe.py`、`.work/pcm-nonzero-probe.fs`、
`.work/pcm-loopback-med.bin`、`.work/pcm-loopback-med.json`。
左右の照合結果は`.work/pcm-loopback-med-analysis.json`。外部へraw音声・ROMを投稿していない。

## 現在地

MEDによる時刻・CPU互換性の残差は今回の条件ですべて解消し、機能・回帰・前倒し性能・
調整後の実PCM出力も確認した。SR本体のメモリ/描画/I/O/割り込み統合と通常起動は別工程のまま。
この時点では利用者の聴取評価を受けておらず、標準音源へ切り替えていなかった。
その後[SR本体へ接続](sr-audio-machine.md)し、[試聴](sr-audio-audition.md)でレモンの了承を得た。
コミット・タグ・プッシュ・パッケージ作成は行っていない。

主要ログは`.work/sr-opn-timer-phase-med.log`、`.work/sr-opn-cpu-med-*-*.log`、
`.work/sr-opn-native-single-med.log`、`.work/sr-opn-native-machine-med.log`、
`.work/host-med-prime100.log`、`.work/window-med-prime100.log`、`.work/mk2-window-med-prime100.log`、
`.work/sr-opn-native-stream-med-prime100.log`、`.work/ym2608-rhythm-med.log`、`.work/opn-pcm-playback-med.log`。

利用者の指示で[Issue #12へ今回の検証結果](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7936999308)を投稿し、
本文を再取得して原稿との一致を確認した。キュー調整前のunderrunも含め、
調整後の影響範囲再試験・5秒の実出力捕捉とその限界を分けて報告した。
