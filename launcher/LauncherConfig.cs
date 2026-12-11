using System.IO;
using System.Text.Json;

namespace McsvLauncher;

public class LauncherConfig
{
    public int RamGb { get; set; } = 4;
    public bool UseInternalServer { get; set; } = false;
    public bool AutoConnectServer { get; set; } = true;

    public const string ExternalServerHost = "kksm.pe.kr";
    public const string InternalServerHost = "192.168.0.34";
    public const string ModsManifestUrl = "https://kimsungmin03.github.io/mcsvclient/mods.json";
    public const string MinecraftVersion = "1.20.1";
    public const string ForgeVersion = "47.3.22";

    public string SelectedServerHost => UseInternalServer ? InternalServerHost : ExternalServerHost;

    public static string GameRootDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".mcsvclient");

    public static string ConfigFilePath => Path.Combine(GameRootDir, "launcher_config.json");

    public static LauncherConfig Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                var json = File.ReadAllText(ConfigFilePath);
                var cfg = JsonSerializer.Deserialize<LauncherConfig>(json);
                if (cfg != null)
                {
                    cfg.RamGb = Math.Clamp(cfg.RamGb, 2, 32);
                    return cfg;
                }
            }
        }
        catch
        {
            // Fallback to default config if corrupted
        }
        return new LauncherConfig();
    }

    public void Save()
    {
        Directory.CreateDirectory(GameRootDir);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigFilePath, json);
    }
}
