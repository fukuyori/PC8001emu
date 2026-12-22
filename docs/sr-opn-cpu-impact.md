# prescaler3の残差がCPUプログラムへ与える影響

この文書はtick0/MIN版で差を検出した記録。後続のMED版では同じCPU試験も一致した。
現在の結果は[MED版の受入再検証](sr-opn-med-validation.md)を参照。

2026-12-22、tque #3471。利用者の「実際のソフトへの影響を確認」の指示で調査した。
PATH上Sigma0.15.7、tick0修正後のruntimeを使用。

## 確認できた結果

自作Z80プログラムでは、prescaler3の差によって割り込み処理が保存する値と、
プログラムが音源から読み取るstatusが異なった。観測差を無影響とは扱えない。
同じプログラムをprescaler6にした対照試験では、両版の結果が一致した。

ただし既存ゲームやSR BASICの通常起動・PLAY実行の互換性を確認した結果ではない。
SR本体のメモリ/描画/割り込み統合は#3411〜#3413/#3405で未実装のため、
通常のSR起動ガードを維持したまま、独立したCPUと音源の接続試験に限定した。

## 実行方法

```powershell
sigma tests/sr-opn-cpu-impact.fs
sigma -e 'TRUE CONSTANT NATIVE-OPN INCLUDE tests/sr-opn-cpu-impact.fs'
sigma -e '6 CONSTANT IMPACT-SCALE INCLUDE tests/sr-opn-cpu-impact.fs'
sigma -e '6 CONSTANT IMPACT-SCALE TRUE CONSTANT NATIVE-OPN INCLUDE tests/sr-opn-cpu-impact.fs'
```

本体と同じ`vendor/sigma/cpu.fs`を使う。SR固有のIRQ優先順位・マスク・ベクタは再現せず、
Timer Bの期限をCPUコアのINT線へ渡す単純なIM1接続とした。
今回はTimer Bのみを開始しIRQを有効にするため、満了からのINT継続を予約できる。
CPUの時刻を直接書き換えず、レジスター選択・データ書込みはゲストのOUT命令で実行する。
音源は4MHz、CPUはWAITなしの4MHzという試験条件であり、SR実機の完全なバス再現ではない。

ゲストはtick14でprescalerを選び、同じ命令列のtick532でreg27h=0Ahを書き、
reg26h=1のTimer Bを始動する。各試験はRESETして独立実行する。

### 割り込みハンドラーに保存される値

ゲストはHLを0にして、`INC HL`と`JP`のループを回す。
IM1ハンドラーはHLをRAMの9000hへ保存してHALTする。
割り込みが入る命令境界が変わると、保存されるループ回数が変わる。

| 分周 | backend | Timer B始動tick | 満了tick | 保存されたHL |
|---:|---|---:|---:|---:|
| 3 | Forth | 532 | 146872 | 9146 |
| 3 | Sigma | 532 | 147412 | 9179 |
| 6 | Forth | 532 | 293716 | 18323 |
| 6 | Sigma | 532 | 293716 | 18323 |

prescaler3の満了差は540clock（135μs）。Z80は命令境界で割り込みを受けるため、
保存値の差は単純な540/ループ周期の端数計算ではなく、実行結果の33回となった。

### プログラムの読取り値

別のゲストでは割り込みを禁止したまま待機し、tick146928で
`IN A,(44h)`を実行して、読み取った値をRAMの9002hへ保存する。
指定tickの実現にもZ80の命令列を使っている。

| 分周 | backend | 読取りtick | RAMへ保存したstatus |
|---:|---|---:|---:|
| 3 | Forth | 146928 | 2（Timer Bフラグあり） |
| 3 | Sigma | 146928 | 0 |
| 6 | Forth | 146928 | 0 |
| 6 | Sigma | 146928 | 0 |

したがって違いは音声の波形や外部へ返す期限値だけではなく、
ゲストが受け取る値・割り込み時に保存するRAMへ現れる。
この結果から特定の既存ゲームが故障する、またはBASICの演奏テンポが変わるとは断定しない。

## 資料とROMを確認した範囲

保存済みNEC N80SR-BASICリファレンスの印刷「資-80」、PDF418ページを画像で確認した。
確認画像は`.work/sr-prescaler-418.png`。

- 初期設定はFM1/6、SSG1/4と明記されている。
- 表4.4のOPN入力最大周波数は、FM1/6で4.2MHz、1/3で2.1MHz、1/2で1.4MHz。
- 今回のSR音源入力4MHzは1/3の欄の最大周波数を超える。

この資料は通常の初期設定を確認する根拠になるが、
既存ソフトが意図的にprescaler3を選ばないことや、定格外動作が必ず失敗することの証明ではない。

配置済みSR ROMのバイト列を静的に検索した。
`n80_3.rom`のfile offset5D58h/5D5BhにOUT 44h/45hの候補があり、
直前の命令列はBをレジスター選択、Aをデータとして出す汎用書込み処理と読める。
固定値2Ehを直接OUTする列は見つからなかったが、選択値をB等から渡す処理では
実行時データに依存するため、これだけでprescaler3が使われないとは判断できない。
ROM断片やROM本体をテストソース・公開文書・外部サービスへ転載していない。

ROMの静的検索は実行経路を証明するものではない。
実ROM起動後のPLAY・直接I/O・対象ソフトの使用状況は、SR本体統合後のI/Oログで確認する必要がある。
SR起動ガード解除や、未実装のメモリ・割り込み仕様の仮実装は行っていない。

## 記録

全4実行が終了コード0、標本破棄0、スタック均衡で終了した。
診断では観測したRAM値を出力し、Forth/nativeの差を許容済みの期待値へ置き換えていない。
音源アダプター、Sigma、vendorコアを変更していないため、既存全体回帰・性能試験は再実行していない。

ログは`.work/sr-opn-cpu-impact-forth.log`、`.work/sr-opn-cpu-impact-native.log`、
`.work/sr-opn-cpu-impact-control-forth.log`、`.work/sr-opn-cpu-impact-control-native.log`。
静的検索の私有ログは`.work/sr-rom-opn-scan.log`と`.work/sr-rom-opn-calls.log`。

## Sigmaへの追加対応依頼

利用者の指示で、[Issue #12へprescaler3の追加対応依頼](https://github.com/fukuyori/ForthSigma/issues/12#issuecomment-7934855554)を投稿した。
CPUの保存値・statusの差、prescaler6の対照結果、tick0修正後の再検証結果を報告し、
tick0から36clockごとにFMを進める基準へTimer B/status/IRQを揃える対応を依頼した。
ROM不要のSigma単独再現コードも実行して添え、投稿本文を再取得して一致を確認した。
MIN維持またはfidelity変更の方法はSigma側の検討を依頼し、性能・PCMへの影響があれば再評価する。
