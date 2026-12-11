using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using vmPing.Configuration;
using vmPing.Interop;
using vmPing.Services;

namespace vmPing.Views
{
    public partial class OptionsWindow : Window
    {
        // The themes listed in the theme drop-down, built-in themes first.
        // Changed in the Manage themes window and saved on OK.
        private ObservableCollection<ColorTheme> _themes;

        public OptionsWindow()
        {
            InitializeComponent();
            ThemeManager.RegisterWindow(this);

            PopulateGeneralOptions();
            PopulateStartupOptions();
            PopulateNotificationOptions();
            PopulateEmailAlertOptions();
            PopulateAudioAlertOptions();
            PopulateLogOutputOptions();
            PopulateAdvancedOptions();
            PopulateWindowOptions();
            PopulateThemeOptions();

            // Watch for changes only after the options are filled in.
            WatchStartupOptions();
        }

        // Startup options only matter when vmPing starts, which needs them saved.
        // So changing any of them checks "下次启动 vmPing 时保留这些设置".
        private void WatchStartupOptions()
        {
            UIElement startupOptions = (UIElement)StartupTab.Content;
            startupOptions.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(StartupOption_Changed));
            startupOptions.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(StartupOption_Changed));
            startupOptions.AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(StartupOption_Changed));
            startupOptions.AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(StartupOption_Changed));
        }

        private void StartupOption_Changed(object sender, RoutedEventArgs e)
        {
            SaveAsDefaults.IsChecked = true;
        }

        private bool? ShowError(string message, TabItem tabItem, Control control, bool isWarning = false)
        {
            // Switch to specified tab.
            tabItem?.Focus();

            // Show warning or error?
            DialogWindow errorWindow;
            if (isWarning)
            {
                errorWindow = DialogWindow.WarningWindow(message, "保存");
            }
            else
            {
                errorWindow = DialogWindow.ErrorWindow(message);
            }

            // Display dialog and capture result.
            errorWindow.Owner = this;
            bool? result = errorWindow.ShowDialog();

            // Set focus to specified control.
            control?.Focus();

            return result;
        }

        private void PopulateGeneralOptions()
        {
            string pingIntervalUnits;
            int pingIntervalDivisor;
            int pingInterval = ApplicationOptions.PingInterval;
            int pingTimeout = ApplicationOptions.PingTimeout;

            if (ApplicationOptions.PingInterval >= 3600000 && ApplicationOptions.PingInterval % 3600000 == 0)
            {
                pingIntervalUnits = "hours";
                pingIntervalDivisor = 3600000;
            }
            else if (ApplicationOptions.PingInterval >= 60000 && ApplicationOptions.PingInterval % 60000 == 0)
            {
                pingIntervalUnits = "minutes";
                pingIntervalDivisor = 60000;
            }
            else
            {
                pingIntervalUnits = "seconds";
                pingIntervalDivisor = 1000;
            }

            pingInterval /= pingIntervalDivisor;
            pingTimeout /= 1000;

            PingInterval.Text = pingInterval.ToString();
            PingTimeout.Text = pingTimeout.ToString();
            AlertThreshold.Text = ApplicationOptions.AlertThreshold.ToString();
            PingIntervalUnits.Text = pingIntervalUnits;

            // High latency detection.
            switch (ApplicationOptions.LatencyDetectionMode)
            {
                case LatencyMode.Dynamic:
                    LatencyDynamicOption.IsChecked = true;
                    break;
                case LatencyMode.Fixed:
                    LatencyFixedOption.IsChecked = true;
                    break;
                default:
                    LatencyOffOption.IsChecked = true;
                    break;
            }
            HighLatencyMilliseconds.Text = ApplicationOptions.HighLatencyMilliseconds.ToString();
            HighLatencyTriggerCount.Text = ApplicationOptions.HighLatencyAlertTriggerCount.ToString();
        }

        private void PopulateStartupOptions()
        {
            InitialProbeCount.Text = ApplicationOptions.InitialProbeCount.ToString();
            InitialColumnCount.Text = ApplicationOptions.InitialColumnCount.ToString();
            StartupMode.SelectedIndex = (int)ApplicationOptions.InitialStartMode;
            InitialFavorite.ItemsSource = Favorite.GetTitles();
            InitialFavorite.Text = ApplicationOptions.InitialFavorite ?? string.Empty;
            IsStartMinimizedEnabled.IsChecked = ApplicationOptions.IsStartMinimizedEnabled;

            WindowSizeRememberOption.IsChecked = ApplicationOptions.WindowSizeOption == WindowStartupOption.Remember;
            WindowSizeFixedOption.IsChecked = ApplicationOptions.WindowSizeOption == WindowStartupOption.Fixed;
            FixedWindowWidth.Text = ApplicationOptions.WindowWidth.ToString();
            FixedWindowHeight.Text = ApplicationOptions.WindowHeight.ToString();

            WindowPositionDefaultOption.IsChecked = ApplicationOptions.WindowPositionOption == WindowStartupOption.Default;
            WindowPositionRememberOption.IsChecked = ApplicationOptions.WindowPositionOption == WindowStartupOption.Remember;
            WindowPositionFixedOption.IsChecked = ApplicationOptions.WindowPositionOption == WindowStartupOption.Fixed;
            FixedWindowLeft.Text = ApplicationOptions.WindowLeft.ToString();
            FixedWindowTop.Text = ApplicationOptions.WindowTop.ToString();
        }

        private void PopulateNotificationOptions()
        {
            PopupsDisabledOption.IsChecked = false;
            PopupsMinimizedOption.IsChecked = false;
            PopupsAlwaysOption.IsChecked = false;
            switch (ApplicationOptions.PopupOption)
            {
                case PopupNotificationOption.Never:
                    PopupsDisabledOption.IsChecked = true;
                    break;
                case PopupNotificationOption.WhenMinimized:
                    PopupsMinimizedOption.IsChecked = true;
                    break;
                case PopupNotificationOption.Always:
                    PopupsAlwaysOption.IsChecked = true;
                    break;
            }
            IsAutoDismissEnabled.IsChecked = ApplicationOptions.IsAutoDismissEnabled;
            AutoDismissInterval.Text = (ApplicationOptions.AutoDismissMilliseconds / 1000).ToString();
        }

        private void PopulateEmailAlertOptions()
        {
            IsEmailAlertsEnabled.IsChecked = ApplicationOptions.IsEmailAlertEnabled;
            IsSmtpSslEnabled.IsChecked = ApplicationOptions.IsEmailSslEnabled;
            SmtpServer.Text = ApplicationOptions.EmailServer;
            SmtpPort.Text = ApplicationOptions.EmailPort;
            SmtpUsername.Text = ApplicationOptions.EmailUser;
            SmtpPassword.Password = ApplicationOptions.EmailPassword;
            EmailRecipientAddress.Text = ApplicationOptions.EmailRecipient;
            EmailFromAddress.Text = ApplicationOptions.EmailFromAddress;
        }
        private void PopulateAudioAlertOptions()
        {
            IsAudioDownAlertEnabled.IsChecked = ApplicationOptions.IsAudioDownAlertEnabled;
            AudioDownFilePath.Text = ApplicationOptions.AudioDownFilePath;
            IsAudioUpAlertEnabled.IsChecked = ApplicationOptions.IsAudioUpAlertEnabled;
            AudioUpFilePath.Text = ApplicationOptions.AudioUpFilePath;
        }

        private void PopulateLogOutputOptions()
        {
            LogFolder.Text = ApplicationOptions.LogFolder;
            IsLogOutputEnabled.IsChecked = ApplicationOptions.IsLogOutputEnabled;
            IsLogStatusChangesEnabled.IsChecked = ApplicationOptions.IsLogStatusChangesEnabled;
        }

        private void PopulateAdvancedOptions()
        {
            TTL.Text = ApplicationOptions.TTL.ToString();
            DontFragment.IsChecked = ApplicationOptions.DontFragment;

            if (ApplicationOptions.UseCustomPacketData)
            {
                UseCustomPacketOption.IsChecked = true;
            }
            else
            {
                PacketSizeOption.IsChecked = true;
            }
            PacketSize.Text = ApplicationOptions.PacketSize.ToString();
            PacketData.Text = ApplicationOptions.CustomPacketData;

            UpdateByteCount();
        }

        private void PopulateWindowOptions()
        {
            IsAlwaysOnTopEnabled.IsChecked = ApplicationOptions.IsAlwaysOnTopEnabled;
            IsMinimizeToTrayEnabled.IsChecked = ApplicationOptions.IsMinimizeToTrayEnabled;
            IsExitToTrayEnabled.IsChecked = ApplicationOptions.IsExitToTrayEnabled;
            IsAlwaysShowTrayIconEnabled.IsChecked = ApplicationOptions.IsAlwaysShowTrayIconEnabled;
        }

        private void PopulateThemeOptions()
        {
            IsProbeSpacingEnabled.IsChecked = ApplicationOptions.IsProbeSpacingEnabled;

            // The built-in themes are listed in ThemeMode order: Use Windows setting, Light, Dark.
            _themes = new ObservableCollection<ColorTheme>
            {
                ColorTheme.CreateSystem(),
                ColorTheme.CreateLight(),
                ColorTheme.CreateDark()
            };
            foreach (ColorTheme theme in ApplicationOptions.CustomThemes)
            {
                _themes.Add(theme.Clone());
            }
            ThemePicker.ItemsSource = _themes;

            // Select the theme in use.
            ColorTheme current = _themes.FirstOrDefault(t => !t.IsBuiltIn
                && string.Equals(t.Name, ApplicationOptions.CustomThemeName, StringComparison.OrdinalIgnoreCase));
            ThemePicker.SelectedItem = current ?? _themes[(int)ApplicationOptions.Theme];
        }

        private void ThemePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThemePicker.SelectedItem is ColorTheme theme)
            {
                ThemeSample.DataContext = ThemeManager.GetProbeColors(theme);
            }
        }

        private void ManageThemes_Click(object sender, RoutedEventArgs e)
        {
            ManageThemesWindow manageThemes = new ManageThemesWindow(
                _themes.Where(t => !t.IsBuiltIn),
                (ColorTheme)ThemePicker.SelectedItem)
            {
                Owner = this
            };
            if (manageThemes.ShowDialog() != true)
            {
                return;
            }

            // Take the custom themes as they are now, and select the theme that was selected on OK.
            foreach (ColorTheme theme in _themes.Where(t => !t.IsBuiltIn).ToList())
            {
                _themes.Remove(theme);
            }
            foreach (ColorTheme theme in manageThemes.CustomThemes)
            {
                _themes.Add(theme);
            }

            ColorTheme selected = manageThemes.SelectedTheme;
            ThemePicker.SelectedItem = selected.IsBuiltIn
                ? _themes.First(t => t.IsBuiltIn && t.IsSystem == selected.IsSystem && (t.IsSystem || t.IsDark == selected.IsDark))
                : selected;

            // The selection may not have changed, but its colors might have.
            ThemeSample.DataContext = ThemeManager.GetProbeColors((ColorTheme)ThemePicker.SelectedItem);
        }


        private void OK_Click(object sender, RoutedEventArgs e)
        {
            // Check every tab before applying anything.
            if (!ValidateOptions())
            {
                return;
            }

            SaveGeneralOptions();
            SaveStartupOptions();
            SaveNotificationOptions();
            SaveEmailAlertOptions();
            SaveAudioAlertOptions();
            SaveLogOutputOptions();
            SaveAdvancedOptions();
            SaveThemeOptions();
            SaveWindowOptions();

            if (SaveAsDefaults.IsChecked == true)
            {
                ConfigFile.Save();
            }

            DialogResult = true;
        }

        private bool ValidateOptions()
        {
            return ValidateGeneralOptions()
                && ValidateStartupOptions()
                && ValidateNotificationOptions()
                && ValidateEmailAlertOptions()
                && ValidateAudioAlertOptions()
                && ValidateLogOutputOptions()
                && ValidateAdvancedOptions();
        }

        private static bool IsInRange(string text, int min, int max)
        {
            return int.TryParse(text, out int value) && value >= min && value <= max;
        }

        private int GetPingIntervalMultiplier()
        {
            switch (PingIntervalUnits.Text)
            {
                case "minutes":
                    return 1000 * 60;
                case "hours":
                    return 1000 * 60 * 60;
                default:
                    return 1000;
            }
        }

        private bool ValidateGeneralOptions()
        {
            // Ping interval. Limited to 24 hours, the same as the command line option.
            const long MaxIntervalMilliseconds = 24 * 60 * 60 * 1000;
            if (!int.TryParse(PingInterval.Text, out int pingInterval) || pingInterval < 1
                || (long)pingInterval * GetPingIntervalMultiplier() > MaxIntervalMilliseconds)
            {
                ShowError("请输入 1 秒到 24 小时之间的 Ping 间隔。", GeneralTab, PingInterval);
                return false;
            }
            if (!IsInRange(PingTimeout.Text, 1, 60))
            {
                ShowError("请输入 1 到 60 秒之间的 Ping 超时。", GeneralTab, PingTimeout);
                return false;
            }
            if (!IsInRange(AlertThreshold.Text, 1, 60))
            {
                ShowError("请输入 1 到 60 之间的未响应次数。", GeneralTab, AlertThreshold);
                return false;
            }

            // The high latency threshold and trigger count are only used when a mode is selected.
            if (GetLatencyMode() != LatencyMode.Off)
            {
                if (!IsInRange(HighLatencyMilliseconds.Text, 1, 60000))
                {
                    ShowError("请输入 1 到 60,000 毫秒之间的高延迟阈值。", GeneralTab, HighLatencyMilliseconds);
                    return false;
                }
                if (!IsInRange(HighLatencyTriggerCount.Text, 1, 60))
                {
                    ShowError("请输入 1 到 60 之间的缓慢响应次数。", GeneralTab, HighLatencyTriggerCount);
                    return false;
                }
            }

            return true;
        }

        private void SaveGeneralOptions()
        {
            ApplicationOptions.PingInterval = int.Parse(PingInterval.Text) * GetPingIntervalMultiplier();
            ApplicationOptions.PingTimeout = int.Parse(PingTimeout.Text) * 1000;
            ApplicationOptions.AlertThreshold = int.Parse(AlertThreshold.Text);

            ApplicationOptions.LatencyDetectionMode = GetLatencyMode();
            if (ApplicationOptions.LatencyDetectionMode != LatencyMode.Off)
            {
                ApplicationOptions.HighLatencyMilliseconds = long.Parse(HighLatencyMilliseconds.Text);
                ApplicationOptions.HighLatencyAlertTriggerCount = int.Parse(HighLatencyTriggerCount.Text);
            }
        }

        private LatencyMode GetLatencyMode()
        {
            if (LatencyDynamicOption.IsChecked == true) return LatencyMode.Dynamic;
            if (LatencyFixedOption.IsChecked == true) return LatencyMode.Fixed;
            return LatencyMode.Off;
        }

        private bool ValidateStartupOptions()
        {
            if (WindowSizeFixedOption.IsChecked == true)
            {
                if (!IsInRange(FixedWindowWidth.Text, 350, 9999))
                {
                    ShowError("请输入 350 到 9999 之间的窗口宽度。", StartupTab, FixedWindowWidth);
                    return false;
                }
                if (!IsInRange(FixedWindowHeight.Text, 200, 9999))
                {
                    ShowError("请输入 200 到 9999 之间的窗口高度。", StartupTab, FixedWindowHeight);
                    return false;
                }
            }

            if (WindowPositionFixedOption.IsChecked == true)
            {
                if (!IsInRange(FixedWindowLeft.Text, -9999, 9999))
                {
                    ShowError("请输入 -9999 到 9999 之间的窗口左侧位置。", StartupTab, FixedWindowLeft);
                    return false;
                }
                if (!IsInRange(FixedWindowTop.Text, -9999, 9999))
                {
                    ShowError("请输入 -9999 到 9999 之间的窗口顶部位置。", StartupTab, FixedWindowTop);
                    return false;
                }
            }

            // The probe and column counts are not used when starting with a favorite.
            if (StartupMode.SelectedIndex == (int)StartMode.Favorite)
            {
                return true;
            }

            if (!IsInRange(InitialProbeCount.Text, 1, 20))
            {
                ShowError("请输入 1 到 20 之间的初始探针数。", StartupTab, InitialProbeCount);
                return false;
            }
            if (!IsInRange(InitialColumnCount.Text, 1, 10))
            {
                ShowError("请输入 1 到 10 之间的初始列数。", StartupTab, InitialColumnCount);
                return false;
            }

            return true;
        }

        private void SaveStartupOptions()
        {
            ApplicationOptions.InitialStartMode = (StartMode)StartupMode.SelectedIndex;
            if (ApplicationOptions.InitialStartMode == StartMode.Favorite)
            {
                ApplicationOptions.InitialFavorite = InitialFavorite.Text;
            }
            else
            {
                ApplicationOptions.InitialProbeCount = int.Parse(InitialProbeCount.Text);
                ApplicationOptions.InitialColumnCount = int.Parse(InitialColumnCount.Text);
            }

            ApplicationOptions.IsStartMinimizedEnabled = IsStartMinimizedEnabled.IsChecked == true;

            if (WindowSizeFixedOption.IsChecked == true)
            {
                ApplicationOptions.WindowSizeOption = WindowStartupOption.Fixed;
                ApplicationOptions.WindowWidth = int.Parse(FixedWindowWidth.Text);
                ApplicationOptions.WindowHeight = int.Parse(FixedWindowHeight.Text);
            }
            else
            {
                ApplicationOptions.WindowSizeOption = WindowStartupOption.Remember;
            }

            if (WindowPositionFixedOption.IsChecked == true)
            {
                ApplicationOptions.WindowPositionOption = WindowStartupOption.Fixed;
                ApplicationOptions.WindowLeft = int.Parse(FixedWindowLeft.Text);
                ApplicationOptions.WindowTop = int.Parse(FixedWindowTop.Text);
            }
            else
            {
                ApplicationOptions.WindowPositionOption = WindowPositionRememberOption.IsChecked == true
                    ? WindowStartupOption.Remember
                    : WindowStartupOption.Default;
            }
        }

        private bool ValidateNotificationOptions()
        {
            // The seconds only matter when popups are on and set to close.
            if (IsAutoDismissEnabled.IsChecked == true
                && PopupsDisabledOption.IsChecked != true
                && !IsInRange(AutoDismissInterval.Text, 1, 99))
            {
                ShowError("请输入关闭弹窗的秒数（1 到 99）。", PopupAlertsTab, AutoDismissInterval);
                return false;
            }

            return true;
        }

        private void SaveNotificationOptions()
        {
            ApplicationOptions.IsAutoDismissEnabled = IsAutoDismissEnabled.IsChecked == true;
            if (ApplicationOptions.IsAutoDismissEnabled && IsInRange(AutoDismissInterval.Text, 1, 99))
            {
                ApplicationOptions.AutoDismissMilliseconds = int.Parse(AutoDismissInterval.Text) * 1000;
            }

            if (PopupsMinimizedOption.IsChecked == true)
            {
                ApplicationOptions.PopupOption = PopupNotificationOption.WhenMinimized;
            }
            else if (PopupsAlwaysOption.IsChecked == true)
            {
                ApplicationOptions.PopupOption = PopupNotificationOption.Always;
            }
            else
            {
                ApplicationOptions.PopupOption = PopupNotificationOption.Never;
            }
        }

        private bool ValidateAdvancedOptions()
        {
            if (!IsInRange(TTL.Text, 1, 255))
            {
                ShowError("请输入 1 到 255 之间的有效生存时间（TTL）。", AdvancedTab, TTL);
                return false;
            }
            if (PacketSizeOption.IsChecked == true && !IsInRange(PacketSize.Text, 0, 65500))
            {
                ShowError("请输入 0 到 65,500 之间的有效数据大小。", AdvancedTab, PacketSize);
                return false;
            }
            if (UseCustomPacketOption.IsChecked == true && HasControlCharacters(PacketData.Text))
            {
                ShowError("自定义包数据不能包含控制字符（制表符和换行除外）。", AdvancedTab, PacketData);
                return false;
            }

            return true;
        }

        private void SaveAdvancedOptions()
        {
            ApplicationOptions.TTL = int.Parse(TTL.Text);

            ApplicationOptions.UseCustomPacketData = UseCustomPacketOption.IsChecked == true;
            if (ApplicationOptions.UseCustomPacketData)
            {
                ApplicationOptions.CustomPacketData = PacketData.Text;
            }
            else
            {
                ApplicationOptions.PacketSize = int.Parse(PacketSize.Text);
            }

            ApplicationOptions.DontFragment = DontFragment.IsChecked == true;

            // Update ping options (TTL, don't fragment and ping data).
            ApplicationOptions.UpdatePingOptions();
        }

        // Control characters can't be saved to the config file. Tabs and new lines are fine.
        private static bool HasControlCharacters(string text)
        {
            foreach (char c in text)
            {
                if (c < ' ' && c != '\t' && c != '\r' && c != '\n')
                {
                    return true;
                }
            }
            return false;
        }

        private bool ValidateEmailAlertOptions()
        {
            if (IsEmailAlertsEnabled.IsChecked != true)
            {
                return true;
            }

            if (SmtpServer.Text.Length == 0)
            {
                ShowError("请输入有效的 SMTP 服务器地址。", EmailAlertsTab, SmtpServer);
                return false;
            }
            if (!IsInRange(SmtpPort.Text, 1, 65535))
            {
                ShowError("请输入 SMTP 服务器的有效端口号。", EmailAlertsTab, SmtpPort);
                return false;
            }
            if (EmailRecipientAddress.Text.Length == 0)
            {
                ShowError("请输入有效的收件邮箱地址。该地址将接收来自 vmPing 的邮件提醒。", EmailAlertsTab, EmailRecipientAddress);
                return false;
            }
            if (EmailFromAddress.Text.Length == 0)
            {
                ShowError("请输入有效的“发件”地址。该地址将作为所发提醒的发件人显示。", EmailAlertsTab, EmailFromAddress);
                return false;
            }
            if (SmtpPassword.Password.Length > 0 && SmtpUsername.Text.Trim().Length == 0)
            {
                ShowError("请输入与密码配套的用户名。", EmailAlertsTab, SmtpUsername);
                return false;
            }

            return true;
        }

        private void SaveEmailAlertOptions()
        {
            ApplicationOptions.IsEmailAlertEnabled = IsEmailAlertsEnabled.IsChecked == true;
            if (!ApplicationOptions.IsEmailAlertEnabled)
            {
                return;
            }

            ApplicationOptions.EmailServer = SmtpServer.Text;
            ApplicationOptions.EmailPort = SmtpPort.Text;
            ApplicationOptions.EmailUser = SmtpUsername.Text.Trim();
            ApplicationOptions.EmailPassword = SmtpPassword.Password;
            ApplicationOptions.EmailRecipient = EmailRecipientAddress.Text;
            ApplicationOptions.EmailFromAddress = EmailFromAddress.Text;
            ApplicationOptions.IsEmailSslEnabled = IsSmtpSslEnabled.IsChecked == true;
        }

        private bool ValidateAudioAlertOptions()
        {
            if (IsAudioDownAlertEnabled.IsChecked == true && !File.Exists(AudioDownFilePath.Text))
            {
                ShowError("指定的路径不存在。请输入有效路径。", AudioAlertTab, AudioDownFilePath);
                return false;
            }
            if (IsAudioUpAlertEnabled.IsChecked == true && !File.Exists(AudioUpFilePath.Text))
            {
                ShowError("指定的路径不存在。请输入有效路径。", AudioAlertTab, AudioUpFilePath);
                return false;
            }

            return true;
        }

        private void SaveAudioAlertOptions()
        {
            ApplicationOptions.IsAudioDownAlertEnabled = IsAudioDownAlertEnabled.IsChecked == true;
            if (ApplicationOptions.IsAudioDownAlertEnabled)
            {
                ApplicationOptions.AudioDownFilePath = AudioDownFilePath.Text;
            }

            ApplicationOptions.IsAudioUpAlertEnabled = IsAudioUpAlertEnabled.IsChecked == true;
            if (ApplicationOptions.IsAudioUpAlertEnabled)
            {
                ApplicationOptions.AudioUpFilePath = AudioUpFilePath.Text;
            }
        }

        private bool ValidateLogOutputOptions()
        {
            // The folder only matters when a log is turned on.
            if (IsLogOutputEnabled.IsChecked != true && IsLogStatusChangesEnabled.IsChecked != true)
            {
                return true;
            }

            string folder = LogFolder.Text.Trim();
            if (!Directory.Exists(folder))
            {
                ShowError("日志文件夹不存在。请选择现有文件夹。", LogOutputTab, LogFolder);
                return false;
            }

            // Check now that vmPing can write there, instead of failing later when the first line is logged.
            if (!CanWriteToFolder(folder, out string error))
            {
                ShowError($"vmPing 无法写入日志文件夹。{error}", LogOutputTab, LogFolder);
                return false;
            }

            return true;
        }

        // Creates a temporary file in the folder to check that it can be written to.
        // The file is deleted as soon as it's closed.
        private static bool CanWriteToFolder(string folder, out string error)
        {
            try
            {
                string testPath = Path.Combine(folder, Path.GetRandomFileName());
                using (new FileStream(testPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                {
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void SaveLogOutputOptions()
        {
            ApplicationOptions.LogFolder = LogFolder.Text.Trim();
            ApplicationOptions.IsLogOutputEnabled = IsLogOutputEnabled.IsChecked == true;
            ApplicationOptions.IsLogStatusChangesEnabled = IsLogStatusChangesEnabled.IsChecked == true;
        }

        private void SaveWindowOptions()
        {
            ApplicationOptions.IsAlwaysOnTopEnabled = IsAlwaysOnTopEnabled.IsChecked == true;
            ApplicationOptions.IsMinimizeToTrayEnabled = IsMinimizeToTrayEnabled.IsChecked == true;
            ApplicationOptions.IsExitToTrayEnabled = IsExitToTrayEnabled.IsChecked == true;
            ApplicationOptions.IsAlwaysShowTrayIconEnabled = IsAlwaysShowTrayIconEnabled.IsChecked == true;
        }

        private void SaveThemeOptions()
        {
            ApplicationOptions.IsProbeSpacingEnabled = IsProbeSpacingEnabled.IsChecked == true;
            ApplicationOptions.CustomThemes = _themes.Where(t => !t.IsBuiltIn).ToList();

            // The selected theme sets the light or dark mode. A custom theme also sets the probe colors.
            ColorTheme selected = (ColorTheme)ThemePicker.SelectedItem;
            if (selected.IsSystem)
            {
                ApplicationOptions.Theme = ThemeMode.System;
            }
            else
            {
                ApplicationOptions.Theme = selected.IsDark ? ThemeMode.Dark : ThemeMode.Light;
            }
            ApplicationOptions.CustomThemeName = selected.IsBuiltIn ? string.Empty : selected.Name;

            ThemeManager.SetMode(ApplicationOptions.Theme);
        }

        // Allows digits and a minus sign, for positions left of or above the main monitor.
        private void SignedNumericTextbox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9-]+");
            if (regex.IsMatch(e.Text))
            {
                e.Handled = true;
            }
        }

        private void NumericTextbox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            if (regex.IsMatch(e.Text))
            {
                e.Handled = true;
            }
        }

        private void EmailRecipientAddress_LostFocus(object sender, RoutedEventArgs e)
        {
            if (EmailFromAddress.Text.Length == 0 && EmailRecipientAddress.Text.IndexOf('@') >= 0)
            {
                EmailFromAddress.Text = "vmPing" + EmailRecipientAddress.Text.Substring(EmailRecipientAddress.Text.IndexOf('@'));
            }
        }

        private void IsEmailAlertsEnabled_Click(object sender, RoutedEventArgs e)
        {
            if (IsEmailAlertsEnabled.IsChecked == true && SmtpServer.Text.Length == 0)
            {
                SmtpServer.Focus();
            }
        }

        private void SmtpPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            SmtpPasswordPlaceholder.Visibility = SmtpPassword.Password.Length == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private async void TestEmail_Click(object sender, RoutedEventArgs e)
        {
            TestEmailButton.IsEnabled = false;
            TestEmailButton.Content = "Sending...";
            string serverAddress = SmtpServer.Text;
            string serverPort = SmtpPort.Text;
            bool isSslEnabled = IsSmtpSslEnabled.IsChecked == true;
            string username = SmtpUsername.Text.Trim();
            System.Security.SecureString password = SmtpPassword.SecurePassword;
            string mailFrom = EmailFromAddress.Text;
            string mailRecipient = EmailRecipientAddress.Text;

            await Task.Run(() =>
            {
                try
                {
                    Email.SendTest(
                        serverAddress,
                        serverPort,
                        isSslEnabled,
                        username,
                        password,
                        mailFrom,
                        mailRecipient);
                    Application.Current.Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            if (IsLoaded)
                            {
                                DialogWindow dialogWindow = new DialogWindow(
                                    DialogWindow.DialogIcon.Info,
                                    "邮件测试",
                                    "测试邮件已发送。",
                                    "确定",
                                    false)
                                {
                                    Owner = this
                                };
                                dialogWindow.ShowDialog();
                            }
                        }));
                }
                catch (Exception ex)
                {
                    Application.Current.Dispatcher.BeginInvoke(
                        new Action(() =>
                        {
                            if (IsLoaded)
                            {
                                ShowError($"测试失败：{ex.Message}", EmailAlertsTab, TestEmailButton);
                            }
                        }));
                }
            });
            TestEmailButton.IsEnabled = true;
            TestEmailButton.Content = "发送测试邮件";
        }

        private void BrowseLogFolder_Click(object sender, RoutedEventArgs e)
        {
            string folder = FolderPicker.Show(this, "为日志文件选择文件夹", LogFolder.Text.Trim());
            if (folder != null)
            {
                LogFolder.Text = folder;
            }
        }

        private void OpenLogFolder_Click(object sender, RoutedEventArgs e)
        {
            string folder = LogFolder.Text.Trim();
            if (!Directory.Exists(folder))
            {
                ShowError("日志文件夹不存在。请选择现有文件夹。", LogOutputTab, LogFolder);
                return;
            }

            Process.Start("explorer.exe", $"\"{folder}\"");
        }

        private void AudioDownBrowse_Click(object sender, RoutedEventArgs e)
        {
            AudioFileBrowse(AudioDownFilePath);
        }

        private void AudioUpBrowse_Click(object sender, RoutedEventArgs e)
        {
            AudioFileBrowse(AudioUpFilePath);
        }

        private void AudioFileBrowse(TextBox tb)
        {
            using (System.Windows.Forms.OpenFileDialog audiofileDialog = new System.Windows.Forms.OpenFileDialog())
            {
                audiofileDialog.Title = "选择音频文件";
                audiofileDialog.RestoreDirectory = true;
                audiofileDialog.Multiselect = false;
                audiofileDialog.Filter = "WAV files (*.wav)|*.wav|All files|*.*";
                audiofileDialog.DefaultExt = ".wav";

                if (audiofileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    tb.Text = audiofileDialog.FileName;
                }
            }
        }

        private void AudioDownPlay_Click(object sender, RoutedEventArgs e)
        {
            AudioFilePlay(AudioDownFilePath.Text);
        }

        private void AudioUpPlay_Click(object sender, RoutedEventArgs e)
        {
            AudioFilePlay(AudioUpFilePath.Text);
        }

        private void AudioFilePlay(string path)
        {
            try
            {
                using (SoundPlayer player = new SoundPlayer(path))
                {
                    player.Play();
                }
            }
            catch
            {
                ShowError("无法播放音频文件。", AudioAlertTab, AudioAlertTab);
            }
        }

        private void IsAudioDownAlertEnabled_Click(object sender, RoutedEventArgs e)
        {
            if (AudioDownFilePath.Text.Length == 0)
            {
                if (File.Exists(Environment.ExpandEnvironmentVariables(Constants.DefaultAudioDownFilePath)))
                {
                    AudioDownFilePath.Text = Environment.ExpandEnvironmentVariables(Constants.DefaultAudioDownFilePath);
                }
            }
        }

        private void IsAudioUpAlertEnabled_Click(object sender, RoutedEventArgs e)
        {
            if (AudioUpFilePath.Text.Length == 0)
            {
                if (File.Exists(Environment.ExpandEnvironmentVariables(Constants.DefaultAudioUpFilePath)))
                {
                    AudioUpFilePath.Text = Environment.ExpandEnvironmentVariables(Constants.DefaultAudioUpFilePath);
                }
            }
        }

        private void UpdateByteCount()
        {
            Regex regex = new Regex("^\\d+$");
            if (PacketSizeOption.IsChecked == true)
            {
                if (PacketSize != null && regex.IsMatch(PacketSize.Text))
                {
                    Bytes.Text = (int.Parse(PacketSize.Text) + 28).ToString();
                }
                else
                {
                    Bytes.Text = "?";
                }
            }
            else
            {
                Bytes.Text = (PacketData.Text.Length + 28).ToString();
            }
        }

        private void PacketData_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateByteCount();
        }

        private void PacketSizeOption_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                UpdateByteCount();
            }
        }

        private void UseCustomPacketOption_Checked(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                UpdateByteCount();
            }
        }

        private void Window_SourceInitialized(object sender, EventArgs e)
        {
            NativeMethods.HideMinimizeAndMaximizeButtons(this);
        }
    }
}
