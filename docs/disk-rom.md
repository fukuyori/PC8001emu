# PC-80S31 の装置 ROM による初期化確認

2026-12-14、利用者が `roms/system` に置いた2種類の ROM を、Windows の Sigma 0.15.2 で確認しました。ROM 自体は Git の対象外で、内容を書き換えていません。

| ファイル | バイト数 | SHA-1 |
|---|---:|---|
| `disk.rom` | 2,048 | `bb7103a0818850a039c67ff666a31ce49a8d516f` |
| `mk2fr_disk.rom` | 2,048 | `80da2dee49d4307f00895a129a5cfeff00cf5321` |

いずれも [MAME の PC-80S31 ROM 定義](https://github.com/mamedev/mame/blob/master/src/devices/bus/nec_fdd/pc80s31k.cpp) と一致します。MAME には各 ROM の正確な機種識別が確認待ちという注記があるため、ファイル名から実機の型式を断定しません。

## 確認した動作

```powershell
& 'D:\home\source\zig\forthz\dist\release\bin\sigma.exe' tests/disk-rom.fs
```

N-BASIC v1.10 とフォントも `roms/system` に必要です。

両 ROM それぞれで、本体とディスク装置の CPU を600フレーム動かしました。17項目、失敗0でした。

- 本体の画面に `NEC PC-8001 BASIC` と `Ok` が出る。
- ディスク装置の初期化が終わり、FDC が Idle に戻る。
- 装置側の PPI が `$91` に設定され、ファームウェアがホストの次のコマンドを待つ。
- D88 は挿入していない。

最後の本体 PC は両方とも `$03DD`。装置側 PC は `disk.rom` が `$00CE`、`mk2fr_disk.rom` が `$00D0` でした。この PC は、動かした時間で変わるループ内の観測値です。

ここまでの17項目は未挿入時の初期化試験です。
その後、利用者配置のDisk BASIC媒体を確認し、両装置ROMで起動・ゲストSAVE・書き出し・再起動後LOAD/RUNまで27項目、失敗0でした。
元のD88は試験前後のSHA-256が一致しました。[媒体の検証記録](media-validation.md)を参照してください。

## 見つかった CPU 接続の不足と修正

初期状態では、再較正完了の割り込み後に本体が `$019A`、装置側が `$029D` 付近で待ち続けました。装置は Recalibrate コマンドの後に `EI / HALT` で完了を待ちますが、割り込み応答が本来の NOP になっていませんでした。

MAME の `pc80s31_device::device_reset` は割り込み応答のバスを `$00`（NOP）に設定し、`irq_cb` がその値を返します。再利用した Sigma の Z80 コアは IM 0 の RST だけに対応していたため、PC-80S31 に必要な IM 0 NOP を追加し、装置の `BUS-BYTE` を0にしました。

NOP 応答では PC と SP を変えずに HALT を解除し、IFF1/IFF2 をクリアします。所要時間は6 Tステートです。[Zilog Z80 CPU User Manual UM008011-0816、19ページ](https://www.shop-tes.com/content/Reference/Z80%20CPU%20User%20Manual%20(UM008011-0816).pdf) の「通常の命令時間に2クロックを加える」という定義を用いています。RST 応答の13 Tステートは維持します。IM 0 で対応する命令は NOP と RST で、それ以外は引き続きエラーです。

`tests/cpu.fs` は74項目、`tests/disk.fs` は1,346項目とも失敗0です。CPU の回帰試験では、NOP の6 Tステート、PC/SP/スタック/WZ の維持、R の更新、IFF のクリア、HALT 解除、EI の遅延を確認します。
