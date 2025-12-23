# JackCommunicationIntervalTester

ジャッキ制御機器とのシリアル通信において、最適な通信間隔を調査するためのWPFアプリケーションです。

## 概要

このアプリケーションは、ジャッキ制御機器への`@SR`コマンド送信間隔を調整し、返送結果の文字化けが発生しない最小間隔を見つけるために設計されています。

## 主な機能

- **シリアルポート通信**: COM ポート経由でジャッキ制御機器と通信
- **通信間隔調整**: スライダーで10ms～1000msの範囲で送信間隔を簡単に変更可能
- **自動文字化け検出**: 受信データの文字化けを自動検出
- **リアルタイムモニタリング**: 通信ログをリアルタイムで表示
- **統計情報**: 正常受信回数、文字化け回数、成功率を表示
- **CSVエクスポート**: 通信ログをCSVファイルとしてエクスポート

## 技術スタック

- **.NET 8.0**
- **WPF (Windows Presentation Foundation)**
- **Prism.DryIoc** - MVVMフレームワーク
- **ReactiveProperty** - リアクティブプログラミング
- **xUnit** - テストフレームワーク

## プロジェクト構成

```
JackCommunicationIntervalTester/
├── src/
│   ├── JackCommunicationIntervalTester.App/      # WPFアプリケーション
│   │   ├── ViewModels/                            # ViewModel
│   │   ├── Converters/                            # 値変換器
│   │   └── MainWindow.xaml                        # メインビュー
│   └── JackCommunicationIntervalTester.Core/      # コアロジック
│       ├── Models/                                # モデル
│       │   ├── SerialClient.cs                    # シリアル通信クライアント
│       │   └── CommunicationLog.cs                # 通信ログ・文字化け検出
│       └── Services/                              # サービス
│           └── CommunicationMonitorService.cs     # モニタリングサービス
└── tests/
    └── JackCommunicationIntervalTester.Tests/     # 単体テスト
```

## 使用方法

### 1. 接続設定

1. COMポートを選択（または「更新」ボタンで再スキャン）
2. ボーレートを設定（デフォルト: 9600）
3. 「接続」ボタンをクリック

### 2. 通信間隔の調整

- スライダーで通信間隔を10ms～1000msの範囲で調整
- 送信コマンドを編集可能（デフォルト: `@SR`）

### 3. モニタリング

- 「開始」ボタンでモニタリング開始
- リアルタイムで通信ログが表示される
- 統計情報で成功率を確認

### 4. ログの確認とエクスポート

- 通信ログで各送信の状態を確認
  - 緑色: 正常受信
  - 赤色: 文字化け検出
- 「CSVエクスポート」でデスクトップにログを保存

## ビルド方法

```bash
# ソリューションをビルド
dotnet build

# テストを実行
dotnet test

# アプリケーションを実行
dotnet run --project src/JackCommunicationIntervalTester.App
```

## 文字化け検出ロジック

以下の条件で文字化けと判定します：

1. 受信データが空
2. 制御文字（0x00-0x1F、ただし`\r\n`を除く）が含まれる
3. Unicode置換文字（`\uFFFD`）が含まれる
4. 印字可能なASCII文字範囲外の文字が含まれる

**注**: 実際のジャッキ制御機器の応答フォーマットに応じて、`CorruptionDetector`クラスの検出ロジックをカスタマイズしてください。

## ライセンス

MIT License

## 作成者

APU RCColumnTest プロジェクトチーム
