namespace FFTestgraConsoleApp
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.Title = "FFmpeg 摄像头录制工具";
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            try
            {
                // 删除旧日志（可选）
                Log.Delete();

                Console.WriteLine("正在初始化录制工具...");
                using (var recorder = new SimpleRecorder())
                {
                    // 测试FFmpeg
                    Console.WriteLine("测试FFmpeg...");
                    if (!recorder.TestFFmpeg())
                    {
                        Console.WriteLine("FFmpeg测试失败！请确保ffmpeg.exe可用。");
                        Console.WriteLine("按任意键退出...");
                        Console.ReadKey();
                        return;
                    }
                    Console.WriteLine("✓ FFmpeg测试通过\n");

                    // 显示主菜单
                    await ShowMainMenu(recorder);
                }
            }
            catch (FileNotFoundException ex)
            {
                Console.WriteLine($"错误: {ex.Message}");
                Console.WriteLine("请将ffmpeg.exe放在以下位置之一：");
                Console.WriteLine("1. 程序目录的ffmpeg文件夹中");
                Console.WriteLine("2. 程序根目录");
                Console.WriteLine("3. 系统PATH环境变量包含的目录中");
                Console.WriteLine("\n按任意键退出...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"程序出错: {ex.Message}");
                Console.WriteLine("按任意键退出...");
                Console.ReadKey();
            }
        }

        static async Task ShowMainMenu(SimpleRecorder recorder)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("╔══════════════════════════════════════════════╗");
                Console.WriteLine("║         FFmpeg 摄像头录制工具 v1.0         ║");
                Console.WriteLine("╠══════════════════════════════════════════════╣");
                Console.WriteLine("║  1. 📸 列出可用摄像头                      ║");
                Console.WriteLine("║  2. ⚡ 快速预览摄像头 (5秒自动关闭)         ║");
                Console.WriteLine("║  3. 📺 持续预览摄像头 (手动关闭)            ║");
                Console.WriteLine("║  4. 🎥 录制摄像头视频 (标准质量)           ║");
                Console.WriteLine("║  5. 🔥 录制摄像头视频 (高质量)             ║");
                Console.WriteLine("║  6. 💻 录制屏幕                            ║");
                Console.WriteLine("║  7. ⏹️  停止当前录制/预览                  ║");
                Console.WriteLine("║  0. 🚪 退出程序                            ║");
                Console.WriteLine("╚══════════════════════════════════════════════╝");
                Console.Write("\n请选择功能 (0-7): ");

                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        await ListCameras(recorder);
                        break;

                    case "2":
                        await QuickPreview(recorder);
                        break;

                    case "3":
                        await ContinuousPreview(recorder);
                        break;

                    case "4":
                        await RecordCamera(recorder, false);
                        break;

                    case "5":
                        await RecordCamera(recorder, true);
                        break;

                    case "6":
                        await RecordScreen(recorder);
                        break;

                    case "7":
                        StopAll(recorder);
                        break;

                    case "0":
                        Console.WriteLine("感谢使用，再见！");
                        return;

                    default:
                        Console.WriteLine("无效的选择，请重新输入");
                        break;
                }

                Console.WriteLine("\n按任意键返回主菜单...");
                Console.ReadKey();
            }
        }

        static async Task ListCameras(SimpleRecorder recorder)
        {
            Console.WriteLine("正在检测摄像头...");
            var cameras = recorder.GetAvailableCameras();

            Console.WriteLine($"\n检测到 {cameras.Count} 个摄像头:");
            Console.WriteLine(new string('═', 50));

            if (cameras.Count == 0)
            {
                Console.WriteLine("未找到摄像头设备！");
                Console.WriteLine("\n可能的原因：");
                Console.WriteLine("• 摄像头未连接");
                Console.WriteLine("• 摄像头驱动程序未安装");
                Console.WriteLine("• 摄像头被其他程序占用");
            }
            else
            {
                for (int i = 0; i < cameras.Count; i++)
                {
                    Console.WriteLine($"  [{i + 1}] {cameras[i]}");
                }
            }
        }

        static async Task QuickPreview(SimpleRecorder recorder)
        {
            Console.WriteLine("=== 快速预览摄像头 (5秒自动关闭) ===\n");

            var cameras = recorder.GetAvailableCameras();
            if (cameras.Count == 0)
            {
                Console.WriteLine("未找到摄像头设备！");
                return;
            }

            int selectedIndex = SelectCamera(cameras, "请选择要预览的摄像头");
            if (selectedIndex < 0) return;

            Console.WriteLine($"\n开始预览: {cameras[selectedIndex]}");
            Console.WriteLine("预览窗口将在5秒后自动关闭...\n");

            await recorder.PreviewCamera(cameras[selectedIndex], 5);
        }

        static async Task ContinuousPreview(SimpleRecorder recorder)
        {
            Console.WriteLine("=== 持续预览摄像头 (手动关闭) ===\n");

            var cameras = recorder.GetAvailableCameras();
            if (cameras.Count == 0)
            {
                Console.WriteLine("未找到摄像头设备！");
                return;
            }

            int selectedIndex = SelectCamera(cameras, "请选择要预览的摄像头");
            if (selectedIndex < 0) return;

            Console.WriteLine($"\n开始持续预览: {cameras[selectedIndex]}");
            Console.WriteLine("操作说明：");
            Console.WriteLine("• 在预览窗口中按任意键关闭");
            Console.WriteLine("• 或直接关闭预览窗口");
            Console.WriteLine("\n正在启动预览...\n");

            await recorder.PreviewCameraContinuous(cameras[selectedIndex]);
        }

        static async Task RecordCamera(SimpleRecorder recorder, bool highQuality)
        {
            string quality = highQuality ? "高质量" : "标准";
            Console.WriteLine($"=== {quality}录制摄像头 ===\n");

            var cameras = recorder.GetAvailableCameras();
            if (cameras.Count == 0)
            {
                Console.WriteLine("未找到摄像头设备！");
                return;
            }

            int selectedIndex = SelectCamera(cameras, $"请选择要{quality}录制的摄像头");
            if (selectedIndex < 0) return;

            Console.Write($"请输入录制时长(秒，默认10): ");
            if (!int.TryParse(Console.ReadLine(), out int duration) || duration <= 0)
            {
                duration = 10;
            }

            Console.WriteLine($"\n开始{quality}录制: {cameras[selectedIndex]}");
            Console.WriteLine($"录制时长: {duration}秒");
            Console.WriteLine("录制中...\n");

            if (highQuality)
            {
                await recorder.RecordHighQuality(cameras[selectedIndex], duration);
            }
            else
            {
                await recorder.RecordCamera(cameras[selectedIndex], duration);
            }

            Console.WriteLine("\n录制完成！文件保存在桌面\\CameraRecordings 文件夹中");
        }

        static async Task RecordScreen(SimpleRecorder recorder)
        {
            Console.WriteLine("=== 录制屏幕 ===\n");

            Console.Write("请输入录制时长(秒，默认10): ");
            if (!int.TryParse(Console.ReadLine(), out int duration) || duration <= 0)
            {
                duration = 10;
            }

            Console.Write("请输入帧率(默认30): ");
            if (!int.TryParse(Console.ReadLine(), out int fps) || fps <= 0)
            {
                fps = 30;
            }

            Console.WriteLine($"\n开始屏幕录制");
            Console.WriteLine($"录制时长: {duration}秒");
            Console.WriteLine($"帧率: {fps}fps");
            Console.WriteLine("录制中...\n");

            await recorder.RecordScreen(duration, fps);

            Console.WriteLine("\n录制完成！文件保存在桌面\\CameraRecordings 文件夹中");
        }

        static void StopAll(SimpleRecorder recorder)
        {
            Console.WriteLine("正在停止所有录制和预览...");
            recorder.StopRecording();
            recorder.StopPreview();
            Console.WriteLine("✓ 已发送停止信号");
        }

        static int SelectCamera(List<string> cameras, string prompt)
        {
            if (cameras.Count == 1)
            {
                Console.WriteLine($"检测到1个摄像头，自动选择: {cameras[0]}");
                return 0;
            }

            Console.WriteLine($"{prompt}:");
            for (int i = 0; i < cameras.Count; i++)
            {
                Console.WriteLine($"  [{i + 1}] {cameras[i]}");
            }

            Console.Write($"\n请输入序号 (1-{cameras.Count})，或按回车选择第一个: ");
            string input = Console.ReadLine();

            if (string.IsNullOrEmpty(input))
            {
                return 0;
            }

            if (int.TryParse(input, out int index) && index >= 1 && index <= cameras.Count)
            {
                return index - 1;
            }

            Console.WriteLine("无效的选择，使用第一个摄像头");
            return 0;
        }
    }
}