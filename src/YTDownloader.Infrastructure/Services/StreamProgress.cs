using YTDownloader.Application.Abstractions;

namespace YTDownloader.Infrastructure.Services;

// Maps one stream's 0-1 progress onto the bytes of the whole item, which may span several streams.
// Progress<T> posts to the thread pool, so reports could arrive late or out of order; this reports inline.
internal sealed class StreamProgress(IDownloadReporter reporter, long offsetBytes, long streamBytes, long totalBytes)
    : IProgress<double>
{
    public static StreamProgress Whole(IDownloadReporter reporter, long bytes) => new(reporter, 0, bytes, bytes);

    public void Report(double value) =>
        reporter.Progress(offsetBytes + (long)(streamBytes * Math.Clamp(value, 0, 1)), totalBytes);
}
