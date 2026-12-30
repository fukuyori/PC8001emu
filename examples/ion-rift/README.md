# ION RIFT

初代PC-8001向けの縦スクロールシューティング。80桁25行のセミグラフィックで、中央の64×100ドットを飛行します。全3セクター。機体、星、敵、タイトルの回転モデルはこのサンプル用に作成しています。

## 起動

N-BASIC 1.1 とフォントROMを用意し、リポジトリのルートで実行します。

```sh
sigma pc8001.fs --script roms/scripts/ion-rift.boot
```

個人用の起動スクリプトはGit管理対象外です。別の環境では下記を `roms/scripts/ion-rift.boot` に保存してください。

```text
MODEL 8001
MODE n
NO-DISK

TAPE "examples/ion-rift/ion-rift.cmt"
TIMEOUT 15000
WAIT "NEC PC-8001 BASIC"
WAIT "Ok"
TYPE "MON"
WAIT "*"
TYPE "L"
TIMEOUT 240000
WAIT-TAPE
TYPE "G8100"
SLEEP 600
```

手動でロードする場合は `--no-disk --tape examples/ion-rift/ion-rift.cmt` で起動します。BASICで `MON`、モニターで `L` を入力し、再び `*` が表示されたら `G8100` を実行します。

## 操作

- Spaceで開始。押し続けると連射します。
- WASD またはテンキーの 8・4・6・2 で移動します。矢印キーでも操作できますが、PC-8001では左と下にShiftを併用するため、一部の斜め入力にはWASDを使ってください。
- Pで一時停止と再開。ゲーム終了後はSpaceを離してから押すと再挑戦できます。

HULL は残り耐久力です。被弾直後は機体が点滅し、しばらく無敵になります。敵を4機倒すごとに落ちる「＋」を取ると、2連装から3連装に変わり、次に連射速度が上がります。被弾すると初期装備に戻ります。

各セクターで24機が出現した後、敵母艦が登場します。画面上部のゲージが母艦の耐久力です。翼が分離したら中央のコアを狙います。

## 再生成と試験

Python 3 の標準ライブラリで作成できます。`rift.asm` はZ80本体、`wire.py` はワイヤーフレーム、`build.py` は画像データとCMTの生成、`z80.py` はこのゲーム用の小型アセンブラです。

```powershell
python examples/ion-rift/build.py
New-Item -ItemType Directory -Force .work | Out-Null
sigma examples/ion-rift/check.fs
```

テストではCMTのレコードごとにチェックサムを検査し、プログラムをRAMに展開してモニターから実行します。自動操縦は敵や弾の位置を読み、移動と射撃のキーを操作します。全3面のクリア、一時停止と再開、ゲームオーバー、クリア後とゲームオーバー後の再挑戦に成功すると `ION RIFT OK` と表示します。画面は `.work/ion-*.png` に保存します。
