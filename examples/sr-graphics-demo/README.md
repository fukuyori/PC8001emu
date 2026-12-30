# PC-8001mkII SR グラフィックデモ

N80SR-BASICだけで書いたデモです。機械語とディスクBASIC専用命令は使いません。

| 場面 | 内容 | 画面モード |
|---|---|---|
| 1 | 夕景。パレットの切り替えで地面が流れる | `SCREEN 0`(640×200、8色) |
| 2 | トンネル。18個の輪を塗り、パレットを回転させる | `SCREEN 0` |
| 3 | 回転する立方体。6ページに描いた絵を順に表示する | `SCREEN 3`(320×200、6ページ) |
| 4 | リサージュ曲線。パレットの回転で色が流れる | `SCREEN 0` |

全場面を通して、このデモ用に作った16小節の曲を流します。

## 実行

リポジトリのルートで起動します。

```sh
sigma pc8001.fs --script roms/scripts/sr-graphics-demo.boot
```

機種とモードの選択、テープの読み込み、実行まで自動です。別の環境では以下をGit管理外の `roms/scripts/sr-graphics-demo.boot` に保存してください。

```text
# PC-8001mkIISR / N80SR-BASIC
MODEL 8001mk2sr
MODE n80sr
NO-DISK

TAPE "examples/sr-graphics-demo/demo.cmt"
TIMEOUT 30000
WAIT "NEC N80SR-BASIC"
WAIT "Ok"
TYPE "CLOAD "SRDEMO""
WAIT "Found:SRDEMO"
TIMEOUT 240000
WAIT-TAPE
SLEEP 500
TYPE "RUN"
TIMEOUT 30000
WAIT "ANY KEY"
```

手動で読み込む場合は次のコマンドで起動します。

```sh
sigma pc8001.fs --model 8001mk2sr --mode n80sr --no-disk --tape examples/sr-graphics-demo/demo.cmt
```

BASICの画面で次のように入力します。

```basic
CLOAD "SRDEMO"
RUN
```

- 一定時間で次の場面へ進み、場面4の後は場面1へ戻ります。
- Q以外のキーで次の場面へ移り、Qで終了します。
- 描画中はキーを調べる間隔が長いため、画面が変わるまで押し続けてください。
- ESCはROMが一時停止に使うので、終了には使えません。止まったときは別のキーで再開します。

## 変更と作り直し

`demo.bas`を編集して、次を実行します。実ROMが`roms/system`に必要です。

```powershell
.\examples\sr-graphics-demo\build.ps1             # CMTの作成と確認
.\examples\sr-graphics-demo\build.ps1 -SkipCheck  # 作成だけ
.\examples\sr-graphics-demo\build.ps1 -CheckOnly  # 確認だけ
```

ソースを12分割して実ROMへ入力し、`CSAVE`した結果を1本の`demo.cmt`に結合します。
確認では、`CLOAD`、各場面の描画と動き、キー操作、時間による場面の移動を調べます。
音楽は、発音の間隔、PCMの飽和、Qでの消音を調べます。音の良し悪しは聴いて判断してください。
画面のPNGとログは`.work/sr-graphics-demo`に出力します。
1行は254文字以内のASCII文字で書いてください。

## 音楽の仕組み

`PLAY`は演奏中の1回分と次の1回分まで受け付け、それを超えると空くまでBASICを止めます。
そこで、次の1回分が空いたときだけ1小節を送ります(700行)。

| チャンネル | 音源 | 役割 |
|---|---|---|
| 1 / 2 / 3 | FM | 主旋律 / ベース / スネア |
| 4 / 5 | SSG | アルペジオ(交互に発音) |
| 6 | SSG | 音を割り当てず、空きの判定に使う |

- 判定に使う`&HED60`と`&HED61`は、このROMの動作を観測して見つけた番地です。
- 1チャンネルの待ち行列は64バイトで、1音に6バイト使います。1小節は休符を含めて5音以内にしてください。
- 時間のかかる処理を加えるときは、途中で`GOSUB 700`を呼びます。間隔が1小節(約2.1秒)を超えると曲が途切れます。
- 曲のデータは660〜673行、テンポと音色は640行です。
