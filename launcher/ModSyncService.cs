using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace McsvLauncher;

public class RemoteModEntry
{
    public string FileName { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Hash { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
}

public class ModSyncProgress
{
    public string Message { get; set; } = string.Empty;
    public double Percentage { get; set; }
}

public class ModSyncService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(10)
    };

    static ModSyncService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("McsvLauncher/1.0");
    }

    public async Task<(int Downloaded, int Removed, int Total)> SyncModsAsync(
        string modsDir,
        IProgress<ModSyncProgress>? progress = null,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(modsDir);

        progress?.Report(new ModSyncProgress { Message = "GitHub에서 최신 모드 목록을 불러오는 중...", Percentage = 0 });

        var manifestJson = await Http.GetStringAsync(LauncherConfig.ModsManifestUrl, ct);
        var remoteMods = JsonSerializer.Deserialize<List<RemoteModEntry>>(manifestJson, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<RemoteModEntry>();

        if (remoteMods.Count == 0)
        {
            throw new InvalidOperationException("GitHub mods.json 목록이 비어 있습니다.");
        }

        // 1. Remove local .jar files not present in remote manifest
        var expectedNames = new HashSet<string>(
            remoteMods.Select(m => m.FileName),
            StringComparer.OrdinalIgnoreCase);

        int removedCount = 0;
        foreach (var file in Directory.GetFiles(modsDir, "*.jar"))
        {
            var name = Path.GetFileName(file);
            if (!expectedNames.Contains(name))
            {
                File.Delete(file);
                removedCount++;
            }
        }

        // 2. Check SHA-1 hash and download missing/outdated mods
        var toDownload = new List<RemoteModEntry>();
        for (int i = 0; i < remoteMods.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var mod = remoteMods[i];
            var localPath = Path.Combine(modsDir, mod.FileName);

            progress?.Report(new ModSyncProgress
            {
                Message = $"모드 무결성 검사 중 ({i + 1}/{remoteMods.Count}): {mod.FileName}",
                Percentage = (double)(i + 1) / remoteMods.Count * 30.0
            });

            if (!File.Exists(localPath))
            {
                toDownload.Add(mod);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(mod.Hash))
            {
                var localHash = await ComputeSha1Async(localPath, ct);
                if (!string.Equals(localHash, mod.Hash, StringComparison.OrdinalIgnoreCase))
                {
                    toDownload.Add(mod);
                }
            }
        }

        int downloadedCount = 0;
        for (int i = 0; i < toDownload.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var mod = toDownload[i];
            var localPath = Path.Combine(modsDir, mod.FileName);
            var tempPath = localPath + ".tmp";

            progress?.Report(new ModSyncProgress
            {
                Message = $"모드 다운로드 중 ({i + 1}/{toDownload.Count}): {mod.FileName}",
                Percentage = 30.0 + ((double)i / toDownload.Count * 70.0)
            });

            using (var resp = await Http.GetAsync(mod.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                resp.EnsureSuccessStatusCode();
                await using var input = await resp.Content.ReadAsStreamAsync(ct);
                await using var output = File.Create(tempPath);
                await input.CopyToAsync(output, ct);
            }

            File.Move(tempPath, localPath, overwrite: true);
            downloadedCount++;
        }

        progress?.Report(new ModSyncProgress
        {
            Message = $"모드 동기화 완료! (총 {remoteMods.Count}개 / 다운로드 {downloadedCount}개 / 정리 {removedCount}개)",
            Percentage = 100
        });

        return (downloadedCount, removedCount, remoteMods.Count);
    }

    private static async Task<string> ComputeSha1Async(string filePath, CancellationToken ct)
    {
        await using var stream = File.OpenRead(filePath);
        var hashBytes = await SHA1.HashDataAsync(stream, ct);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
