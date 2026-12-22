# 選定2作品の互換性検証（#3374）

2026-12-22、Windows / PATH上のSigma 0.15.7。レモンが選んだmkIIのMario Bros. Special（T88）と
SRのMappy（D88）について、タイトル、1人プレイ開始、初期ステージの操作・音・継続の機能試験を行った。
ROM・ゲーム・画像・PCMはGitへ追加せず、本体のコードも変更しない。

## 再現と操作

```powershell
sigma tests/mario-special.fs 'roms/games/1984/PC-8001mkII/Mario Bros. Special (1984)(Hudson Soft).t88'
sigma tests/mappy.fs
.\scripts\test.ps1 -NativeOpn -Games
```

本体ROMは`roms/system`。Mappyは同配下の`disk.rom`と
`roms/games/1986/PC-8001mkIISR/Mappy (1986)(Dempa).d88`を使用する。
D88はメモリの作業用コピーを使い、元ファイルへ保存しない。
MarioはN80-BASICで`CLOAD "*"`、`RUN`と進み、T88の全イベント消費を検査する。
今回はゲーム試験を個別実行した。上記の回帰全体を一括実行したという意味ではない。

| 操作 | Mario Bros. Special | Mappy |
|---|---|---|
| 開始 | Space、1人プレイ | Space |
| 左 / 右 | テンキー4 / 6 | テンキー4 / 6 |
| ジャンプ | Space | この記録では左右移動を検査 |

テンキーは行0 bit4/6、Spaceは行9 bit6へ送る。矢印キーの試行は操作成立の証拠に含めない。
無入力時のプレイヤー位置と短い左右入力を比べ、タイトルアニメーションとの取り違えを防ぐ。
Marioは開始・導入後にPCM統計をリセットし、Mappyは開始と各継続区間を別集計する。
CPU進行に加えて私有PNGの内容も確認し、静的な待機と継続動作を区別する。

## 実ウィンドウと結果

同じBOOTをライブラリー利用し、通常の`src/host.fs`へ接続する。
Mappyは消費フックを`SR-AUDIO-SYNC`へ戻してから実PCMを開く。
重い試験が終わった後、Marioの無入力実ウィンドウを3600frame実行した。
PCM受理2816256frame、非ゼロ588011、peak1500、underrun0、標本破棄0。
mode 1で排出して閉じた。これは無入力の出力継続の結果で、OSキーによるプレイ音の結果とは分ける。
システム音量とミュート設定は変更していない。

Computer UseでFORTH Sigmaの対象ウィンドウを取得しようとすると、
`Computer Use was not approved to use FORTH Sigma`と拒否された。
OSキーは送信しておらず、MarioのHID監査も空だった。OS入力は合格に含めない。
#3525でレモンがFORTH SigmaへのComputer Useアクセスを有効にした後、
#3522で2作品を再読込し、OSキーと実PCMを直列に検査する。
Mappyは読込準備まで行ったが実ウィンドウのPCMは開かず、許可待ちの準備プロセスを終了した。

## 機能試験の結果

Marioは15項目成功。タイトル無入力60frameの画素差0。
開始・導入後に統計をリセットした純プレイ650frameはPCM507624標本・非ゼロ2126・標本破棄0。
無入力、左右、ジャンプ、継続の画像でプレイヤーとプラットフォームの変化を確認した。
ログは`.work/mario-special-final.log`。

Mappyは32項目成功。xは400→無入力400→左368→右398。
継続120frameは93715標本中93618が非ゼロ、次300frameは234288中203729が非ゼロ。
両区間peak1056、全区間clipped0/標本破棄0。ログは`.work/mappy-final.log`。
継続画像では敵配置・残機の変化を確認。衝突後の進行を含み、無衝突プレイの証拠とはしない。

原媒体3件（標準T88、代替T88、D88）は`.work/selected-games-before.json`のSHA-256と全て一致した。
実行したMarioの媒体は標準T88で、代替T88の動作は今回の対象に含めない。
私有画像、ログ、実ウィンドウ用の作業スクリプトは`.work`に保持する。
