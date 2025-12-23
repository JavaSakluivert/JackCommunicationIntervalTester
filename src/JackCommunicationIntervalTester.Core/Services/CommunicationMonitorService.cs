using System.Diagnostics;

namespace JackCommunicationIntervalTester.Core.Services
{
    /// <summary>
    /// 通信モニタリングサービス
    /// 定期的に@SRコマンドを送信し、応答を記録する
    /// </summary>
    public class CommunicationMonitorService : IDisposable
    {
        private PeriodicTimer? _timer;
        private CancellationTokenSource? _cts;
        private Task? _monitorTask;
        private readonly object _lock = new();
        private bool _disposed = false;

        private int _intervalMs = 100;

        /// <summary>
        /// モニタリング中かどうか
        /// </summary>
        public bool IsRunning => _monitorTask != null && !_monitorTask.IsCompleted;

        /// <summary>
        /// 現在の通信間隔（ミリ秒）
        /// </summary>
        public int CurrentInterval => _intervalMs;

        /// <summary>
        /// モニタリング更新イベント
        /// </summary>
        public event Action? OnMonitorUpdate;

        /// <summary>
        /// 通信間隔を設定
        /// </summary>
        /// <param name="intervalMs">間隔（ミリ秒）</param>
        public void SetInterval(int intervalMs)
        {
            if (intervalMs < 10 || intervalMs > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(intervalMs), "間隔は10ms～10000msの範囲で指定してください");
            }

            lock (_lock)
            {
                _intervalMs = intervalMs;

                // 実行中の場合はタイマーを再作成
                if (IsRunning && _timer != null)
                {
                    _timer.Dispose();
                    _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_intervalMs));
                }
            }
        }

        /// <summary>
        /// モニタリング開始
        /// </summary>
        /// <param name="monitorAction">モニタリング処理</param>
        public void Start(Func<Task> monitorAction)
        {
            lock (_lock)
            {
                if (IsRunning) return;

                _cts = new CancellationTokenSource();
                _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_intervalMs));
                _monitorTask = RunMonitorLoopAsync(monitorAction, _cts.Token);
            }
        }

        /// <summary>
        /// モニタリング開始（同期版）
        /// </summary>
        public void Start(Action monitorAction)
        {
            Start(() =>
            {
                monitorAction();
                return Task.CompletedTask;
            });
        }

        private async Task RunMonitorLoopAsync(Func<Task> monitorAction, CancellationToken token)
        {
            try
            {
                while (await _timer!.WaitForNextTickAsync(token))
                {
                    try
                    {
                        await monitorAction();
                        OnMonitorUpdate?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        // モニタリング処理のエラーは記録のみで継続
                        Debug.WriteLine($"Monitor error: {ex.Message}");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 正常終了
            }
        }

        /// <summary>
        /// モニタリング停止
        /// </summary>
        public async Task StopAsync()
        {
            lock (_lock)
            {
                if (!IsRunning) return;
                _cts?.Cancel();
            }

            if (_monitorTask != null)
            {
                try
                {
                    await _monitorTask;
                }
                catch (OperationCanceledException)
                {
                    // 正常終了
                }
            }

            CleanupResources();
        }

        /// <summary>
        /// モニタリング停止（同期版）
        /// </summary>
        public void Stop()
        {
            lock (_lock)
            {
                if (!IsRunning) return;
                _cts?.Cancel();
            }

            if (_monitorTask != null)
            {
                try
                {
                    _monitorTask.Wait(TimeSpan.FromSeconds(3));
                }
                catch (AggregateException)
                {
                    // キャンセルによる例外は無視
                }
            }

            CleanupResources();
        }

        private void CleanupResources()
        {
            _timer?.Dispose();
            _timer = null;
            _cts?.Dispose();
            _cts = null;
            _monitorTask = null;
        }

        public void Dispose()
        {
            if (_disposed) return;

            Stop();
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}
