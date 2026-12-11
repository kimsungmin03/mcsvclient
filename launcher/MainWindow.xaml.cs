using System.Diagnostics;
using System.IO;
using System.Windows;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.Installer.Forge;
using CmlLib.Core.Installers;
using CmlLib.Core.ProcessBuilder;

namespace McsvLauncher;

public partial class MainWindow : Window
{
    private readonly LauncherConfig _config;
    private readonly ModSyncService _modSync = new();
    private readonly JELoginHandler _loginHandler;
    private MSession? _session;
    private bool _isBusy;
    private bool _isInitialized;

    public MainWindow()
    {
        InitializeComponent();

        _config = LauncherConfig.Load();
        _loginHandler = JELoginHandlerBuilder.BuildDefault();

        InitializeSettingsUi();
        _isInitialized = true;

        Loaded += MainWindow_Loaded;
    }

    private void InitializeSettingsUi()
    {
        // Determine system total RAM in GB (cap slider max at total - 2GB, min 4GB, max 16GB)
        var totalBytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        int totalGb = (int)Math.Floor(totalBytes / (1024.0 * 1024.0 * 1024.0));
        int maxRamGb = Math.Clamp(totalGb - 2, 4, 16);

        RamSlider.Maximum = maxRamGb;
        RamSlider.Value = Math.Clamp(_config.RamGb, 2, maxRamGb);
        UpdateRamLabel((int)RamSlider.Value);

        InternalServerRadio.IsChecked = _config.UseInternalServer;
        ExternalServerRadio.IsChecked = !_config.UseInternalServer;
        AutoConnectCheckBox.IsChecked = _config.AutoConnectServer;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await TrySilentLoginAsync();
    }

    private async Task TrySilentLoginAsync()
    {
        SetBusy(true, "저장된 Microsoft 로그인 세션을 확인하는 중...");
        try
        {
            _session = await _loginHandler.AuthenticateSilently();
            UpdateAccountUi();
            SetStatus($"환영합니다, {_session.Username}님! 게임을 실행할 준비가 되었습니다.");
        }
        catch
        {
            _session = null;
            UpdateAccountUi();
            SetStatus("Microsoft 정품 계정으로 로그인해 주세요.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        SetBusy(true, "Microsoft 로그인 창을 여는 중입니다. 브라우저에서 로그인을 완료해 주세요...");
        try
        {
            _session = await _loginHandler.Authenticate();
            UpdateAccountUi();
            SetStatus($"로그인 완료: {_session.Username}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Microsoft 로그인에 실패했습니다.\n정품 마인크래프트 계정이 맞는지 확인해 주세요.\n\n오류: {ex.Message}",
                "로그인 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            SetStatus("로그인 실패. 다시 시도해 주세요.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        SetBusy(true, "로그아웃 중...");
        try
        {
            await _loginHandler.Signout();
            _session = null;
            UpdateAccountUi();
            SetStatus("로그아웃되었습니다.");
        }
        catch (Exception ex)
        {
            SetStatus($"로그아웃 중 오류: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;

        if (_session == null)
        {
            MessageBox.Show("먼저 Microsoft 정품 계정으로 로그인해 주세요.", "로그인 필요", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SetBusy(true, "모드 동기화를 시작합니다...");
        MainProgressBar.Value = 0;

        try
        {
            Directory.CreateDirectory(LauncherConfig.GameRootDir);
            var modsDir = Path.Combine(LauncherConfig.GameRootDir, "mods");

            // 1. Sync mods from GitHub
            var modProgress = new Progress<ModSyncProgress>(p =>
            {
                StatusText.Text = p.Message;
                MainProgressBar.Value = p.Percentage;
            });
            await _modSync.SyncModsAsync(modsDir, modProgress);

            // 2. Initialize CmlLib MinecraftLauncher in isolated directory
            var path = new MinecraftPath(LauncherConfig.GameRootDir);
            var launcher = new MinecraftLauncher(path);

            launcher.FileProgressChanged += (_, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (args.TotalTasks > 0)
                    {
                        MainProgressBar.Value = (double)args.ProgressedTasks / args.TotalTasks * 100.0;
                    }
                    StatusText.Text = $"마인크래프트 파일 설치 중: {args.Name} ({args.ProgressedTasks}/{args.TotalTasks})";
                });
            };

            launcher.ByteProgressChanged += (_, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (args.TotalBytes > 0)
                    {
                        MainProgressBar.Value = (double)args.ProgressedBytes / args.TotalBytes * 100.0;
                    }
                });
            };

            // 3. Ensure vanilla 1.20.1 + Mojang Java 17 runtime are installed first
            SetStatus($"마인크래프트 {LauncherConfig.MinecraftVersion} 및 Java 런타임 확인/설치 중...");
            await launcher.InstallAsync(LauncherConfig.MinecraftVersion);

            // 4. Ensure Forge 1.20.1-47.3.22 is installed
            SetStatus($"Forge {LauncherConfig.MinecraftVersion}-{LauncherConfig.ForgeVersion} 설치 상태 확인 중...");
            var forgeInstaller = new ForgeInstaller(launcher);
            var versionName = await forgeInstaller.Install(
                LauncherConfig.MinecraftVersion,
                LauncherConfig.ForgeVersion,
                new ForgeInstallOptions
                {
                    FileProgress = new Progress<InstallerProgressChangedEventArgs>(args =>
                    {
                        if (args.TotalTasks > 0)
                        {
                            MainProgressBar.Value = (double)args.ProgressedTasks / args.TotalTasks * 100.0;
                        }
                        StatusText.Text = $"Forge 설치 중: {args.Name} ({args.ProgressedTasks}/{args.TotalTasks})";
                    }),
                    SkipIfAlreadyInstalled = true
                });

            // 5. Install Forge libraries/assets and build process
            SetStatus("Forge 실행 파일 검증 및 마인크래프트 실행 준비 중...");
            var launchOption = new MLaunchOption
            {
                MaximumRamMb = _config.RamGb * 1024,
                MinimumRamMb = Math.Min(_config.RamGb * 1024, 2048),
                Session = _session,
                ServerIp = _config.AutoConnectServer ? _config.SelectedServerHost : null
            };

            var process = await launcher.InstallAndBuildProcessAsync(versionName, launchOption);
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.CreateNoWindow = true;

            var logPath = Path.Combine(LauncherConfig.GameRootDir, "launcher_debug.log");
            var logLines = new System.Collections.Concurrent.ConcurrentQueue<string>();
            void AppendLog(string? line)
            {
                if (string.IsNullOrEmpty(line)) return;
                logLines.Enqueue(line);
                while (logLines.Count > 30) logLines.TryDequeue(out _);
                try { File.AppendAllText(logPath, line + Environment.NewLine); } catch { }
            }

            try { File.WriteAllText(logPath, $"=== Launch {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Version: {versionName} ==={Environment.NewLine}"); } catch { }

            process.OutputDataReceived += (_, args) => AppendLog(args.Data);
            process.ErrorDataReceived += (_, args) => AppendLog("[ERR] " + args.Data);

            SetStatus("마인크래프트를 실행하는 중...");
            MainProgressBar.Value = 100;

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // Wait briefly to catch immediate launch crashes
            await Task.Delay(3500);
            if (process.HasExited && process.ExitCode != 0)
            {
                var recent = string.Join(Environment.NewLine, logLines.TakeLast(12));
                MessageBox.Show(
                    $"마인크래프트가 실행 직후 종료되었습니다 (종료 코드: {process.ExitCode}).\n\n최근 로그:\n{recent}\n\n전체 로그: {logPath}",
                    "실행 오류",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                SetStatus($"실행 실패 (종료 코드: {process.ExitCode}). 로그를 확인해 주세요.");
                return;
            }

            SetStatus($"마인크래프트가 실행되었습니다! (서버: {_config.SelectedServerHost}, RAM: {_config.RamGb}GB)");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"게임 실행 중 오류가 발생했습니다.\n\n{ex.Message}",
                "실행 오류",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            SetStatus("실행 실패. 오류 내용을 확인해 주세요.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OpenModsFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var modsDir = Path.Combine(LauncherConfig.GameRootDir, "mods");
        Directory.CreateDirectory(modsDir);
        Process.Start(new ProcessStartInfo
        {
            FileName = modsDir,
            UseShellExecute = true
        });
    }

    private void RamSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        int gb = (int)Math.Round(e.NewValue);
        UpdateRamLabel(gb);

        if (_isInitialized)
        {
            _config.RamGb = gb;
            _config.Save();
        }
    }

    private void ServerOption_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        _config.UseInternalServer = InternalServerRadio.IsChecked == true;
        _config.AutoConnectServer = AutoConnectCheckBox.IsChecked == true;
        _config.Save();
    }

    private void UpdateRamLabel(int gb)
    {
        if (RamValueText != null)
        {
            RamValueText.Text = $"{gb} GB ({gb * 1024} MB)";
        }
    }

    private void UpdateAccountUi()
    {
        if (_session != null)
        {
            AccountStatusText.Text = $"{_session.Username} (정품 인증됨)";
            LoginButton.Visibility = Visibility.Collapsed;
            LogoutButton.Visibility = Visibility.Visible;
        }
        else
        {
            AccountStatusText.Text = "로그인되지 않음";
            LoginButton.Visibility = Visibility.Visible;
            LogoutButton.Visibility = Visibility.Collapsed;
        }
    }

    private void SetBusy(bool busy, string? status = null)
    {
        _isBusy = busy;
        LoginButton.IsEnabled = !busy;
        LogoutButton.IsEnabled = !busy;
        LaunchButton.IsEnabled = !busy;
        RamSlider.IsEnabled = !busy;
        ExternalServerRadio.IsEnabled = !busy;
        InternalServerRadio.IsEnabled = !busy;
        AutoConnectCheckBox.IsEnabled = !busy;

        if (!string.IsNullOrEmpty(status))
        {
            StatusText.Text = status;
        }
    }

    private void SetStatus(string message)
    {
        StatusText.Text = message;
    }
}
