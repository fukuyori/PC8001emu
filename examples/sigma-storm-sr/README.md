# SIGMA STORM SR（制作中）

FORTH SIGMA SR で動く縦スクロールシューティング。FORTH/Sigma の `examples/shmup-c64.fs` を PC-8001mkIISR 向けに作り直したもので、1面とボス1体を収める。絵、出現表、得点の規則、ファイルの分け方は FM7emu の `examples/sigma-storm`（FM77AV 版）に合わせた。画面は 320×200、8色で、毎秒20回の更新を基準にし、背景は星だけとする。曲は題名、1面、ボスの3曲で、FM音源3声とSSGのドラムで鳴らす。効果音はSSGの残り2声を使う。

## 遊び方

PC8001emu のルートで次を実行する。機種の指定からゲームの開始までスクリプトが行う。

```powershell
sigma pc8001.fs --script roms/scripts/sigma-storm-sr.boot
```

手動の場合はテープを入れ、BASIC で `MON`、モニターで `L`、`G9000`、`L`、`G88B0` の順に入力する。FORTH が起動したら、画面上で大文字の `STORM` になるように入力する。

| キー | 動作 |
|---|---|
| テンキー 8 2 4 6、W A S D | 移動 |
| スペース、Z | 射撃。題名画面では開始 |
| X または B | ボム |
| SHIFT | 押している間だけ低速移動 |
| ESC | 終了して FORTH に戻る |

題名画面で放置すると自動操縦のデモになる。スペースか ESC で題名に戻る。

## 作り直し

```powershell
python -X utf8 examples/sigma-storm-sr/build.py
sigma examples/sigma-storm-sr/make.fs
python -X utf8 examples/sigma-storm-sr/tape.py
```

`make.fs` はエミュレータの中の FORTH SIGMA SR で Forth のソースをコンパイルする。`COMPILED` と表示されれば成功。

| ファイル | 内容 |
|---|---|
| `stage.fs` | 敵の動き、1面の出現表、ボスの攻撃 |
| `score.fs` | 得点、パネル、撃破・取得・被弾の処理 |
| `game.fs` | キー、進行、題名画面 |
| `data.py` | 絵、文字、星 |
| `music.py` | 曲、効果音、音色 |
| `draw.asm` | 描画 |
| `rules.asm` | 弾、当たり判定、Forth の語の大半 |
| `engine.asm` | ROM の裏の機械語の呼び出しと、敵ごとの Forth の語の実行 |
| `sound.asm` | 曲と効果音の演奏。毎秒60回、割り込みから動く |
| `clock.asm` | 割り込み |
| `build.py`、`make.fs`、`tape.py` | 組み立て、コンパイル、テープ作成 |
| `tests/` | 試験と負荷の計測 |

`roms/forth-sigma/` の FORTH SIGMA SR 本体は読むだけで変更しない。生成物は `roms/sigma-storm-sr/` と `roms/SIGMA-STORM-SR.t88` に置く。FORTH SIGMA 本体を含むため、無断で配布しないこと。

## メモリ

| 番地 | 内容 |
|---|---|
| 0000–7FFF（ROM の裏の RAM） | 絵、`draw.asm`、`rules.asm`、`sound.asm`、曲、弾の表、消去用の一覧 |
| 8888–B5D3 | FORTH SIGMA SR（CORE 版）。使わない `PAINT` の本体に `engine.asm`、`LIST` の本体に語の見出しを置く |
| B5D4 以降 | ゲームの語と Forth のソースをコンパイルしたもの |
| その上から DD9F | `clock.asm` と状態 |

描画中は 8000–BFFF が画面に切り替わる。その間に使うものは ROM の裏か C000 以上に置く。

## 試験

```powershell
sigma examples/sigma-storm-sr/tests/hits.fs
sigma examples/sigma-storm-sr/tests/boss.fs
sigma examples/sigma-storm-sr/tests/clean.fs
sigma examples/sigma-storm-sr/tests/panels.fs
sigma examples/sigma-storm-sr/tests/play.fs
sigma examples/sigma-storm-sr/tests/tunes.fs
sigma examples/sigma-storm-sr/tests/effects.fs
sigma examples/sigma-storm-sr/tests/start.fs
sigma examples/sigma-storm-sr/tests/tape.fs --headless --script roms/scripts/sigma-storm-sr.boot
```

順に、当たり判定とミスの処理、ボス、画面の消し残り、レーザーの位置と左右のパネル、キー操作、曲と譜面の一致、効果音とボスの曲、起動と終了、実テープの読み込みを調べる。`load-*.fs` は1画面の処理時間を測る。結果はエミュレータでの値である。

## ライセンス

`roms/` 以外は MIT License。Copyright (c) 2026 fukuyori。全文は `LICENSE` にある。
