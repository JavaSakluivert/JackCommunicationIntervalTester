using JackCommunicationIntervalTester.Core.Services;
using Xunit;

namespace JackCommunicationIntervalTester.Tests.Services
{
    public class CommunicationMonitorServiceTests
    {
        [Fact]
        public void Constructor_InitializesCorrectly()
        {
            // Act
            using var service = new CommunicationMonitorService();

            // Assert
            Assert.False(service.IsRunning);
            Assert.Equal(100, service.CurrentInterval);
        }

        [Fact]
        public void SetInterval_ValidValue_UpdatesInterval()
        {
            // Arrange
            using var service = new CommunicationMonitorService();

            // Act
            service.SetInterval(200);

            // Assert
            Assert.Equal(200, service.CurrentInterval);
        }

        [Fact]
        public void SetInterval_TooSmallValue_ThrowsException()
        {
            // Arrange
            using var service = new CommunicationMonitorService();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => service.SetInterval(5));
        }

        [Fact]
        public void SetInterval_TooLargeValue_ThrowsException()
        {
            // Arrange
            using var service = new CommunicationMonitorService();

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => service.SetInterval(15000));
        }

        [Fact]
        public async Task Start_ExecutesMonitorAction()
        {
            // Arrange
            using var service = new CommunicationMonitorService();
            int executionCount = 0;
            var tcs = new TaskCompletionSource<bool>();

            // Act
            service.Start(() =>
            {
                executionCount++;
                if (executionCount >= 3)
                {
                    tcs.TrySetResult(true);
                }
            });

            // Wait for at least 3 executions
            await Task.WhenAny(tcs.Task, Task.Delay(5000));

            // Assert
            Assert.True(service.IsRunning);
            Assert.True(executionCount >= 3);

            // Cleanup
            await service.StopAsync();
        }

        [Fact]
        public async Task Stop_StopsMonitoring()
        {
            // Arrange
            using var service = new CommunicationMonitorService();
            service.Start(() => { });

            // Act
            await service.StopAsync();

            // Assert
            Assert.False(service.IsRunning);
        }

        [Fact]
        public void Dispose_StopsMonitoring()
        {
            // Arrange
            var service = new CommunicationMonitorService();
            service.Start(() => { });

            // Act
            service.Dispose();

            // Assert
            Assert.False(service.IsRunning);
        }
    }
}
