# Semiconductor Equipment Simulator (MVP)

C# / .NET / WPF で作った、半導体プロセス装置の制御シミュレータです。  
疑似チャンバ（HardwareSim）と上位コントローラ画面（Controller.Wpf）を、改行区切り JSON over TCP でつなぎます。

## このリポジトリで見せること

- 装置状態（Idle / Running / Stopped）と圧力・温度・レシピ Step のライブ監視
- 上位からの Start / Stop / Reset
- しきい値超え時のクライアント側インターロック（自動 Stop）
- 故障注入（Sim の F キー）と Event Log

Web 開発から C# / WPF / TCP を学びながら、装置とホストの会話を小さく再現しています。

## 意図的に省略していること

実装置の SECS/GEM（HSMS、ストリーム／ファンクション番号、GEM 状態機械の厳密実装）は入れていません。  
同じ問題領域（コマンド、状態監視、アラーム、安全停止）を薄い独自プロトコルで示し、概念の対応は下記の表にまとめています。

面接では、動く範囲と省略した範囲を分けて説明できます。

## 構成図

```text
┌──────────────────────────┐         TCP :5001          ┌──────────────────────────┐
│  Equipment.Controller.Wpf │  ←── line-delimited JSON ──→ │  Equipment.HardwareSim    │
│  （上位コントローラ画面）   │         往復               │  （疑似装置 / コンソール）   │
│                          │                            │                          │
│  · Connect / Start/Stop  │                            │  · Chamber 状態機械       │
│  · 圧力・温度・Step 表示  │                            │  · レシピ Heat→Depress. │
│  · しきい値インターロック  │                            │  · F キーで圧力スパイク   │
│  · Event Log             │                            │                          │
└────────────┬─────────────┘                            └────────────┬─────────────┘
             │                                                       │
             └──────────────────┐                 ┌──────────────────┘
                                ▼                 ▼
                     ┌─────────────────────────────────┐
                     │       Equipment.Shared          │
                     │  ProtocolMessage / LineJson     │
                     │  （両側が共有する電文の契約）      │
                     └─────────────────────────────────┘
```

正常系の流れ:

```text
Idle → Start → Heat → Depressurize → Idle（完了）
```

異常系の流れ:

```text
Running 中に Sim で F → 圧力スパイク → Controller が自動 Stop → Stopped
```

## プロジェクト

| プロジェクト | 役割 |
|--------------|------|
| `Equipment.Shared` | 電文 DTO と JSON ヘルパー（契約） |
| `Equipment.HardwareSim` | 疑似装置（コンソール TCP サーバ, port **5001**） |
| `Equipment.Controller.Wpf` | 操作・監視・しきい値インターロック（WPF） |

## SECS/GEM 対応表（実装なし・概念マッピング）

本MVPの独自 JSON を、工場ホスト連携でよく出る SECS/GEM の概念に対応づけた表です。  
「同じ問題領域を扱っている」ことを示すための説明用であり、**実際の HSMS / SxFy は送受信していません**。

| このシミュレータ | SECS/GEM での近い概念 | 説明 |
|------------------|----------------------|------|
| TCP 常時接続 + 行JSON | HSMS セッション上のメッセージ交換 | 永続コネクションでホスト↔装置が会話するイメージ |
| `type: start` / `stop` / `reset` | リモートコマンド（例: S2F41 系） | 上位から装置へ「やれ／止めろ」を指示 |
| 周期 `type: status`（圧力・温度・State・Step） | ステータス変数・イベント報告（S1/S6 系のイメージ） | 装置状態を上位が監視する |
| `State: Idle / Running / Stopped` | 装置／プロセス状態 | 実行中かどうかの見える化 |
| レシピ Step（Heat → Depressurize） | レシピ／プロセスプログラム実行 | 決められた工程を順に進める |
| `Alarm` 文字列 | アラーム報告 | 異常理由を上位へ伝える |
| Controller 側しきい値 → 自動 Stop | ホスト側インターロック／安全停止 | 装置だけでなく上位でも異常を止める |
| Sim の F キー圧力スパイク | 故障・外乱の注入（デモ用） | 異常系シナリオの再現 |

省略しているもの（意図的）: GEM 状態機械の厳密実装、ストリーム／ファンクション番号、バイナリエンコード、ホスト認証、複数装置など。

## 起動

ターミナルを2つ用意します。

```powershell
dotnet run --project Equipment.HardwareSim
dotnet run --project Equipment.Controller.Wpf
```

1. Controller で **Connect**
2. **Start** でレシピ実行（`Heat` → `Depressurize` → Idle）。Step 名は画面と Event Log に出る
3. 異常デモ: Sim コンソールで **F** → 圧力スパイク → Controller が自動 **Stop**
4. **Reset** で Idle に戻して再実行可能

## デモ動画

README 上ですぐ動くプレビュー（GIF）と、シーク可能な本編（MP4）を置いています。

![Demo](docs/demo.gif)

- 本編（再生・シーク可）: [`docs/demo.mp4`](docs/demo.mp4)
- 流れ: Connect → Start（Heat → Depressurize）→ Sim で **F** → Interlock → 自動 Stop → Reset
- 撮り直し: [`docs/record-demo.md`](docs/record-demo.md) または `powershell -File docs/make-demo.ps1`

## デモで見せること

- 装置状態（Idle / Running / Stopped）と圧力・温度のライブ表示
- クライアント側インターロック（圧力 0〜900, 温度 0〜200）
- Event Log（接続・コマンド・アラーム・自動 Stop）
- レシピ Step 名（Heat / Depressurize）

## 要件

- Windows
- .NET 8 SDK
