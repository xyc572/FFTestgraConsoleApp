using System.Diagnostics;
using System.Text;

namespace FFTestgraConsoleApp
{
    public class SimpleRecorder : IDisposable
    {
        private Process ffmpegProcess;
        private Process ffplayProcess;
        private string ffmpegPath;
        private CancellationTokenSource previewCts;

        public bool IsRecording { get; private set; }

        public SimpleRecorder()
        {
            // 查找ffmpeg.exe
            ffmpegPath = FindFFmpeg();
            if (string.IsNullOrEmpty(ffmpegPath))
            {
                Log.Info("请将ffmpeg.exe放在程序目录的ffmpeg文件夹中");
                throw new FileNotFoundException("ffmpeg.exe未找到");
            }
            Log.Info($"找到FFmpeg: {ffmpegPath}");

            // 确保录制的目录存在
            EnsureRecordingDirectory();
        }

        private void EnsureRecordingDirectory()
        {
            string recordingsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                "CameraRecordings"
            );

            if (!Directory.Exists(recordingsDir))
            {
                Directory.CreateDirectory(recordingsDir);
                Log.Info($"创建录制目录: {recordingsDir}");
            }
        }

        private string FindFFmpeg()
        {
            // 先检查当前目录的ffmpeg文件夹
            string path1 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe");
            if (File.Exists(path1)) return path1;

            // 检查当前目录
            string path2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
            if (File.Exists(path2)) return path2;

            // 检查环境变量PATH
            try
            {
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    var paths = pathEnv.Split(Path.PathSeparator);
                    foreach (var path in paths)
                    {
                        var fullPath = Path.Combine(path, "ffmpeg.exe");
                        if (File.Exists(fullPath)) return fullPath;
                    }
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// 查找ffplay.exe
        /// </summary>
        private string FindFFplay()
        {
            // 1. 检查ffmpeg同级目录
            string ffmpegDir = Path.GetDirectoryName(ffmpegPath);
            string path1 = Path.Combine(ffmpegDir, "ffplay.exe");
            if (File.Exists(path1)) return path1;

            // 2. 检查程序根目录的ffmpeg文件夹
            string path2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffplay.exe");
            if (File.Exists(path2)) return path2;

            // 3. 检查程序根目录
            string path3 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffplay.exe");
            if (File.Exists(path3)) return path3;

            // 4. 检查环境变量PATH
            try
            {
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    var paths = pathEnv.Split(Path.PathSeparator);
                    foreach (var path in paths)
                    {
                        var fullPath = Path.Combine(path, "ffplay.exe");
                        if (File.Exists(fullPath)) return fullPath;
                    }
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// 测试FFmpeg是否工作
        /// </summary>
        public bool TestFFmpeg()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = "-version",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                Log.Info($"FFmpeg测试: {output.Split('\n')[0]}");
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Log.Info($"FFmpeg测试失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取可用的摄像头列表
        /// </summary>
        public List<string> GetAvailableCameras()
        {
            var cameras = new List<string>();
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = "-list_devices true -f dshow -i dummy",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                StringBuilder errorOutput = new StringBuilder();
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorOutput.AppendLine(e.Data);
                        if (e.Data.Contains("\"") && e.Data.Contains("video") && !e.Data.Contains("dummy"))
                        {
                            // 提取摄像头名称
                            var start = e.Data.IndexOf("\"") + 1;
                            var end = e.Data.LastIndexOf("\"");
                            if (start > 0 && end > start)
                            {
                                var cameraName = e.Data.Substring(start, end - start);
                                if (!cameras.Contains(cameraName))
                                {
                                    cameras.Add(cameraName);
                                }
                            }
                        }
                    }
                };

                process.Start();
                process.BeginErrorReadLine();
                process.WaitForExit(3000);

                if (cameras.Count == 0)
                {
                    Log.Info("未找到摄像头设备，将尝试默认设备");
                    Log.Info($"FFmpeg输出:\n{errorOutput}");
                    cameras.Add("USB 4K Camera");
                }
            }
            catch (Exception ex)
            {
                Log.Info($"获取摄像头列表失败: {ex.Message}");
                cameras.Add("USB 4K Camera");
            }

            return cameras;
        }

        /// <summary>
        /// 优化后的录制方法
        /// </summary>
        public async Task RecordCamera(string cameraName = null, int durationSeconds = 10)
        {
            if (IsRecording)
            {
                Log.Info("已经在录制中");
                return;
            }

            try
            {
                IsRecording = true;

                // 如果没有指定摄像头名称，使用默认
                if (string.IsNullOrEmpty(cameraName))
                {
                    var cameras = GetAvailableCameras();
                    cameraName = cameras.FirstOrDefault() ?? "USB 4K Camera";
                    Log.Info($"使用摄像头: {cameraName}");
                }

                // 生成输出文件名
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string outputFile = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "CameraRecordings",
                    $"camera_{timestamp}.mp4"
                );

                Log.Info($"开始录制摄像头: {cameraName}");
                Log.Info($"输出文件: {outputFile}");

                // 优化的FFmpeg参数
                string arguments = $"-f dshow " +
                                 $"-rtbufsize 100M " +
                                 $"-video_size 1280x720 " +
                                 $"-framerate 30 " +
                                 $"-i video=\"{cameraName}\" " +
                                 $"-t {durationSeconds} " +
                                 $"-c:v libx264 " +
                                 $"-preset superfast " +
                                 $"-pix_fmt yuv420p " +
                                 $"-vf \"format=yuv420p\" " +
                                 $"-movflags +faststart " +
                                 $"-y \"{outputFile}\"";

                Log.Info($"FFmpeg命令: {ffmpegPath} {arguments}");

                ffmpegProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        RedirectStandardInput = true,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                // 进程退出事件
                ffmpegProcess.Exited += (sender, e) =>
                {
                    Log.Info($"FFmpeg进程退出，退出码: {ffmpegProcess.ExitCode}");
                    IsRecording = false;
                };

                ffmpegProcess.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Log.Info(e.Data);
                    }
                };

                ffmpegProcess.Start();
                ffmpegProcess.BeginErrorReadLine();

                // 等待录制完成，但有超时
                await Task.Run(() =>
                {
                    if (!ffmpegProcess.WaitForExit((durationSeconds + 5) * 1000))
                    {
                        Log.Info("录制超时，强制终止");
                        ffmpegProcess.Kill();
                    }
                });

                // 检查文件
                if (File.Exists(outputFile))
                {
                    var fileInfo = new FileInfo(outputFile);
                    Log.Info($"录制完成！文件大小: {FormatFileSize(fileInfo.Length)}");

                    if (fileInfo.Length > 1024)
                    {
                        Log.Info("✓ 视频文件创建成功");
                        try
                        {
                            Process.Start("explorer.exe", $"/select,\"{outputFile}\"");
                        }
                        catch (Exception ex)
                        {
                            Log.Info($"无法打开文件浏览器: {ex.Message}");
                        }
                    }
                    else
                    {
                        Log.Info("警告：视频文件可能不完整");
                    }
                }
                else
                {
                    Log.Info("录制失败：文件未生成");
                }
            }
            catch (Exception ex)
            {
                Log.Info($"录制出错: {ex.Message}");
            }
            finally
            {
                IsRecording = false;
                CleanupFFmpegProcess();
            }
        }

        /// <summary>
        /// 高清录制方法
        /// </summary>
        public async Task RecordHighQuality(string cameraName = null, int durationSeconds = 10)
        {
            if (IsRecording)
            {
                Log.Info("已经在录制中");
                return;
            }

            try
            {
                IsRecording = true;

                if (string.IsNullOrEmpty(cameraName))
                {
                    var cameras = GetAvailableCameras();
                    cameraName = cameras.FirstOrDefault() ?? "USB 4K Camera";
                    Log.Info($"使用摄像头: {cameraName}");
                }

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string outputFile = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "CameraRecordings",
                    $"camera_hq_{timestamp}.mp4"
                );

                Log.Info($"开始高质量录制摄像头: {cameraName}");
                Log.Info($"输出文件: {outputFile}");

                // 高质量FFmpeg参数
                string arguments = $"-f dshow " +
                                 $"-rtbufsize 200M " +
                                 $"-video_size 1920x1080 " +
                                 $"-framerate 60 " +
                                 $"-i video=\"{cameraName}\" " +
                                 $"-t {durationSeconds} " +
                                 $"-c:v libx264 " +
                                 $"-preset slow " +
                                 $"-crf 18 " +
                                 $"-pix_fmt yuv420p " +
                                 $"-vf \"format=yuv420p\" " +
                                 $"-movflags +faststart " +
                                 $"-y \"{outputFile}\"";

                Log.Info($"FFmpeg命令: {ffmpegPath} {arguments}");

                ffmpegProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        RedirectStandardInput = true,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                ffmpegProcess.Exited += (sender, e) =>
                {
                    Log.Info($"FFmpeg进程退出，退出码: {ffmpegProcess.ExitCode}");
                    IsRecording = false;
                };

                ffmpegProcess.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        Log.Info(e.Data);
                };

                ffmpegProcess.Start();
                ffmpegProcess.BeginErrorReadLine();

                await Task.Run(() =>
                {
                    if (!ffmpegProcess.WaitForExit((durationSeconds + 10) * 1000))
                    {
                        Log.Info("录制超时，强制终止");
                        ffmpegProcess.Kill();
                    }
                });

                if (File.Exists(outputFile))
                {
                    var fileInfo = new FileInfo(outputFile);
                    Log.Info($"高质量录制完成！文件大小: {FormatFileSize(fileInfo.Length)}");
                    try
                    {
                        Process.Start("explorer.exe", $"/select,\"{outputFile}\"");
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Log.Info($"高质量录制出错: {ex.Message}");
            }
            finally
            {
                IsRecording = false;
                CleanupFFmpegProcess();
            }
        }

        /// <summary>
        /// 屏幕录制
        /// </summary>
        public async Task RecordScreen(int durationSeconds = 10, int fps = 30)
        {
            if (IsRecording)
            {
                Log.Info("已经在录制中");
                return;
            }

            try
            {
                IsRecording = true;

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string outputFile = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "CameraRecordings",
                    $"screen_{timestamp}.mp4"
                );

                Log.Info($"开始屏幕录制到: {outputFile}");

                // 使用gdigrab录制屏幕
                string arguments = $"-f gdigrab " +
                                 $"-framerate {fps} " +
                                 $"-i desktop " +
                                 $"-t {durationSeconds} " +
                                 $"-c:v libx264 " +
                                 $"-preset ultrafast " +
                                 $"-pix_fmt yuv420p " +
                                 $"-y \"{outputFile}\"";

                Log.Info($"屏幕录制命令: {ffmpegPath} {arguments}");

                ffmpegProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegPath,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        RedirectStandardInput = true,
                        CreateNoWindow = true
                    }
                };

                ffmpegProcess.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        Log.Info(e.Data);
                };

                ffmpegProcess.Start();
                ffmpegProcess.BeginErrorReadLine();

                await Task.Run(() =>
                {
                    if (!ffmpegProcess.WaitForExit((durationSeconds + 5) * 1000))
                    {
                        Log.Info("屏幕录制超时，强制终止");
                        ffmpegProcess.Kill();
                    }
                });

                if (File.Exists(outputFile))
                {
                    var fileInfo = new FileInfo(outputFile);
                    Log.Info($"屏幕录制完成！文件大小: {FormatFileSize(fileInfo.Length)}");
                    try
                    {
                        Process.Start("explorer.exe", $"/select,\"{outputFile}\"");
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Log.Info($"屏幕录制出错: {ex.Message}");
            }
            finally
            {
                IsRecording = false;
                CleanupFFmpegProcess();
            }
        }

        /// <summary>
        /// 快速预览摄像头（5秒自动关闭）
        /// </summary>
        public async Task PreviewCamera(string cameraName = null, int autoCloseSeconds = 5)
        {
            await PreviewCameraInternal(cameraName, autoCloseSeconds, false);
        }

        /// <summary>
        /// 持续预览摄像头（手动关闭）
        /// </summary>
        public async Task PreviewCameraContinuous(string cameraName = null)
        {
            await PreviewCameraInternal(cameraName, 0, true);
        }

        /// <summary>
        /// 内部预览方法
        /// </summary>
        private async Task PreviewCameraInternal(string cameraName = null, int autoCloseSeconds = 0, bool continuous = false)
        {
            try
            {
                // 停止之前的预览
                StopPreview();

                if (string.IsNullOrEmpty(cameraName))
                {
                    var cameras = GetAvailableCameras();
                    cameraName = cameras.FirstOrDefault() ?? "USB 4K Camera";
                }

                string ffplayPath = FindFFplay();
                if (!File.Exists(ffplayPath))
                {
                    Log.Info("ffplay.exe未找到，无法预览摄像头");
                    return;
                }

                Log.Info($"开始预览摄像头: {cameraName}");

                // 构建ffplay命令 - 只设置高度，宽度自动调整
                string arguments = $"-f dshow " +
                                 $"-i video=\"{cameraName}\" " +
                                 $"-vf \"scale=-2:480,drawtext=text='{cameraName}':fontcolor=white:fontsize=12:box=1:boxcolor=black@0.5:x=5:y=5\" " +
                                 $"-window_title \"摄像头预览 - {cameraName}\" " +
                                 $"-noborder";

                if (!continuous)
                {
                    arguments += $" -t {autoCloseSeconds}";
                }

                Log.Info($"ffplay命令: {ffplayPath} {arguments}");

                previewCts = new CancellationTokenSource();
                ffplayProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffplayPath,
                        Arguments = arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    },
                    EnableRaisingEvents = true
                };

                ffplayProcess.Exited += (sender, e) =>
                {
                    Log.Info("预览窗口已关闭");
                    previewCts?.Cancel();
                };

                ffplayProcess.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Log.Info($"[ffplay] {e.Data}");
                    }
                };

                ffplayProcess.Start();
                ffplayProcess.BeginErrorReadLine();

                // 等待窗口启动
                await Task.Delay(1000);

                if (continuous)
                {
                    Log.Info("预览已启动，按任意键关闭...");

                    // 等待用户按键或进程退出
                    var userInputTask = Task.Run(async () =>
                    {
                        while (!previewCts.Token.IsCancellationRequested)
                        {
                            if (Console.KeyAvailable)
                            {
                                Console.ReadKey(true);
                                previewCts.Cancel();
                                break;
                            }
                            await Task.Delay(100);
                        }
                    });

                    try
                    {
                        await Task.Delay(Timeout.Infinite, previewCts.Token);
                    }
                    catch (TaskCanceledException) { }

                    StopPreview();
                }
                else
                {
                    Log.Info($"预览将在 {autoCloseSeconds} 秒后自动关闭...");
                    await Task.Delay(autoCloseSeconds * 1000);
                    StopPreview();
                }
            }
            catch (Exception ex)
            {
                Log.Info($"预览出错: {ex.Message}");
                StopPreview();
            }
        }

        /// <summary>
        /// 停止预览
        /// </summary>
        public void StopPreview()
        {
            if (ffplayProcess != null && !ffplayProcess.HasExited)
            {
                try
                {
                    // 尝试关闭主窗口
                    ffplayProcess.CloseMainWindow();
                    Thread.Sleep(200);

                    if (!ffplayProcess.HasExited)
                    {
                        ffplayProcess.Kill();
                    }
                    Log.Info("已停止预览");
                }
                catch (Exception ex)
                {
                    Log.Info($"停止预览时出错: {ex.Message}");
                }
                finally
                {
                    ffplayProcess?.Dispose();
                    ffplayProcess = null;
                }
            }

            previewCts?.Cancel();
            previewCts?.Dispose();
            previewCts = null;
        }

        /// <summary>
        /// 停止录制
        /// </summary>
        public void StopRecording()
        {
            if (IsRecording && ffmpegProcess != null && !ffmpegProcess.HasExited)
            {
                try
                {
                    ffmpegProcess.StandardInput.WriteLine("q");
                    Log.Info("已发送停止信号");

                    if (!ffmpegProcess.WaitForExit(3000))
                    {
                        ffmpegProcess.Kill();
                        Log.Info("进程无响应，已强制终止");
                    }
                }
                catch (Exception ex)
                {
                    Log.Info($"停止录制时出错: {ex.Message}");
                    CleanupFFmpegProcess();
                }
                finally
                {
                    IsRecording = false;
                }
            }
        }

        /// <summary>
        /// 清理FFmpeg进程
        /// </summary>
        private void CleanupFFmpegProcess()
        {
            if (ffmpegProcess != null)
            {
                if (!ffmpegProcess.HasExited)
                {
                    try { ffmpegProcess.Kill(); } catch { }
                }
                ffmpegProcess.Dispose();
                ffmpegProcess = null;
            }
        }

        /// <summary>
        /// 格式化文件大小
        /// </summary>
        private string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024.0):F1} MB";
            return $"{bytes / (1024.0 * 1024.0 * 1024.0):F1} GB";
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            StopRecording();
            StopPreview();
            CleanupFFmpegProcess();
            previewCts?.Dispose();
        }
    }
}