using Xunit;
using YTDownloader.Application.Abstractions;
using YTDownloader.Infrastructure.Services;

namespace YTDownloader.Infrastructure.Tests;

public sealed class StreamProgressTests
{
    [Fact]
    public void Report_OnASecondStream_AddsItsOffsetToTheItemTotal()
    {
        var reporter = new RecordingReporter();

        new StreamProgress(reporter, offsetBytes: 300, streamBytes: 100, totalBytes: 400).Report(0.5);

        Assert.Equal((350L, 400L), Assert.Single(reporter.Reports));
    }

    [Fact]
    public void Whole_ReportsTheStreamAsTheEntireItem()
    {
        var reporter = new RecordingReporter();

        StreamProgress.Whole(reporter, 1_000).Report(0.25);

        Assert.Equal((250L, 1_000L), Assert.Single(reporter.Reports));
    }

    [Theory]
    [InlineData(-0.5, 0)]
    [InlineData(1.5, 100)]
    public void Report_ClampsValuesOutsideZeroToOne(double value, long expectedBytes)
    {
        var reporter = new RecordingReporter();

        StreamProgress.Whole(reporter, 100).Report(value);

        Assert.Equal((expectedBytes, 100L), Assert.Single(reporter.Reports));
    }

    private sealed class RecordingReporter : IDownloadReporter
    {
        public List<(long Received, long Total)> Reports { get; } = [];

        public void Progress(long bytesReceived, long totalBytes) => Reports.Add((bytesReceived, totalBytes));
        public void Started(string fileName) { }
        public void Converting() { }
        public void Completed(string fileName, long fileSizeBytes) { }
        public void Failed(string videoId, string message) { }
        public void Warning(string message) { }
    }
}
