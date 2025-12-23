using System.IO.Ports;
using System.Text;

namespace JackCommunicationIntervalTester.Core.Models
{
    /// <summary>
    /// シリアルポート通信クライアント
    /// </summary>
    public class SerialClient : IDisposable
    {
        private const string EncodingName = "shift_jis";
        private static readonly Encoding ShiftJisEncoding;

        private SerialPort? _serialPort;
        private readonly object _lock = new();
        private bool _disposed = false;

        /// <summary>
        /// 受信データイベント
        /// </summary>
        public event EventHandler<string>? DataReceived;

        /// <summary>
        /// エラーイベント
        /// </summary>
        public event EventHandler<string>? ErrorOccurred;

        /// <summary>
        /// 接続状態
        /// </summary>
        public bool IsConnected => _serialPort?.IsOpen ?? false;

        static SerialClient()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            ShiftJisEncoding = Encoding.GetEncoding(EncodingName);
        }

        /// <summary>
        /// シリアルポートに接続
        /// </summary>
        /// <param name="portName">ポート名（例：COM1）</param>
        /// <param name="baudRate">ボーレート（デフォルト：9600）</param>
        /// <returns>接続成功時true</returns>
        public bool Connect(string portName, int baudRate = 9600)
        {
            lock (_lock)
            {
                if (IsConnected)
                {
                    return true;
                }

                try
                {
                    _serialPort = new SerialPort(portName, baudRate)
                    {
                        DataBits = 8,
                        Parity = Parity.None,
                        StopBits = StopBits.One,
                        Encoding = ShiftJisEncoding,
                        ReadTimeout = 1000,
                        WriteTimeout = 1000
                    };

                    _serialPort.DataReceived += OnDataReceived;
                    _serialPort.ErrorReceived += OnErrorReceived;
                    _serialPort.Open();
                    return true;
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"接続エラー: {ex.Message}");
                    Cleanup();
                    return false;
                }
            }
        }

        /// <summary>
        /// データ送信
        /// </summary>
        /// <param name="data">送信データ</param>
        public void Send(string data)
        {
            lock (_lock)
            {
                if (!IsConnected || _serialPort == null)
                {
                    ErrorOccurred?.Invoke(this, "送信エラー: ポートが開いていません");
                    return;
                }

                try
                {
                    _serialPort.WriteLine(data);
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"送信エラー: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 切断
        /// </summary>
        public void Disconnect()
        {
            lock (_lock)
            {
                Cleanup();
            }
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_serialPort == null || !_serialPort.IsOpen) return;

            try
            {
                string data = _serialPort.ReadExisting();
                if (!string.IsNullOrEmpty(data))
                {
                    DataReceived?.Invoke(this, data);
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"受信エラー: {ex.Message}");
            }
        }

        private void OnErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            ErrorOccurred?.Invoke(this, $"シリアルポートエラー: {e.EventType}");
        }

        private void Cleanup()
        {
            if (_serialPort != null)
            {
                if (_serialPort.IsOpen)
                {
                    try
                    {
                        _serialPort.Close();
                    }
                    catch
                    {
                        // 無視
                    }
                }

                _serialPort.DataReceived -= OnDataReceived;
                _serialPort.ErrorReceived -= OnErrorReceived;
                _serialPort.Dispose();
                _serialPort = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            Cleanup();
            _disposed = true;
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 利用可能なCOMポート一覧を取得
        /// </summary>
        public static string[] GetAvailablePorts()
        {
            return SerialPort.GetPortNames();
        }
    }
}
