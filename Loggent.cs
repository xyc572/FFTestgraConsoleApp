namespace FFTestgraConsoleApp
{
    /// <summary>
    /// 放之四海而皆准，他在你的工作目录Logs中
    /// 这个泛型一般指模块，如果不使用泛型在General.log中描述
    /// 泛型日志类 - 只在DEBUG模式下生效
    /// 在Release版本中，所有日志调用会被编译器完全屏蔽，就像//后边的描述一样
    /// </summary>
    /// <typeparam name="T">记录日志的类类型</typeparam>
    public static class Log<T>
    {

        private static string GetLogPath()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string typeName = typeof(T).Name;
            return Path.Combine(basePath, "logs", $"{typeName}.log");
        }

        /// <summary>
        /// 记录日志消息（任何级别）
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Show(string message)
        {
            try
            {
                string logPath = GetLogPath();
                string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}";

                // 确保目录存在
                string dir = Path.GetDirectoryName(logPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(logPath, logMessage + Environment.NewLine);

                // 调试输出到调试窗口
                System.Diagnostics.Debug.WriteLine($"[{typeof(T).Name}] LOG: {message}");
            }
            catch (Exception ex)
            {
                // 即使日志记录失败也不影响主程序
                System.Diagnostics.Debug.WriteLine($"Log<{typeof(T).Name}> failed: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除当前类型的日志文件
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Delete()
        {
            try
            {
                string logPath = GetLogPath();
                if (File.Exists(logPath))
                {
                    File.Delete(logPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Log<{typeof(T).Name}> delete failed: {ex.Message}");
            }
        }

        // =============== 日志级别方法 ===============

        /// <summary>
        /// 记录信息级别日志
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Info(string message) => Show($"[INFO] {message}");

        /// <summary>
        /// 记录错误级别日志
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Error(string message) => Show($"[ERROR] {message}");

        /// <summary>
        /// 记录警告级别日志
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Warning(string message) => Show($"[WARNING] {message}");

        /// <summary>
        /// 记录调试级别日志
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Debug(string message) => Show($"[DEBUG] {message}");

        /// <summary>
        /// 记录带有异常信息的错误日志
        /// 在Release版本中此方法调用会被完全移除
        /// </summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Exception(Exception ex, string context = "")
        {
            string message = string.IsNullOrEmpty(context)
                ? $"异常: {ex.GetType().Name}: {ex.Message}"
                : $"{context} - 异常: {ex.GetType().Name}: {ex.Message}";

            Show($"[EXCEPTION] {message}");
            Show($"[STACKTRACE] {ex.StackTrace}");
        }
    }

    /// <summary>
    /// 非泛型日志类 - 用于静态方法或不方便使用泛型的场景
    /// 只在DEBUG模式下生效
    /// </summary>
    public static class Log
    {
        private static string GetLogPath()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(basePath, "logs", "General.log");
        }

        [System.Diagnostics.Conditional("DEBUG")]
        public static void Show(string message)
        {
            try
            {
                string logPath = GetLogPath();
                string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}";

                string dir = Path.GetDirectoryName(logPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(logPath, logMessage + Environment.NewLine);
                System.Diagnostics.Debug.WriteLine($"LOG: {message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Log failed: {ex.Message}");
            }
        }

        [System.Diagnostics.Conditional("DEBUG")]
        public static void Delete()
        {
            try
            {
                string logPath = GetLogPath();
                if (File.Exists(logPath))
                {
                    File.Delete(logPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Log delete failed: {ex.Message}");
            }
        }

        [System.Diagnostics.Conditional("DEBUG")]
        public static void Info(string message) => Show($"[INFO] {message}");

        [System.Diagnostics.Conditional("DEBUG")]
        public static void Error(string message) => Show($"[ERROR] {message}");

        [System.Diagnostics.Conditional("DEBUG")]
        public static void Warning(string message) => Show($"[WARNING] {message}");
        [System.Diagnostics.Conditional("DEBUG")]
        public static void Exception(Exception ex, string message)
        {
            string logPath = GetLogPath();
            string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}";

            string dir = Path.GetDirectoryName(logPath);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.AppendAllText(logPath, logMessage + Environment.NewLine);
            System.Diagnostics.Debug.WriteLine($"Log Archive failed: {ex.Message}");

        }
    }
}