# 4 MHz YM2203の処理費用切り分け

2026-12-21、tque #3414。主担当の許可を受け、他のSigmaベンチを停止した状態で直列に測定した。
本番ソースとvendorコアは変更していない。

## 条件

- コアは固定済みFM7emu由来の16ファイル。
- `scripts/benchmark-sr-opn.fs`と同じFM3音・全12オペレーター、SSG3音・noise・envelopeのパッチを使う。
- 各回とも`OPN4-RESET`とパッチ設定後、所定回数のコア呼出しのみをUTIMEで測る。
- パッチ設定時に時刻0のイベントを消費済み。その後1秒相当をFM 55,555回、SSG各250,000回とする。
- FMは`FM-CHIP-STEP`のDAC結果をchecksumへ加算。tone/noise/envelopeはclock関数を直接呼ぶ。
- PCM 48,000標本の生成、イベントの選択、timer同期、ウィンドウ、実音声出力は計測区間に含まない。
- FMのchecksum加算やForthループ自体の費用は含む。全体ベンチから単純に差し引くための値ではない。

## 測定結果

単位はμs。各項目3回、最後の列が中央値。

| Sigma | 対象と呼出数 | 1回目 | 2回目 | 3回目 | 中央値 |
|---|---|---:|---:|---:|---:|
| 0.15.3 | FM 55,555 | 422,818 | 444,465 | 414,097 | 422,818 |
| 0.15.3 | tone 250,000 | 41,310 | 40,052 | 38,699 | 40,052 |
| 0.15.3 | noise 250,000 | 17,061 | 16,699 | 17,437 | 17,061 |
| 0.15.3 | envelope 250,000 | 24,041 | 16,968 | 17,119 | 17,119 |
| 0.15.3 | SSG3成分 各250,000 | 72,964 | 73,570 | 74,097 | 73,570 |
| 0.15.6 | FM 55,555 | 421,927 | 404,151 | 406,108 | 406,108 |
| 0.15.6 | tone 250,000 | 39,467 | 39,952 | 39,817 | 39,817 |
| 0.15.6 | noise 250,000 | 16,891 | 17,070 | 16,640 | 16,891 |
| 0.15.6 | envelope 250,000 | 16,344 | 17,304 | 17,226 | 17,226 |
| 0.15.6 | SSG3成分 各250,000 | 78,506 | 77,456 | 78,604 | 78,506 |

FM計算が、今回測った各成分の中で最も大きい。SSG3成分まとめての呼出費用は約0.074〜0.079秒。
この結果から、tone/noise/envelopeの呼出しだけを除去して全体費用が半分になるとは判断できない。
独立した中央値の合計は0.15.3で496,388μs、0.15.6で484,614μsだが、
実際のイベントループで重なる処理・計測負荷があるため、この合計を統合時の所要時間とは扱わない。

## 最終状態

全3回・両Sigmaで、各対象のchecksumと最終状態は一致した。
表のtoneはch0/count,state、ch1/count,state、ch2/count,stateの順。

| 対象 | FM checksum | tone | noise state | envelope state / volume |
|---|---:|---|---:|---|
| FMのみ | 198072 | 0,1 / 0,1 / 0,1 | 1 | 0 / 31 |
| toneのみ | 0 | 0,1 / 10,0 / 100,1 | 1 | 0 / 31 |
| noiseのみ | 0 | 0,1 / 0,1 / 0,1 | 41762 | 0 / 31 |
| envelopeのみ | 0 | 0,1 / 0,1 / 0,1 | 1 | 25000 / 8 |
| SSG3成分 | 0 | 0,1 / 10,0 / 100,1 | 41762 | 25000 / 8 |

これは成分別実行の再現性検査であり、統合PCM全体の一致検査とは別である。

## ラッパーだけで改善する候補

以下はソースから抽出した次の測定候補であり、この切り分けでは高速化効果を測っていない。
実装する場合はまず主担当の統合測定結果と比較し、同じPCM全標本・最終状態を合格条件にする。

1. `OPN4-TO`の48,000標本分の時刻計算・SSG出力計算・PCM格納を個別に計測する。
   現在はpublic guardの一部が既にバッチ境界へ移されているため、同じ最適化を重ねて効果を見積もらない。
2. `OPN4-I-TO-INNER`のイベント最小値選択・phase更新の時間を測る。
   native・SSG・timerが同時刻になる順序を変えずに、キャッシュできる値を探す。
3. FMの約0.41秒はコア自体の計算が中心なので、ラッパーだけの変更で削れる費用とは区別する。
   コア・音質・サンプルレート・出力量を変更してこの値を減らす案は今回の対象に含めない。

採用を判断する順序は「統合時のCPU/音源予算 → 上記の区間計測 → 同一PCMを条件とする試作」とする。

## 再現コードとログ

ログは `.work/profile-sr-opn-0153.log`、`.work/profile-sr-opn-0156.log`。
以下を`.work/profile-sr-opn.fs`へ保存して、リポジトリルートから対象Sigmaで実行する。

```forth
\ SPDX-License-Identifier: GPL-3.0-or-later
\ Standalone cost probe. FM fixture follows the integration benchmark patch.
INCLUDE src/sr-opn.fs
ALSO PC88-FM ALSO PC88-FM-CHIP ALSO PC88-SSG ALSO PC88-SSG-NOISE
ALSO PC88-SSG-ENVELOPE ALSO PC8001-OPN DEFINITIONS DECIMAL
: PREG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: PPATCH
 3 0 DO
  7 $B0 I + PREG! $22 $A4 I + PREG! $69 I 20 * + $A0 I + PREG!
  4 0 DO
   1 $30 I 4 * + J + PREG! 32 $40 I 4 * + J + PREG!
   31 $50 I 4 * + J + PREG! 0 $60 I 4 * + J + PREG!
   0 $70 I 4 * + J + PREG! 15 $80 I 4 * + J + PREG!
  LOOP $F0 I OR $28 PREG!
 LOOP
 100 0 PREG! 0 1 PREG! 130 2 PREG! 0 3 PREG! 170 4 PREG! 0 5 PREG!
 7 6 PREG! 0 7 PREG! 16 8 PREG! 14 9 PREG! 13 10 PREG!
 10 11 PREG! 0 12 PREG! 10 13 PREG! ;

VARIABLE P-CHECKSUM
: P-FM 55555 0 DO OPN4-I-FM FM-CHIP-STEP P-CHECKSUM +! LOOP ;
: P-TONE 250000 0 DO OPN4-I-TONE SSG-TONE-CLOCK LOOP ;
: P-NOISE 250000 0 DO OPN4-I-NOISE SSG-NOISE-CLOCK LOOP ;
: P-ENVELOPE 250000 0 DO OPN4-I-ENVELOPE SSG-ENVELOPE-CLOCK LOOP ;
: P-SSG 250000 0 DO OPN4-I-TONE SSG-TONE-CLOCK OPN4-I-NOISE SSG-NOISE-CLOCK OPN4-I-ENVELOPE SSG-ENVELOPE-CLOCK LOOP ;
: P-STATE
 ." fm-checksum=" P-CHECKSUM @ .
 ." tone-count/state=" 3 0 DO I OPN4-I-TONE SSG-TONE-COUNT@ . I OPN4-I-TONE SSG-TONE-STATE@ . LOOP
 ." noise-state=" OPN4-I-NOISE SSG-NOISE-STATE@ .
 ." envelope-state/volume=" OPN4-I-ENVELOPE SSG-ENVELOPE-STATE@ . OPN4-I-ENVELOPE SSG-ENVELOPE-VOLUME . CR ;
: P-MEASURE { xt -- }
 3 0 DO OPN4-RESET PPATCH 0 P-CHECKSUM ! UTIME DROP { start }
  xt EXECUTE ." us=" UTIME DROP start - . P-STATE
  DEPTH IF -4699 THROW THEN
 LOOP ;
: P-RUN
 ." FM calls=55555 x3" CR ['] P-FM P-MEASURE
 ." TONE calls=250000 x3" CR ['] P-TONE P-MEASURE
 ." NOISE calls=250000 x3" CR ['] P-NOISE P-MEASURE
 ." ENVELOPE calls=250000 x3" CR ['] P-ENVELOPE P-MEASURE
 ." SSG combined calls=250000/component x3" CR ['] P-SSG P-MEASURE ;
P-RUN BYE
```
