using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace QQTransparentAvatar;

internal sealed class AppSettings
{
    public string Uin { get; set; } = "";
    public string NapCatRoot { get; set; } = "";
    public string ConfigPath { get; set; } = "";
    public string NodePath { get; set; } = "";
    public string LastImage { get; set; } = "";
    public static string DataDirectory => Path.Combine(AppContext.BaseDirectory, "data");
    public static string ResultsDirectory => Path.Combine(DataDirectory, "results");
    private static string SettingsFile => Path.Combine(DataDirectory, "settings.json");

    public static AppSettings Load()
    {
        AppSettings value;
        try { value = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile)) ?? new(); }
        catch { value = new(); }
        if (string.IsNullOrWhiteSpace(value.ConfigPath) || !File.Exists(value.ConfigPath)) value.ConfigPath = FindConfig(value.NapCatRoot);
        if (string.IsNullOrWhiteSpace(value.NodePath) || !File.Exists(value.NodePath)) value.NodePath = FindNode();
        return value;
    }
    public void Save()
    {
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
    }
    public static string FindNode()
    {
        var common = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe");
        if (File.Exists(common)) return common;
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try { var file = Path.Combine(dir.Trim('"'), "node.exe"); if (File.Exists(file)) return file; } catch { }
        }
        return "";
    }
    public static string FindConfig(string root)
    {
        if (!Directory.Exists(root)) return "";
        foreach (var relative in new[] { @"config\webui.json", @"napcat\config\webui.json", @"resources\app\napcat\config\webui.json" })
        {
            var candidate = Path.Combine(root, relative); if (File.Exists(candidate)) return candidate;
        }
        var versions = Path.Combine(root, "versions");
        if (Directory.Exists(versions))
        {
            foreach (var version in new DirectoryInfo(versions).GetDirectories().OrderByDescending(x => x.LastWriteTimeUtc))
            {
                var file = Path.Combine(version.FullName, @"resources\app\napcat\config\webui.json");
                if (File.Exists(file)) return file;
            }
        }
        return "";
    }
}

internal sealed class BackendException(string message, bool uncertain = false) : Exception(message)
{
    public bool Uncertain { get; } = uncertain;
}

internal static class BackendClient
{
    public static async Task<JsonElement> Run(string operation, AppSettings settings, string uin, string? image, Action<string> log)
    {
        if (!File.Exists(settings.NodePath)) throw new BackendException("没有找到 Node.js。请在“设置”中选择 node.exe。");
        if (!File.Exists(settings.ConfigPath)) throw new BackendException("没有找到 NapCat 配置。请在“设置”中选择 NapCat 安装目录。");
        var helper = Path.Combine(AppContext.BaseDirectory, "backend.mjs");
        if (!File.Exists(helper)) throw new BackendException("缺少 backend.mjs，请保留应用文件夹中的配套文件。");
        var start = new ProcessStartInfo(settings.NodePath)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = AppContext.BaseDirectory
        };
        foreach (var arg in new[] { helper, "--operation", operation, "--config", settings.ConfigPath, "--expected-uin", uin, "--out", AppSettings.ResultsDirectory }) start.ArgumentList.Add(arg);
        if (image != null) { start.ArgumentList.Add("--image"); start.ArgumentList.Add(image); }
        using var process = Process.Start(start) ?? throw new BackendException("无法启动上传组件。");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(operation == "upload" ? 150 : 45));
        JsonElement? result = null;
        BackendException? failure = null;
        try
        {
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            while (await process.StandardOutput.ReadLineAsync(timeout.Token) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                using var document = JsonDocument.Parse(line);
                var item = document.RootElement;
                switch (item.GetProperty("type").GetString())
                {
                    case "log": log(item.GetProperty("message").GetString() ?? ""); break;
                    case "result": result = item.GetProperty("value").Clone(); break;
                    case "error": failure = new BackendException(item.GetProperty("message").GetString() ?? "操作失败", item.TryGetProperty("uncertain", out var uncertain) && uncertain.GetBoolean()); break;
                }
            }
            await process.WaitForExitAsync(timeout.Token);
            if (failure != null) throw failure;
            if (process.ExitCode != 0 || result == null) throw new BackendException("上传组件没有完成操作。请检查 Node.js 和 NapCat 是否正常运行。");
            await errors;
            return result.Value;
        }
        catch (OperationCanceledException) { throw new BackendException("等待操作超时。请先检查 QQ 中的实际头像，再决定是否重试。", operation == "upload"); }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    }
}
