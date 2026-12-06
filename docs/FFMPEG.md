# Install FFmpeg

[Back to the README](../README.md)

The console checks for `ffmpeg` on `PATH` at startup. It uses `libmp3lame` for MP3, `aac` when combining separate streams into an MP4, and `libx264` when the selected video stream comes from a container other than MP4.

## Windows

1. Choose a Windows build from the [FFmpeg downloads page](https://ffmpeg.org/download.html#build-windows). Extract the archive to a folder you can keep, such as `C:\Tools\ffmpeg`.
2. Find the directory containing `ffmpeg.exe`, usually the extracted build's `bin` folder.
3. Search Windows for **Edit environment variables for your account**. Under **User variables**, edit **Path** and add the directory from step 2, such as `C:\Tools\ffmpeg\bin`.
4. Open a new PowerShell window. If you launch the downloader from an IDE terminal, restart the IDE as well so it picks up the updated PATH.

## macOS

If you use Homebrew, install its FFmpeg formula. [Homebrew FFmpeg formula](https://formulae.brew.sh/formula/ffmpeg)

```sh
brew install ffmpeg
```

## Linux

On Debian or Ubuntu, install FFmpeg with APT. For other distributions, use a package or build listed by FFmpeg. [FFmpeg Linux packages](https://ffmpeg.org/download.html#build-linux)

```sh
sudo apt update
sudo apt install ffmpeg
```

## Verify the installation

Run these commands in the terminal you will use to launch the downloader.

```sh
ffmpeg -version
ffmpeg -encoders
```

Look for `libmp3lame`, `aac`, and `libx264` in the encoder list. If `ffmpeg -version` fails, check that the executable's directory is on PATH. If a required encoder is missing, switch to a build that provides it. On Windows, `Get-Command ffmpeg` shows which executable PowerShell finds. On macOS or Linux, use `command -v ffmpeg`.
