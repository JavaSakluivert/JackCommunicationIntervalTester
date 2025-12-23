using System.Text.RegularExpressions;

namespace JackCommunicationIntervalTester.Core.Models
{
    /// <summary>
    /// 通信ログエントリ
    /// </summary>
    public class CommunicationLog
    {
        /// <summary>
        /// タイムスタンプ
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// 送信データ
        /// </summary>
        public string SentData { get; set; } = string.Empty;

        /// <summary>
        /// 受信データ
        /// </summary>
        public string ReceivedData { get; set; } = string.Empty;

        /// <summary>
        /// 文字化けフラグ
        /// </summary>
        public bool IsCorrupted { get; set; }

        /// <summary>
        /// 応答時間（ミリ秒）
        /// </summary>
        public double ResponseTimeMs { get; set; }

        /// <summary>
        /// 通信間隔（ミリ秒）
        /// </summary>
        public int IntervalMs { get; set; }

        /// <summary>
        /// ログ文字列表現
        /// </summary>
        public override string ToString()
        {
            var status = IsCorrupted ? "[文字化け]" : "[正常]";
            return $"{Timestamp:HH:mm:ss.fff} {status} 間隔:{IntervalMs}ms 応答:{ResponseTimeMs:F1}ms 送信:{SentData} 受信:{ReceivedData}";
        }
    }

    /// <summary>
    /// 文字化け検出器
    /// </summary>
    public static class CorruptionDetector
    {
        // @SRコマンドの期待される応答フォーマット（例：数値を含む応答）
        // 実際のジャッキ制御機器の応答フォーマットに合わせて調整してください
        private static readonly Regex ValidResponsePattern = new Regex(@"^[\x20-\x7E\r\n]+$", RegexOptions.Compiled);

        /// <summary>
        /// 受信データが文字化けしているかを判定
        /// </summary>
        /// <param name="receivedData">受信データ</param>
        /// <returns>文字化けしている場合true</returns>
        public static bool IsCorrupted(string receivedData)
        {
            if (string.IsNullOrEmpty(receivedData))
            {
                return true; // 空の応答は異常とみなす
            }

            // 制御文字（0x00-0x1F、ただし\r\nを除く）が含まれているかチェック
            if (receivedData.Any(c => c < 0x20 && c != '\r' && c != '\n'))
            {
                return true;
            }

            // 0x7F以上の文字（日本語やその他の拡張文字）が含まれている場合
            // Shift_JISで有効な範囲外の文字が含まれているかチェック
            if (receivedData.Any(c => c == 0xFFFD)) // 置換文字（�）が含まれている
            {
                return true;
            }

            // 通常は印字可能なASCII文字のみで構成されることを期待
            // 実際の機器の応答フォーマットに応じて調整が必要
            if (!ValidResponsePattern.IsMatch(receivedData))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// @SRコマンドの期待される応答かどうかを判定
        /// </summary>
        /// <param name="receivedData">受信データ</param>
        /// <returns>期待される応答の場合true</returns>
        public static bool IsValidSRResponse(string receivedData)
        {
            if (string.IsNullOrWhiteSpace(receivedData))
            {
                return false;
            }

            // 文字化けチェック
            if (IsCorrupted(receivedData))
            {
                return false;
            }

            // @SRコマンドの応答は通常、数値データを含む
            // 実際の機器の応答フォーマットに合わせて調整してください
            // 例: "+000.00" のような形式を期待
            var trimmed = receivedData.Trim();

            // 最低限の長さチェック
            if (trimmed.Length < 3)
            {
                return false;
            }

            return true;
        }
    }
}
