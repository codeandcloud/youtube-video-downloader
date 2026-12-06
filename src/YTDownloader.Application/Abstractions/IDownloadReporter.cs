namespace YTDownloader.Application.Abstractions;

public interface IDownloadReporter
{
    void Started(string fileName);
    void Progress(long bytesReceived, long totalBytes);
    void Converting();
    void Completed(string fileName, long fileSizeBytes);
    void Failed(string videoId, string message);
    void Warning(string message);
}
