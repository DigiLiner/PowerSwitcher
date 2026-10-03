using Microsoft.Win32;
using Petrroll.Helpers;
using PowerSwitcher.TrayApp.Configuration;
using PowerSwitcher.TrayApp.Resources;
using PowerSwitcher.TrayApp.Services;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows;
using WF = System.Windows.Forms;

namespace PowerSwitcher.TrayApp
{
    public class TrayApp : IDisposable
    {
        #region PrivateObjects
        private readonly WF.NotifyIcon _trayIcon;
        private System.Drawing.Icon _currentIcon;
        public event Action ShowFlyout;
        private readonly IPowerManager pwrManager;
        private readonly ConfigurationInstance<PowerSwitcherSettings> configuration;
        private bool _disposed;
        #endregion

        #region Constructor
        public TrayApp(IPowerManager powerManager, ConfigurationInstance<PowerSwitcherSettings> config)
        {
            this.pwrManager = powerManager;
            pwrManager.PropertyChanged += PwrManager_PropertyChanged;

            configuration = config;

            _trayIcon = new WF.NotifyIcon();
            _trayIcon.MouseClick += TrayIcon_MouseClick;
            _trayIcon.Text = string.Concat(AppStrings.AppName);

            UpdateTrayIcon();
            _trayIcon.Visible = true;

            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;

            this.ShowFlyout += (((App)Application.Current).MainWindow as MainWindow).ToggleWindowVisibility;

            // Run automatic on-off-AC change at boot
            powerStatusChanged();
        }

        public void UpdateTrayIcon()
        {
            try
            {
                bool isLight = UserSystemPreferencesService.IsLightTaskbar;
                string iconName = isLight ? "Tray_Light.ico" : "Tray_Dark.ico";
                var uri = new Uri($"pack://application:,,,/PowerSwitcher.TrayApp;component/{iconName}");

                var streamInfo = Application.GetResourceStream(uri);
                if (streamInfo != null)
                {
                    using (var stream = streamInfo.Stream)
                    {
                        var newIcon = new System.Drawing.Icon(stream, WF.SystemInformation.SmallIconSize);
                        var oldIcon = _currentIcon;
                        _currentIcon = newIcon;
                        _trayIcon.Icon = newIcon;
                        oldIcon?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Error updating tray icon: {ex.Message}");
            }
        }

        private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General || 
                e.Category == UserPreferenceCategory.Color || 
                e.Category == UserPreferenceCategory.VisualStyle)
            {
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    UpdateTrayIcon();

                    if (_trayIcon.ContextMenuStrip != null)
                    {
                        UpdateContextMenuTheme(_trayIcon.ContextMenuStrip);
                    }

                    if (Application.Current.MainWindow is MainWindow mw)
                    {
                        mw.UpdateTheme();
                    }
                });
            }
        }

        public void CreateAltMenu()
        {
            var contextMenuStrip = new WF.ContextMenuStrip();
            contextMenuStrip.ShowImageMargin = false;
            contextMenuStrip.Font = GetModernFont();
            contextMenuStrip.Opening += ContextMenu_Opening;

            UpdateContextMenuTheme(contextMenuStrip);

            _trayIcon.ContextMenuStrip = contextMenuStrip;

            contextMenuStrip.Items.Add(new WF.ToolStripSeparator());

            var contextMenuSettings = new WF.ToolStripMenuItem(AppStrings.Settings) { Name = "settings" };
            contextMenuStrip.Items.Add(contextMenuSettings);

            var settingsOnACItem = new WF.ToolStripMenuItem(AppStrings.SchemaToSwitchOnAc) { Name = "settingsOnAC" };
            contextMenuSettings.DropDownItems.Add(settingsOnACItem);

            var settingsOffACItem = new WF.ToolStripMenuItem(AppStrings.SchemaToSwitchOffAc) { Name = "settingsOffAC" };
            contextMenuSettings.DropDownItems.Add(settingsOffACItem);

            contextMenuSettings.DropDownItems.Add(new WF.ToolStripSeparator());

            var automaticSwitchItem = new WF.ToolStripMenuItem(AppStrings.AutomaticOnOffACSwitch)
            {
                Checked = configuration.Data.AutomaticOnACSwitch
            };
            automaticSwitchItem.Click += AutomaticSwitchItem_Click;
            contextMenuSettings.DropDownItems.Add(automaticSwitchItem);

            var automaticHideItem = new WF.ToolStripMenuItem(AppStrings.HideFlyoutAfterSchemaChangeSwitch)
            {
                Checked = configuration.Data.AutomaticFlyoutHideAfterClick
            };
            automaticHideItem.Click += AutomaticHideItem_Click;
            contextMenuSettings.DropDownItems.Add(automaticHideItem);

            var onlyDefaultSchemasItem = new WF.ToolStripMenuItem(AppStrings.ShowOnlyDefaultSchemas)
            {
                Checked = configuration.Data.ShowOnlyDefaultSchemas
            };
            onlyDefaultSchemasItem.Click += OnlyDefaultSchemas_Click;
            contextMenuSettings.DropDownItems.Add(onlyDefaultSchemasItem);

            var enableShortcutsToggleItem = new WF.ToolStripMenuItem($"{AppStrings.ToggleOnShowrtcutSwitch} ({configuration.Data.ShowOnShortcutKeyModifier} + {configuration.Data.ShowOnShortcutKey})")
            {
                Enabled = !(Application.Current as App).HotKeyFailed,
                Checked = configuration.Data.ShowOnShortcutSwitch
            };
            enableShortcutsToggleItem.Click += EnableShortcutsToggleItem_Click;
            contextMenuSettings.DropDownItems.Add(enableShortcutsToggleItem);

            var aboutItem = new WF.ToolStripMenuItem($"{AppStrings.About} ({Assembly.GetEntryAssembly().GetName().Version})");
            aboutItem.Click += About_Click;
            contextMenuStrip.Items.Add(aboutItem);

            var exitItem = new WF.ToolStripMenuItem(AppStrings.Exit);
            exitItem.Click += Exit_Click;
            contextMenuStrip.Items.Add(exitItem);
        }

        private static System.Drawing.Font GetModernFont()
        {
            try
            {
                using (var testFont = new System.Drawing.Font("Segoe UI Variable Text", 9F))
                {
                    if (testFont.Name == "Segoe UI Variable Text")
                    {
                        return new System.Drawing.Font("Segoe UI Variable Text", 9F);
                    }
                }
            }
            catch { }
            return new System.Drawing.Font("Segoe UI", 9F);
        }

        private void UpdateContextMenuTheme(WF.ContextMenuStrip menu)
        {
            if (menu == null) return;
            bool isDark = !UserSystemPreferencesService.IsAppsLightTheme;
            var wpfAccent = AccentColorService.GetColorByTypeName("ImmersiveSystemAccent");
            var drawingAccent = System.Drawing.Color.FromArgb(wpfAccent.R, wpfAccent.G, wpfAccent.B);
            menu.Renderer = new ModernContextMenuRenderer(isDark, drawingAccent);
        }
        #endregion

        #region FlyoutRelated
        void TrayIcon_MouseClick(object sender, WF.MouseEventArgs e)
        {
            if (e.Button == WF.MouseButtons.Left)
            {
                ShowFlyout?.Invoke();
            }
        }
        #endregion

        #region SettingsTogglesRegion
        private void EnableShortcutsToggleItem_Click(object sender, EventArgs e)
        {
            var enableShortcutsToggleItem = (WF.ToolStripMenuItem)sender;

            configuration.Data.ShowOnShortcutSwitch = !configuration.Data.ShowOnShortcutSwitch;
            enableShortcutsToggleItem.Checked = configuration.Data.ShowOnShortcutSwitch;
            enableShortcutsToggleItem.Enabled = !(Application.Current as App).HotKeyFailed;

            configuration.Save();
        }

        private void AutomaticHideItem_Click(object sender, EventArgs e)
        {
            var automaticHideItem = (WF.ToolStripMenuItem)sender;

            configuration.Data.AutomaticFlyoutHideAfterClick = !configuration.Data.AutomaticFlyoutHideAfterClick;
            automaticHideItem.Checked = configuration.Data.AutomaticFlyoutHideAfterClick;

            configuration.Save();
        }

        private void OnlyDefaultSchemas_Click(object sender, EventArgs e)
        {
            var onlyDefaultSchemasItem = (WF.ToolStripMenuItem)sender;

            configuration.Data.ShowOnlyDefaultSchemas = !configuration.Data.ShowOnlyDefaultSchemas;
            onlyDefaultSchemasItem.Checked = configuration.Data.ShowOnlyDefaultSchemas;

            configuration.Save();
        }

        private void AutomaticSwitchItem_Click(object sender, EventArgs e)
        {
            var automaticSwitchItem = (WF.ToolStripMenuItem)sender;

            configuration.Data.AutomaticOnACSwitch = !configuration.Data.AutomaticOnACSwitch;
            automaticSwitchItem.Checked = configuration.Data.AutomaticOnACSwitch;

            if (configuration.Data.AutomaticOnACSwitch) { powerStatusChanged(); }

            configuration.Save();
        }
        #endregion

        #region AutomaticOnACSwitchRelated
        private void PwrManager_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(IPowerManager.CurrentPowerStatus)) { powerStatusChanged(); }
        }

        private void powerStatusChanged()
        {
            if (!configuration.Data.AutomaticOnACSwitch) { return; }

            var currentPowerPlugStatus = pwrManager.CurrentPowerStatus;
            Guid schemaGuidToSwitch = default(Guid);

            switch (currentPowerPlugStatus)
            {
                case PowerPlugStatus.Online:
                    schemaGuidToSwitch = configuration.Data.AutomaticPlanGuidOnAC;
                    break;
                case PowerPlugStatus.Offline:
                    schemaGuidToSwitch = configuration.Data.AutomaticPlanGuidOffAC;
                    break;
                default:
                    break;
            }

            IPowerSchema schemaToSwitchTo = pwrManager.Schemas.FirstOrDefault(sch => sch.Guid == schemaGuidToSwitch);
            if (schemaToSwitchTo == null) { return; }

            pwrManager.SetPowerSchema(schemaToSwitchTo);
        }
        #endregion

        #region ContextMenuItemRelatedStuff
        private void ContextMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            clearPowerSchemasInTray();

            pwrManager.UpdateSchemas();
            foreach (var powerSchema in pwrManager.Schemas)
            {
                updateTrayMenuWithPowerSchema(powerSchema);
            }
        }

        private void updateTrayMenuWithPowerSchema(IPowerSchema powerSchema)
        {
            var newItemMain = getNewPowerSchemaItem(
                powerSchema,
                (s, ea) => switchToPowerSchema(powerSchema),
                powerSchema.IsActive
                );
            _trayIcon.ContextMenuStrip.Items.Insert(0, newItemMain);

            var newItemSettingsOffAC = getNewPowerSchemaItem(
                powerSchema,
                (s, ea) => setPowerSchemaAsOffAC(powerSchema),
                (powerSchema.Guid == configuration.Data.AutomaticPlanGuidOffAC)
                );

            var newItemSettingsOnAC = getNewPowerSchemaItem(
                powerSchema,
                (s, ea) => setPowerSchemaAsOnAC(powerSchema),
                (powerSchema.Guid == configuration.Data.AutomaticPlanGuidOnAC)
                );

            var settings = _trayIcon.ContextMenuStrip.Items["settings"] as WF.ToolStripMenuItem;
            if (settings != null)
            {
                (settings.DropDownItems["settingsOffAC"] as WF.ToolStripMenuItem)?.DropDownItems.Insert(0, newItemSettingsOffAC);
                (settings.DropDownItems["settingsOnAC"] as WF.ToolStripMenuItem)?.DropDownItems.Insert(0, newItemSettingsOnAC);
            }
        }

        private void clearPowerSchemasInTray()
        {
            for (int i = _trayIcon.ContextMenuStrip.Items.Count - 1; i >= 0; i--)
            {
                var item = _trayIcon.ContextMenuStrip.Items[i];
                if (item.Name.StartsWith("pwrScheme", StringComparison.Ordinal))
                {
                    _trayIcon.ContextMenuStrip.Items.Remove(item);
                }
            }

            var settings = _trayIcon.ContextMenuStrip.Items["settings"] as WF.ToolStripMenuItem;
            if (settings != null)
            {
                (settings.DropDownItems["settingsOffAC"] as WF.ToolStripMenuItem)?.DropDownItems.Clear();
                (settings.DropDownItems["settingsOnAC"] as WF.ToolStripMenuItem)?.DropDownItems.Clear();
            }
        }

        private WF.ToolStripMenuItem getNewPowerSchemaItem(IPowerSchema powerSchema, EventHandler clickedHandler, bool isChecked)
        {
            var newItemMain = new WF.ToolStripMenuItem(powerSchema.Name)
            {
                Name = $"pwrScheme{powerSchema.Guid}",
                Checked = isChecked
            };
            newItemMain.Click += clickedHandler;
            return newItemMain;
        }
        #endregion

        #region OnSchemaClickMethods
        private void setPowerSchemaAsOffAC(IPowerSchema powerSchema)
        {
            configuration.Data.AutomaticPlanGuidOffAC = powerSchema.Guid;
            configuration.Save();
        }

        private void setPowerSchemaAsOnAC(IPowerSchema powerSchema)
        {
            configuration.Data.AutomaticPlanGuidOnAC = powerSchema.Guid;
            configuration.Save();
        }

        private void switchToPowerSchema(IPowerSchema powerSchema)
        {
            pwrManager.SetPowerSchema(powerSchema);
        }
        #endregion

        #region OtherItemsClicked
        void About_Click(object sender, EventArgs e)
        {
            Process.Start(AppStrings.AboutAppURL);
        }

        void Exit_Click(object sender, EventArgs e)
        {
            Dispose();
            Application.Current.Shutdown();
        }
        #endregion

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;

            _trayIcon.Visible = false;
            _trayIcon.ContextMenuStrip?.Dispose();
            _trayIcon.Dispose();
            _currentIcon?.Dispose();

            pwrManager?.Dispose();
        }
    }

    #region Modern ContextMenu Renderer
    public class ModernContextMenuColorTable : WF.ProfessionalColorTable
    {
        private readonly bool _isDark;
        private readonly System.Drawing.Color _accent;

        public ModernContextMenuColorTable(bool isDark, System.Drawing.Color accent)
        {
            _isDark = isDark;
            _accent = accent;
        }

        public override System.Drawing.Color ToolStripDropDownBackground =>
            _isDark ? System.Drawing.Color.FromArgb(40, 40, 40) : System.Drawing.Color.FromArgb(250, 250, 250);

        public override System.Drawing.Color ImageMarginGradientBegin => ToolStripDropDownBackground;
        public override System.Drawing.Color ImageMarginGradientMiddle => ToolStripDropDownBackground;
        public override System.Drawing.Color ImageMarginGradientEnd => ToolStripDropDownBackground;

        public override System.Drawing.Color MenuBorder =>
            _isDark ? System.Drawing.Color.FromArgb(60, 60, 60) : System.Drawing.Color.FromArgb(225, 225, 225);

        public override System.Drawing.Color MenuItemBorder => System.Drawing.Color.Transparent;

        public override System.Drawing.Color MenuItemSelected =>
            _isDark ? System.Drawing.Color.FromArgb(60, 60, 60) : System.Drawing.Color.FromArgb(235, 235, 235);

        public override System.Drawing.Color MenuItemSelectedGradientBegin => MenuItemSelected;
        public override System.Drawing.Color MenuItemSelectedGradientEnd => MenuItemSelected;

        public override System.Drawing.Color MenuItemPressedGradientBegin => MenuItemSelected;
        public override System.Drawing.Color MenuItemPressedGradientMiddle => MenuItemSelected;
        public override System.Drawing.Color MenuItemPressedGradientEnd => MenuItemSelected;

        public override System.Drawing.Color CheckBackground =>
            System.Drawing.Color.FromArgb(50, _accent.R, _accent.G, _accent.B);

        public override System.Drawing.Color CheckSelectedBackground =>
            System.Drawing.Color.FromArgb(90, _accent.R, _accent.G, _accent.B);

        public override System.Drawing.Color CheckPressedBackground => CheckSelectedBackground;

        public override System.Drawing.Color SeparatorDark =>
            _isDark ? System.Drawing.Color.FromArgb(65, 65, 65) : System.Drawing.Color.FromArgb(225, 225, 225);

        public override System.Drawing.Color SeparatorLight => System.Drawing.Color.Transparent;
    }

    public class ModernContextMenuRenderer : WF.ToolStripProfessionalRenderer
    {
        private readonly bool _isDark;

        public ModernContextMenuRenderer(bool isDark, System.Drawing.Color accent)
            : base(new ModernContextMenuColorTable(isDark, accent))
        {
            _isDark = isDark;
        }

        protected override void OnRenderItemText(WF.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = _isDark ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(26, 26, 26);
            base.OnRenderItemText(e);
        }
    }
    #endregion
}
