# Sigma版YM2203接続試作

最新の状態: MED版で全3459条件とCPU動作が一致し、prescaler3の残差も解消した。
Windows音声更新に合わせてホストの先入れを100msへ調整し、実出力も再検証した。
現在のruntime識別・試験結果は[MED版の受入再検証](sr-opn-med-validation.md)を参照。
以下は修正前からの調査・検証履歴であり、旧runtimeのハッシュや失敗件数を含む。

追検証#3468でTimer Bの差を開始時刻別に調査した。
3459条件中2115で初回期限が異なり、最大絶対差1080clock（270μs）。
繰返し周期は全条件で一致した。以下の72clockはtick0での個別の観測値であり、
全条件の最大値ではない。詳しくは[開始位相の照合](sr-opn-timer-phase.md)。
一次資料からどちらの初期位相が正解かは決められず、採用方針の判断待ち。

2026-12-22、tque #3442 / #3460〜#3465。
SR本体へ接続する前の独立試作。通常の初代・mkII音源とSR起動ガードは変更していない。

## 実行環境

利用者の指定に従い、PATH上の`C:\Program Files\FORTH Sigma\sigma.exe`のみで実行した。
版は0.15.7、SHA256は`C96E5474A1D7B24999831C4380545A55150C8CFD9576BD31B564F274EA7AF3B3`。
最初の0.15.7では新音源APIが未定義だったが、利用者の有効化後に
`REQUIRE-AUDIO ALSO AUDIO`でYM2203/YM2608/PARTS32/INPUTの定義を確認した。
別runtimeへの切替、Sigmaのビルド、インストール変更は行っていない。

API契約は許可されたSigmaソース`b2785e509f5603822ef40067859feb7687391117`の
`docs/GRAPHICS_AND_SOUND.ja.md`、`src/core/words_ymfm.zig`、
`src/ymfm/sigma_ymfm.cpp`を参照した。これは契約の参照リビジョンであり、
インストール実行体のビルド元コミットを確認したという意味ではない。

## 接続

`src/sr-opn-native.fs`は`PC8001-OPN-NATIVE`語彙で既存の`OPN4-*`契約を提供する。
Forth版の`PC8001-OPN`とは別の語彙にして、同じ実行内で比較できる。
YM2203、4MHz、48kHz、mono、PARTS32（16byte/frame）で生成し、
FMを1/8、SSG3音の平均をDC除去後に1/8で混合する。
ymfm本体の既定S16LE混合は使わない。SigmaのMIN fidelityと
Forth版の内部位相・SSG生成方式は異なるため、両版のPCM全byte一致は要求しない。

RUNを256frameずつ取り出し、FIFOが残っていれば同じ目標時刻へのRUNで取り出す。
4096frameのアダプターバッファを超えた分は既存契約どおり破棄数へ加算する。
通常のフレーム消費では破棄0を要求する。タイマー期限を個別に訪れ、
IRQ遷移の通知時刻を保持する。同tickのバス操作の前に既存PCMを確定する。

追加の公開語は次のとおり。

| 語 | 用途 |
|---|---|
| `OPN4-OPEN` | 未生成なら音源を生成。デバイスは開かない |
| `OPN4-CLOSE` | 所有する音源を明示破棄し、ハンドルを0へ戻す |
| `OPN4-RESTORE` | 保存画像の起動時専用。保存済み番号を破棄せず捨て、新規生成・RESET |
| `OPN4-INPUT! ( byte line tick -- )` | 外部入力PA/PBを設定。lineは0/1 |

起動時には`OPN4-RESET`、終了時には`OPN4-CLOSE`を呼ぶ。
定義読込みだけでは音源を生成しない。保存画像の起動では`OPN4-RESTORE`を呼ぶ。
通常実行中にRESTOREを呼ぶと所有中の音源を失うため、RESETの代用にはしない。
Sigmaの音源はABORT/THROWを越えて残るので、異常終了経路でも所有者がCLOSEする。

## 検証コマンド

PowerShellでリポジトリルートから実行する。

```powershell
sigma tests/sr-opn-native.fs
sigma tests/sr-opn-native-fifo.fs
sigma tests/sr-opn-native-image.fs -e 'SAVESYS .work/sr-opn-native-image.exe BYE'
& .work/sr-opn-native-image.exe
sigma tests/sr-opn-native-compare.fs
python tests/sr-opn-wave-report.py
```

比較試験は時刻、標本数、I/O、BUSY、IRQ、期限を厳密に照合する。
現時点では下記のTimer B差を検出して終了コードを失敗にする。
失敗を許容する設定や、期待値を合わせる補正は入れていない。
比較音源の出力は照合結果の判定前に行う。

`scripts/test.ps1 -Window -NativeOpn`は既存全体回帰にSigma版の機能・FIFO・画像試験を追加する。
上記の厳密比較は採用判定用の別コマンドであり、全体回帰の成功に含めない。

PATH上のSigma0.15.7で次を実行した結果:

| 検査 | 結果 |
|---|---|
| Sigma版機能 | 53項目成功 |
| FIFO・opcode0/1の微小容量再開 | 4823項目成功、PARTS32全byte一致 |
| SAVESYS後の音源再生成・他音源の保護 | 8項目成功 |
| Forth/native厳密照合 | 112比較中9不一致、終了コード1。下記Timer B差による |
| `scripts/test.ps1 -Window -NativeOpn` | 成功。CPU・メモリ・媒体・CLI・実ROM・既存音源の回帰を含む |
| 初代・mkIIの実ウィンドウ | 各181/181描画完了、PCM underrun0、標本破棄0 |
| ディスクメニューの実ウィンドウ | 8/8描画完了 |

回帰には既存Forth音源66項目・同値4922比較・画素マスク6732比較も含まれる。
実ウィンドウの音声出力は既存のブザー/PCG経路で、独立OPNを再生した結果ではない。
ログは`.work/sr-opn-native-regression.log`と`.work/sr-opn-native-compare.log`。

## 未解決のTimer B差

RESET後のtick0でreg26h=1、reg27h=0Ahとすると、初期期限は
Forth版293,688、Sigma版293,760。差は72clock（4MHzで18μs）。
繰返し周期ではなく初期位相の差であり、IRQ/statusの発生境界も照合する。
293,688〜293,759ではForth版のIRQが有効・status bit1が1、
Sigma版はIRQ無効・status bit1が0だった。293,760でSigma版も発生する。

ソース上、Forth版は`OPH-INIT`の次グリッドが0で、最初の同時刻操作までに
tick0のFM更新を行う。Timer Bの初回周期は`OT-B-CLOCKS`で
`fm-ticks & 15`を引く。Sigma版は`sigma_ymfm`の最初の生成時刻が24で、
ymfmの`engine_mode_write`が同じ計算に使う`m_total_clocks`はtick0では0である。
この開始時刻の違いと上記の差が対応することを確認した。
実機仕様に対してどちらを採用するかは未判定であり、Sigmaの不具合と断定しない。
接続層で期限だけを補正すると内部タイマーとCSMの時刻が食い違うため、補正していない。

この差と聴取評価が残る間は#3463と#3442を完了せず、既定音源へ切り替えない。
SRメモリ・描画等の後続工程を音源採用済みとして開始しない。

## 性能

同じPATH上のSigmaで、他のSigma試験と重ねずに実行した。

```powershell
sigma -e 'TRUE CONSTANT NATIVE-OPN INCLUDE scripts/benchmark-sr-opn.fs'
sigma -e 'TRUE CONSTANT NATIVE-OPN INCLUDE scripts/benchmark-sr-opn-machine.fs'
sigma scripts/benchmark-sr-opn-machine.fs
```

音源単独の1秒分（48,000frame）は22,991 / 22,560 / 22,012μs。
以下は既存mkII実ROMの300frame（ゲスト4,881,001μs）について各3回の結果。

| 音源 | 描画 | 合計μs（3回） | 合計中央値μs | 音源区間中央値μs |
|---|---|---|---:|---:|
| Sigma | 文字 | 2101480 / 2153199 / 2162485 | 2153199 | 115435 |
| Sigma | 文字＋グラフィック | 2526772 / 2546377 / 2532544 | 2532544 | 114503 |
| Forth | 文字 | 4846928 / 4817432 / 4835711 | 4835711 | 2793436 |
| Forth | 文字＋グラフィック | 5273807 / 5187367 / 5207754 | 5207754 | 2758270 |

全回234,288標本、音源と従来音源の標本破棄0。各版内のPCMバイト和は全回一致。
版間ではSigma62,876,021 / Forth62,881,177であり、同一PCMとは扱わない。
Sigma版の前倒し性能条件（3回ともゲスト時間内、標本破棄0）は通過した。
Timer Bの厳密照合未達のため、音源採用ゲート全体の合格とはしない。

この試験はCPU・周辺・従来音源・画素合成・独立OPN・PCMバイト和を含む。
SR本体、ウィンドウ転送、音声デバイス出力を含まず、SR完成後の実時間判定は別工程。
CPU動作周波数の継続ログは今回採取していない。
測定ログは`.work/sr-opn-native-single.log`、`.work/sr-opn-native-machine.log`、
`.work/sr-opn-forth-machine-0.15.7.log`。

## 比較音源とROM

自作の共通レジスター列から、FM単独、SSG単独、混合を各1秒、計3秒生成する。
`tests/sr-opn-wave-report.py`は`.work/opn4-forth.pcm`と`.work/opn4-native.pcm`を
48kHz mono S16LEのWAVへ包み、各区間のpeak/RMS/DC平均/飽和数と版間差をJSONへ出す。
これらの客観値だけで音質の採用可否を判断しない。
後述の追加試験で実PCMストリームへの再生は確認したが、この時点では利用者の聴取評価を受けていない。
その後の[試聴](sr-audio-audition.md)でレモンの了承を得た。

| 区間 | Forth RMS | Sigma RMS | 差分RMS | Sigma peak | 飽和標本 |
|---|---:|---:|---:|---:|---:|
| FM | 312.666 | 312.666 | 7.833 | 766 | 0 |
| SSG | 339.669 | 335.465 | 459.878 | 1300 | 0 |
| 混合 | 461.012 | 459.032 | 459.969 | 1881 | 0 |

SSGは位相・ノイズ列・MIN resampling方式が異なり、差分RMSを単独で音質の優劣には使わない。
WAVは`.work/opn4-forth.wav`、`.work/opn4-native.wav`、客観値は`.work/opn4-wave-report.json`。

利用者配置の`roms/system/ym2608_adpcm_rom.bin`は8192byteで、Git除外対象と確認した。
今回の対象YM2203はこのROMを使わず、ROMの内容はコピー・配布しない。
その後、下記の追加試験でROMを使用した。YM2608をPC-8001mkIISRの音源として
組み込んだという意味ではなく、Sigma APIの独立した動作検証である。

## 残存試験の実行結果（2026-12-22、#3467）

runtimeの版とSHA256は上記と同じ。今回追加した試験はすべてPATH上のSigmaで実行した。
アダプター本体の変更とTimer Bへの補正は行っていない。

| 検査 | 結果 |
|---|---|
| 異常入力・時刻上限・DC減衰・所有資源 | 30項目成功。拒否時の時刻/標本数/バッファ維持、ミュート後のDCテール、THROW後の音源保持、64回の生成/破棄を確認 |
| QUIT後の保持 | 7項目成功。所有ハンドル・時刻・標本数の保持、再開後の生成と明示破棄を確認 |
| mkII＋グラフィック＋独立OPNの実PCM出力 | 180frame、140572標本。underrun0、音源/従来音源の標本破棄0、描画待機成功 |
| 配置済みROMでのYM2608リズム | 56項目成功。ROM未設定時の無音、設定後の発音、RESET後のROM保持・波形再現、左右pan、全6キーを確認 |
| 比較音源の実PCM再生 | Forth 144000frame、Sigma 144000frame、リズム72000frame。3ファイルすべてunderrun0 |
| Forth/native厳密照合の再実行 | 112比較中9不一致、終了1。既知のTimer B差が再現し、採用保留を継続 |

QUITは引数なしのインタープリターへ標準入力でINCLUDEと再開コマンドを送る。
コマンドラインのファイル実行からQUITしただけでは、再開コマンドの実行を確認できなかったため、
出力の成功マーカーも検査するようにした。

```powershell
sigma tests/sr-opn-native-boundaries.fs
@('INCLUDE tests/sr-opn-native-quit.fs', 'AFTER-QUIT') | sigma
sigma tests/sr-opn-native-stream.fs
sigma tests/ym2608-rhythm.fs
sigma tests/sr-opn-native-compare.fs # 現状はTimer B差で終了1
python tests/sr-opn-wave-report.py
sigma tests/opn-pcm-playback.fs
```

`scripts/test.ps1 -NativeOpn`には境界30項目とQUIT7項目を追加した。
実PCM出力・ROM試験・比較再生は上記の明示コマンドに分けている。
今回は追加試験と厳密比較を実行し、前回成功した全体回帰・性能測定は繰り返していない。

比較再生はForthのFM/SSG/混合各1秒、Sigmaの同3秒、
最後にYM2608のbass drum/snare/cymbal/hi-hat/tom/rim shot各0.25秒の順。
システム音量は変更していない。実デバイスへの送信成功と音質の聴取評価は区別する。
リズムWAVは`.work/ym2608-rhythm.wav`。peak7642、RMS829.277、飽和標本0。
ROM本体も生成音声もGit除外の配置先へ置き、配布物は作成していない。

追加ログは`.work/sr-opn-native-boundaries.log`、`.work/sr-opn-native-quit.log`、
`.work/sr-opn-native-stream.log`、`.work/ym2608-rhythm.log`、
`.work/opn-pcm-playback.log`、`.work/sr-opn-native-compare-residual.log`。
残る採用条件はTimer Bの開始位相の扱いと利用者の聴取評価である。
