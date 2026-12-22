# SR音源の試聴（#3406）

2026-12-22、レモンの選択に従って自作音階をFM→SSGの順に再生した。
PATH上のSigma 0.15.7と手元のSR実ROMを使用。ROMやゲーム音源は配布しない。
システム音量やミュート設定は変更しない。音質の採否は#3502でレモンの回答を受けて決める。

## 再生と捕捉

リポジトリのルートから実行する。`roms/system/`のSR ROMと音源API対応Sigmaが必要。

```powershell
New-Item -ItemType Directory -Force .work | Out-Null
sigma scripts/audition-sr-audio.fs
```

SR実ROMへ次の自作MMLをキー入力し、Enterを押す前からPCMを捕捉する。
公称3.5秒の7音に約2秒の末尾を加え、各約5.50秒を取得する。

```basic
PLAY #2,"T120O4L4V15CDEFGAB"
PLAY #2,,,,"T120O4L4V15CDEFGAB"
```

各PCMを`.work/sr-audition-fm.wav`、`.work/sr-audition-ssg.wav`へ保存する。
形式はPCM16、mono、48000Hz。生成後に通常のホストPCM経路で20msずつ供給し、
最後は`SND-PCM-STOP`のmode 1で排出を待つ。F12または窓を閉じる操作で中止できる。
捕捉PCMの再生中はCPUを進めず、BASIC画面を表示する。通常アプリの実時間動作は別の本体統合試験で検証している。

## 今回の結果

| 項目 | FM | SSG |
|---|---:|---:|
| 捕捉・送信フレーム | 263965 | 263964 |
| 絶対値最大（16bit） | 860 | 681 |
| 発音操作のカウント | key-on 7 | volume-on 7 |
| 最終非ゼロ後の無音フレーム | 81741 | 86308 |
| PCM underrun / 生成標本破棄 | 0 / 0 | 0 / 0 |

`scripts/audition-sr-audio.fs`は非ゼロPCM、クリップなし、発音操作数、1秒以上の無音末尾、
native/本体の標本数一致、全量送信と排出を検査する。
Python標準`wave`による別読込みでもヘッダー・フレーム数・最大値・無音末尾を照合した。
最終非ゼロ後の無音はFM約1.703秒、SSG約1.798秒。
ログは`.work/sr-audition.log`。自作音階のWAVは指定共有先`.agent/PC8001emu/sr-audition-20261222-1730/`にも保存する。

読み取り専用レビューで、先頭捕捉順、WAV形式、PCM供給/排出、キャンセル時の解放を確認した。
末尾検査の補強提案を受け、最終非ゼロ位置と1秒以上の無音を検査へ追加した。
発音操作のカウントは各音高の正確さを証明するものではない。音量・音色・テンポの聴取判断と分ける。
現在の混合比の採用を推奨し、#3502でレモンに気になる点の有無を確認する。
