using Prism.Mvvm;
using Reactive.Bindings;
using Reactive.Bindings.Extensions;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reactive.Disposables;
using System.Windows;
using JackCommunicationIntervalTester.Core.Models;
using JackCommunicationIntervalTester.Core.Services;

namespace JackCommunicationIntervalTester.App.ViewModels
{
    public class MainWindowViewModel : BindableBase, IDisposable
    {
        private readonly CompositeDisposable _disposables = new();
        private readonly SerialClient _serialClient = new();
        private readonly CommunicationMonitorService _monitorService = new();
        private readonly Stopwatch _responseStopwatch = new();
        private string _lastReceivedData = string.Empty;

        #region Properties

        /// <summary>
        /// アプリケーションタイトル
        /// </summary>
        public ReactivePropertySlim<string> Title { get; }

        /// <summary>
        /// 利用可能なCOMポート一覧
        /// </summary>
        public ObservableCollection<string> AvailablePorts { get; } = new();

        /// <summary>
        /// 選択されたCOMポート
        /// </summary>
        public ReactivePropertySlim<string?> SelectedPort { get; }

        /// <summary>
        /// ボーレート
        /// </summary>
        public ReactivePropertySlim<int> BaudRate { get; }

        /// <summary>
        /// 通信間隔（ミリ秒）
        /// </summary>
        public ReactivePropertySlim<int> IntervalMs { get; }

        /// <summary>
        /// 接続状態
        /// </summary>
        public ReactivePropertySlim<bool> IsConnected { get; }

        /// <summary>
        /// モニタリング中
        /// </summary>
        public ReactivePropertySlim<bool> IsMonitoring { get; }

        /// <summary>
        /// 送信コマンド
        /// </summary>
        public ReactivePropertySlim<string> SendCommand { get; }

        /// <summary>
        /// 通信ログ
        /// </summary>
        public ObservableCollection<CommunicationLog> CommunicationLogs { get; } = new();

        /// <summary>
        /// ステータスメッセージ
        /// </summary>
        public ReactivePropertySlim<string> StatusMessage { get; }

        /// <summary>
        /// 正常受信回数
        /// </summary>
        public ReactivePropertySlim<int> SuccessCount { get; }

        /// <summary>
        /// 文字化け回数
        /// </summary>
        public ReactivePropertySlim<int> CorruptionCount { get; }

        /// <summary>
        /// 成功率（%）
        /// </summary>
        public ReactivePropertySlim<string> SuccessRate { get; }

        #endregion

        #region Commands

        /// <summary>
        /// ポート一覧を更新するコマンド
        /// </summary>
        public ReactiveCommand RefreshPortsCommand { get; }

        /// <summary>
        /// 接続/切断コマンド
        /// </summary>
        public ReactiveCommand ConnectCommand { get; }

        /// <summary>
        /// モニタリング開始/停止コマンド
        /// </summary>
        public ReactiveCommand MonitorCommand { get; }

        /// <summary>
        /// 手動送信コマンド
        /// </summary>
        public ReactiveCommand ManualSendCommand { get; }

        /// <summary>
        /// ログクリアコマンド
        /// </summary>
        public ReactiveCommand ClearLogsCommand { get; }

        /// <summary>
        /// ログエクスポートコマンド
        /// </summary>
        public ReactiveCommand ExportLogsCommand { get; }

        #endregion

        public MainWindowViewModel()
        {
            // プロパティ初期化
            Title = new ReactivePropertySlim<string>("ジャッキ通信間隔テスター").AddTo(_disposables);
            SelectedPort = new ReactivePropertySlim<string?>().AddTo(_disposables);
            BaudRate = new ReactivePropertySlim<int>(9600).AddTo(_disposables);
            IntervalMs = new ReactivePropertySlim<int>(100).AddTo(_disposables);
            IsConnected = new ReactivePropertySlim<bool>(false).AddTo(_disposables);
            IsMonitoring = new ReactivePropertySlim<bool>(false).AddTo(_disposables);
            SendCommand = new ReactivePropertySlim<string>("@SR").AddTo(_disposables);
            StatusMessage = new ReactivePropertySlim<string>("準備完了").AddTo(_disposables);
            SuccessCount = new ReactivePropertySlim<int>(0).AddTo(_disposables);
            CorruptionCount = new ReactivePropertySlim<int>(0).AddTo(_disposables);
            SuccessRate = new ReactivePropertySlim<string>("0.0").AddTo(_disposables);

            // コマンド初期化
            RefreshPortsCommand = new ReactiveCommand().AddTo(_disposables);
            RefreshPortsCommand.Subscribe(_ => RefreshPorts());

            ConnectCommand = new ReactiveCommand().AddTo(_disposables);
            ConnectCommand.Subscribe(_ => ToggleConnection());

            MonitorCommand = IsConnected.ToReactiveCommand().AddTo(_disposables);
            MonitorCommand.Subscribe(_ => ToggleMonitoring());

            ManualSendCommand = IsConnected.ToReactiveCommand().AddTo(_disposables);
            ManualSendCommand.Subscribe(_ => SendManually());

            ClearLogsCommand = new ReactiveCommand().AddTo(_disposables);
            ClearLogsCommand.Subscribe(_ => ClearLogs());

            ExportLogsCommand = new ReactiveCommand().AddTo(_disposables);
            ExportLogsCommand.Subscribe(_ => ExportLogs());

            // イベントハンドラ設定
            _serialClient.DataReceived += OnDataReceived;
            _serialClient.ErrorOccurred += OnErrorOccurred;

            // 間隔変更時の処理
            IntervalMs.Subscribe(interval =>
            {
                try
                {
                    _monitorService.SetInterval(interval);
                }
                catch (Exception ex)
                {
                    StatusMessage.Value = $"間隔設定エラー: {ex.Message}";
                }
            });

            // 初期化
            RefreshPorts();
        }

        private void RefreshPorts()
        {
            AvailablePorts.Clear();
            var ports = SerialClient.GetAvailablePorts();
            foreach (var port in ports)
            {
                AvailablePorts.Add(port);
            }

            if (AvailablePorts.Count > 0 && SelectedPort.Value == null)
            {
                SelectedPort.Value = AvailablePorts[0];
            }

            StatusMessage.Value = $"{ports.Length}個のポートを検出しました";
        }

        private void ToggleConnection()
        {
            if (IsConnected.Value)
            {
                // 切断処理
                if (IsMonitoring.Value)
                {
                    ToggleMonitoring(); // モニタリング停止
                }

                _serialClient.Disconnect();
                IsConnected.Value = false;
                StatusMessage.Value = "切断しました";
            }
            else
            {
                // 接続処理
                if (string.IsNullOrEmpty(SelectedPort.Value))
                {
                    StatusMessage.Value = "ポートを選択してください";
                    return;
                }

                if (_serialClient.Connect(SelectedPort.Value, BaudRate.Value))
                {
                    IsConnected.Value = true;
                    StatusMessage.Value = $"{SelectedPort.Value}に接続しました";
                }
                else
                {
                    StatusMessage.Value = "接続に失敗しました";
                }
            }
        }

        private void ToggleMonitoring()
        {
            if (IsMonitoring.Value)
            {
                // モニタリング停止
                _monitorService.Stop();
                IsMonitoring.Value = false;
                StatusMessage.Value = "モニタリングを停止しました";
            }
            else
            {
                // モニタリング開始
                _monitorService.Start(() =>
                {
                    _responseStopwatch.Restart();
                    _lastReceivedData = string.Empty;
                    _serialClient.Send(SendCommand.Value);
                });

                IsMonitoring.Value = true;
                StatusMessage.Value = $"モニタリングを開始しました（間隔: {IntervalMs.Value}ms）";
            }
        }

        private void SendManually()
        {
            _responseStopwatch.Restart();
            _lastReceivedData = string.Empty;
            _serialClient.Send(SendCommand.Value);
            StatusMessage.Value = $"送信: {SendCommand.Value}";
        }

        private void OnDataReceived(object? sender, string data)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                _responseStopwatch.Stop();
                _lastReceivedData += data;

                // 改行を含む場合は1つの応答とみなす
                if (_lastReceivedData.Contains('\n') || _lastReceivedData.Contains('\r'))
                {
                    var log = new CommunicationLog
                    {
                        Timestamp = DateTime.Now,
                        SentData = SendCommand.Value,
                        ReceivedData = _lastReceivedData.Trim(),
                        IsCorrupted = CorruptionDetector.IsCorrupted(_lastReceivedData),
                        ResponseTimeMs = _responseStopwatch.Elapsed.TotalMilliseconds,
                        IntervalMs = IntervalMs.Value
                    };

                    CommunicationLogs.Insert(0, log);

                    // ログが多すぎる場合は古いものを削除
                    while (CommunicationLogs.Count > 1000)
                    {
                        CommunicationLogs.RemoveAt(CommunicationLogs.Count - 1);
                    }

                    // 統計更新
                    if (log.IsCorrupted)
                    {
                        CorruptionCount.Value++;
                    }
                    else
                    {
                        SuccessCount.Value++;
                    }

                    UpdateSuccessRate();
                    _lastReceivedData = string.Empty;
                }
            });
        }

        private void OnErrorOccurred(object? sender, string error)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                StatusMessage.Value = error;
            });
        }

        private void UpdateSuccessRate()
        {
            int total = SuccessCount.Value + CorruptionCount.Value;
            if (total > 0)
            {
                double rate = (double)SuccessCount.Value / total * 100.0;
                SuccessRate.Value = rate.ToString("F1");
            }
            else
            {
                SuccessRate.Value = "0.0";
            }
        }

        private void ClearLogs()
        {
            CommunicationLogs.Clear();
            SuccessCount.Value = 0;
            CorruptionCount.Value = 0;
            SuccessRate.Value = "0.0";
            StatusMessage.Value = "ログをクリアしました";
        }

        private void ExportLogs()
        {
            try
            {
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var filename = $"communication_log_{timestamp}.csv";
                var filepath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), filename);

                using (var writer = new System.IO.StreamWriter(filepath, false, System.Text.Encoding.UTF8))
                {
                    // ヘッダー
                    writer.WriteLine("タイムスタンプ,送信データ,受信データ,文字化け,応答時間(ms),通信間隔(ms)");

                    // データ
                    foreach (var log in CommunicationLogs.Reverse())
                    {
                        writer.WriteLine($"{log.Timestamp:yyyy/MM/dd HH:mm:ss.fff},{log.SentData},{log.ReceivedData.Replace(",", "｜")},{log.IsCorrupted},{log.ResponseTimeMs:F1},{log.IntervalMs}");
                    }
                }

                StatusMessage.Value = $"ログをエクスポートしました: {filename}";
            }
            catch (Exception ex)
            {
                StatusMessage.Value = $"エクスポートエラー: {ex.Message}";
            }
        }

        public void Dispose()
        {
            _monitorService?.Dispose();
            _serialClient?.Dispose();
            _disposables.Dispose();
        }
    }
}
