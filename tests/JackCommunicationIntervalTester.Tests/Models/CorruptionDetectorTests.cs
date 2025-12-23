using JackCommunicationIntervalTester.Core.Models;
using Xunit;

namespace JackCommunicationIntervalTester.Tests.Models
{
    public class CorruptionDetectorTests
    {
        [Fact]
        public void IsCorrupted_WithValidResponse_ReturnsFalse()
        {
            // Arrange
            string validResponse = "+123.45\r\n";

            // Act
            bool result = CorruptionDetector.IsCorrupted(validResponse);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsCorrupted_WithEmptyString_ReturnsTrue()
        {
            // Arrange
            string emptyResponse = "";

            // Act
            bool result = CorruptionDetector.IsCorrupted(emptyResponse);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsCorrupted_WithNullString_ReturnsTrue()
        {
            // Arrange
            string? nullResponse = null;

            // Act
            bool result = CorruptionDetector.IsCorrupted(nullResponse!);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsCorrupted_WithControlCharacters_ReturnsTrue()
        {
            // Arrange
            string corruptedResponse = "ABC\x01DEF";

            // Act
            bool result = CorruptionDetector.IsCorrupted(corruptedResponse);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsCorrupted_WithReplacementCharacter_ReturnsTrue()
        {
            // Arrange
            string corruptedResponse = "ABC\uFFFDDEF";

            // Act
            bool result = CorruptionDetector.IsCorrupted(corruptedResponse);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValidSRResponse_WithValidData_ReturnsTrue()
        {
            // Arrange
            string validResponse = "+123.45";

            // Act
            bool result = CorruptionDetector.IsValidSRResponse(validResponse);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsValidSRResponse_WithEmptyString_ReturnsFalse()
        {
            // Arrange
            string emptyResponse = "";

            // Act
            bool result = CorruptionDetector.IsValidSRResponse(emptyResponse);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValidSRResponse_WithWhitespaceOnly_ReturnsFalse()
        {
            // Arrange
            string whitespaceResponse = "   ";

            // Act
            bool result = CorruptionDetector.IsValidSRResponse(whitespaceResponse);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void IsValidSRResponse_WithTooShortData_ReturnsFalse()
        {
            // Arrange
            string shortResponse = "AB";

            // Act
            bool result = CorruptionDetector.IsValidSRResponse(shortResponse);

            // Assert
            Assert.False(result);
        }
    }
}
