using System;
using System.IO;
using UnityEngine;

namespace DesiDrift.Optimization
{
    /// <summary>
    /// Crash reporting stub. Logs every exception / error to a rotating
    /// file in persistentDataPath so QA can pull it from a device, and
    /// exposes an interface so a real backend (Firebase Crashlytics, Sentry)
    /// can be plugged in later without touching call sites. Register once
    /// in GameManager; it hooks Application.logMessageReceived.
    /// </summary>
    public interface ICrashReporter
    {
        void LogException(Exception exception, string context = null);
        void LogBreadcrumb(string message);
        void SetUserId(string userId);
        void Flush();
    }

    public class FileCrashReporter : ICrashReporter
    {
        private const string LogFileName = "crash_log.txt";
        private const int MaxLogBytes = 512 * 1024;
        private string _userId = "anonymous";
        private string LogPath => Path.Combine(Application.persistentDataPath, LogFileName);

        public void Initialize()
        {
            Application.logMessageReceived += OnLogMessageReceived;
        }

        public void Shutdown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            LogException(new Exception(condition + "\n" + stackTrace), "unity_log");
        }

        public void LogException(Exception exception, string context = null)
        {
            try
            {
                RotateIfNeeded();
                string entry = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC] user={_userId} context={context ?? "none"} " +
                               $"device={SystemInfo.deviceModel} os={SystemInfo.operatingSystem} " +
                               $"app={Application.version} ({Application.buildGUID})\n{exception}\n---\n";
                File.AppendAllText(LogPath, entry);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CrashReporter] Could not write crash log: {e.Message}");
            }
        }

        public void LogBreadcrumb(string message)
        {
            try
            {
                RotateIfNeeded();
                File.AppendAllText(LogPath, $"[{DateTime.UtcNow:HH:mm:ss}] breadcrumb: {message}\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CrashReporter] Could not write breadcrumb: {e.Message}");
            }
        }

        public void SetUserId(string userId)
        {
            _userId = string.IsNullOrEmpty(userId) ? "anonymous" : userId;
        }

        public void Flush()
        {
            // File writes are synchronous, so there is nothing to flush.
        }

        public string ReadLog()
        {
            return File.Exists(LogPath) ? File.ReadAllText(LogPath) : string.Empty;
        }

        private void RotateIfNeeded()
        {
            if (!File.Exists(LogPath)) return;
            if (new FileInfo(LogPath).Length < MaxLogBytes) return;
            string backup = LogPath + ".old";
            if (File.Exists(backup)) File.Delete(backup);
            File.Move(LogPath, backup);
        }
    }

    /// <summary>Attach in Boot scene or create from GameManager to enable file crash logging.</summary>
    public class CrashReportingStub : MonoBehaviour
    {
        private FileCrashReporter _reporter;

        public ICrashReporter Reporter => _reporter;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _reporter = new FileCrashReporter();
            _reporter.Initialize();
            _reporter.LogBreadcrumb("app_start");
        }

        private void OnDestroy()
        {
            _reporter?.Shutdown();
        }

        public void LogTestException()
        {
            _reporter.LogException(new Exception("Test exception from CrashReportingStub"), "qa_test");
        }
    }
}
