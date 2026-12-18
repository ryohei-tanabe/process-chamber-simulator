# Semiconductor Equipment Simulator (MVP)

C# / .NET / WPF の学習兼ポートフォリオ用ミニシミュレータです。  
疑似チャンバ（HardwareSim）とコントローラ画面（Controller.Wpf）を、改行区切り JSON over TCP でつなぎます。

## 構成

| プロジェクト | 役割 |
|--------------|------|
| `Equipment.Shared` | 電文 DTO と JSON ヘルパー（契約） |
| `Equipment.HardwareSim` | 疑似装置（コンソール TCP サーバ, port **5001**） |
| `Equipment.Controller.Wpf` | 操作・監視・しきい値インターロック（WPF） |
| `HelloWorld` / `HelloWpf` / `HelloTcp.Server` | 学習用ステップ（本 MVP 本体ではない） |

## 起動

ターミナルを2つ用意します。

```powershell
dotnet run --project Equipment.HardwareSim
dotnet run --project Equipment.Controller.Wpf
```

1. Controller で **Connect**
2. **Start** でレシピ実行（加熱 → 減圧 → Idle）
3. 異常デモ: Sim コンソールで **F** → 圧力スパイク → Controller が自動 **Stop**
4. **Reset** で Idle に戻して再実行可能

## デモで見せること

- 装置状態（Idle / Running / Stopped）と圧力・温度のライブ表示
- クライアント側インターロック（圧力 0〜900, 温度 0〜200）
- Event Log（接続・コマンド・アラーム・自動 Stop）

## 要件

- Windows
- .NET 8 SDK
