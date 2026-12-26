using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using VanillaLocationMarkersRestore.Core;
using VanillaLocationMarkersRestore.Models;

namespace VanillaLocationMarkersRestore
{
    public partial class MainWindow : Window
    {
        private readonly OodleNative _oodle = new OodleNative();
        private readonly ObservableCollection<SaveFileItem> _saveItems = new ObservableCollection<SaveFileItem>();
        private bool _isBusy;
        private bool _updatingSelectAll;
        private string _oodleStatusKey = "OodleSearching";
        private string _oodleStatusFileName;

        public MainWindow()
        {
            InitializeComponent();
            GridSaves.ItemsSource = _saveItems;
            TxtSavesDir.Text = SaveCleanerService.GetDefaultSavesDirectory();

            Loc.Current = AppLanguage.En;
            ApplyLanguage();

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Log(Loc.Get("LogStarted"));
            RefreshSavesList();
            await AutoLocateOodleAsync();
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            _oodle.Dispose();
        }

        private void BtnLangEn_Click(object sender, RoutedEventArgs e)
        {
            if (Loc.Current != AppLanguage.En)
            {
                Loc.Current = AppLanguage.En;
                ApplyLanguage();
            }
        }

        private void BtnLangRu_Click(object sender, RoutedEventArgs e)
        {
            if (Loc.Current != AppLanguage.Ru)
            {
                Loc.Current = AppLanguage.Ru;
                ApplyLanguage();
            }
        }

        private void ApplyLanguage()
        {
            Title = Loc.Get("WindowTitle");
            TxtHeaderSubtitle.Text = Loc.Get("HeaderSubtitle");
            BtnSelectOodle.Content = Loc.Get("BtnSelectOodle");
            LblSavesFolder.Text = Loc.Get("LblSavesFolder");
            BtnBrowseSaves.Content = Loc.Get("BtnBrowse");
            BtnRefreshSaves.Content = Loc.Get("BtnRefresh");

            ColDate.Header = Loc.Get("ColDate");
            ColFile.Header = Loc.Get("ColFile");
            ColSize.Header = Loc.Get("ColSize");
            ColStatus.Header = Loc.Get("ColStatus");

            TxtStatsTitle.Text = Loc.Get("StatsTitle");
            TxtStatTotalLabel.Text = Loc.Get("StatTotalLabel");
            TxtStatExploredLabel.Text = Loc.Get("StatExploredLabel");
            TxtStatLocationsLabel.Text = Loc.Get("StatLocationsLabel");
            TxtStatOtherLabel.Text = Loc.Get("StatOtherLabel");
            TxtStatDefaultLabel.Text = Loc.Get("StatDefaultLabel");
            TxtStatHiddenLabel.Text = Loc.Get("StatHiddenLabel");
            TxtStatsBackupNote.Text = Loc.Get("StatsBackupNote");

            ChkLocationsOnly.Content = Loc.Get("ChkLocationsOnly");
            BtnAnalyze.Content = Loc.Get("BtnAnalyze");
            BtnCleanSelected.Content = Loc.Get("BtnCleanSelected");
            BtnCleanAll.Content = Loc.Get("BtnCleanAll");
            BtnOpenSavesFolder.Content = Loc.Get("BtnOpenFolder");
            if (BtnSelectAll != null)
            {
                BtnSelectAll.ToolTip = Loc.Get("TooltipSelectAll");
            }

            Brush activeBorder = (Brush)FindResource("AccentRustBrush");
            Brush inactiveBorder = (Brush)FindResource("BorderSteelBrush");
            BtnLangEn.BorderBrush = (Loc.Current == AppLanguage.En) ? activeBorder : inactiveBorder;
            BtnLangRu.BorderBrush = (Loc.Current == AppLanguage.Ru) ? activeBorder : inactiveBorder;

            if (!string.IsNullOrEmpty(_oodleStatusFileName))
            {
                OodleStatusText.Text = _oodleStatusFileName;
            }
            else
            {
                OodleStatusText.Text = Loc.Get(_oodleStatusKey);
            }

            foreach (SaveFileItem item in _saveItems)
            {
                UpdateItemStatusText(item);
            }
        }

        private void UpdateItemStatusText(SaveFileItem item)
        {
            if (string.IsNullOrEmpty(item.StatusCode))
            {
                item.Status = Loc.Get("StatusPending");
                return;
            }

            if (item.StatusCode == "count")
            {
                item.Status = string.Format("? ({0})", item.StatusCount);
            }
            else
            {
                item.Status = Loc.Get(item.StatusCode);
            }
        }

        private void ChkLocationsOnly_Changed(object sender, RoutedEventArgs e)
        {
            if (_saveItems == null)
            {
                return;
            }
            bool locOnly = (ChkLocationsOnly.IsChecked == true);
            foreach (SaveFileItem item in _saveItems)
            {
                if (item.Stats != null && item.Stats.FoundFModelMarker)
                {
                    int target = locOnly ? item.Stats.DiscoveredLocationCount : item.Stats.DiscoveredCount;
                    if (target == 0)
                    {
                        item.StatusCode = "StatusNothing";
                        item.StatusCount = 0;
                    }
                    else
                    {
                        item.StatusCode = "count";
                        item.StatusCount = target;
                    }
                    UpdateItemStatusText(item);
                }
            }
        }

        private async Task AutoLocateOodleAsync()
        {
            SetBusy(true, true);
            string foundPath = await Task.Run(delegate
            {
                return OodleLocator.FindOodleDll();
            });

            if (!string.IsNullOrEmpty(foundPath))
            {
                TryLoadOodle(foundPath);
            }
            else
            {
                _oodleStatusFileName = null;
                _oodleStatusKey = "OodleNotFound";
                UpdateOodleStatus(false, Loc.Get("OodleNotFound"));
                Log(Loc.Get("LogOodleNotFound"));
                Log(Loc.Get("LogOodleHint"));
            }
            SetBusy(false, false);
        }

        private bool TryLoadOodle(string dllPath)
        {
            try
            {
                _oodle.Load(dllPath);
                _oodleStatusFileName = Path.GetFileName(dllPath);
                UpdateOodleStatus(true, _oodleStatusFileName);
                Log(Loc.Format("LogOodleLoaded", dllPath));
                return true;
            }
            catch (Exception ex)
            {
                _oodleStatusFileName = null;
                _oodleStatusKey = "OodleLoadError";
                UpdateOodleStatus(false, Loc.Get("OodleLoadError"));
                Log(Loc.Format("LogOodleError", ex.Message));
                MessageBox.Show(this, ex.Message, Loc.Get("DlgOodleErrTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void UpdateOodleStatus(bool loaded, string text)
        {
            OodleStatusText.Text = text;
            string brushKey = loaded ? "StatusOkBrush" : "StatusErrBrush";
            OodleStatusDot.Fill = (Brush)FindResource(brushKey);
        }

        private void RefreshSavesList()
        {
            _saveItems.Clear();
            ResetStatsPanel();

            string dir = Environment.ExpandEnvironmentVariables(TxtSavesDir.Text.Trim());
            List<FileInfo> files = SaveCleanerService.ListSaveFiles(dir);
            foreach (FileInfo fi in files)
            {
                SaveFileItem item = new SaveFileItem
                {
                    IsSelected = false,
                    FilePath = fi.FullName,
                    FileName = fi.Name,
                    LastModified = fi.LastWriteTime,
                    SizeBytes = fi.Length,
                    StatusCode = "StatusPending",
                    Status = Loc.Get("StatusPending")
                };
                item.PropertyChanged += SaveItem_PropertyChanged;
                _saveItems.Add(item);
            }

            if (_saveItems.Count > 0)
            {
                _saveItems[0].IsSelected = true;
                GridSaves.SelectedIndex = 0;
                Log(Loc.Format("LogFoundSaves", _saveItems.Count, dir));
            }
            else
            {
                Log(Loc.Format("LogNoSaves", dir));
            }

            SyncSelectAllHeader();
        }

        private void SaveItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsSelected" && !_updatingSelectAll)
            {
                SyncSelectAllHeader();
            }
        }

        private void BtnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (_saveItems.Count == 0)
            {
                return;
            }
            bool allSelected = _saveItems.All(delegate(SaveFileItem x) { return x.IsSelected; });
            bool targetState = !allSelected;
            _updatingSelectAll = true;
            try
            {
                foreach (SaveFileItem item in _saveItems)
                {
                    item.IsSelected = targetState;
                }
            }
            finally
            {
                _updatingSelectAll = false;
            }
            SyncSelectAllHeader();
        }

        private void SyncSelectAllHeader()
        {
            if (BtnSelectAll == null)
            {
                return;
            }
            bool allSelected = (_saveItems.Count > 0 && _saveItems.All(delegate(SaveFileItem x) { return x.IsSelected; }));
            BtnSelectAll.Foreground = allSelected ? (Brush)FindResource("AccentAmberBrush") : new SolidColorBrush(Color.FromRgb(0xCF, 0xCB, 0xC2));
        }

        private void GridSaves_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            DependencyObject current = e.OriginalSource as DependencyObject;
            while (current != null && current != GridSaves)
            {
                if (current is CheckBox || current is DataGridColumnHeader)
                {
                    return;
                }
                DataGridRow row = current as DataGridRow;
                if (row != null)
                {
                    SaveFileItem item = row.Item as SaveFileItem;
                    if (item != null)
                    {
                        item.IsSelected = !item.IsSelected;
                        SyncSelectAllHeader();
                        e.Handled = true;
                    }
                    return;
                }
                current = VisualTreeHelper.GetParent(current);
            }
        }

        private void BtnSelectOodle_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = Loc.Get("DlgOodleTitle"),
                Filter = Loc.Get("DlgOodleFilter"),
                CheckFileExists = true
            };

            if (dlg.ShowDialog(this) == true)
            {
                TryLoadOodle(dlg.FileName);
            }
        }

        private void BtnBrowseSaves_Click(object sender, RoutedEventArgs e)
        {
            using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = Loc.Get("DlgFolderDesc");
                if (Directory.Exists(TxtSavesDir.Text))
                {
                    dlg.SelectedPath = TxtSavesDir.Text;
                }

                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    TxtSavesDir.Text = dlg.SelectedPath;
                    RefreshSavesList();
                }
            }
        }

        private void BtnRefreshSaves_Click(object sender, RoutedEventArgs e)
        {
            RefreshSavesList();
        }

        private void BtnOpenSavesFolder_Click(object sender, RoutedEventArgs e)
        {
            string dir = Environment.ExpandEnvironmentVariables(TxtSavesDir.Text.Trim());
            if (Directory.Exists(dir))
            {
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            else
            {
                MessageBox.Show(this, Loc.Format("DlgFolderMissingMsg", dir), Loc.Get("DlgFolderMissingTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnAnalyze_Click(object sender, RoutedEventArgs e)
        {
            List<SaveFileItem> targets = GetTargetItems(false);
            if (targets.Count == 0)
            {
                MessageBox.Show(this, Loc.Get("DlgSelectSaveMsg"), Loc.Get("DlgInfoTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            await RunBatchAsync(targets, true);
        }

        private async void BtnCleanSelected_Click(object sender, RoutedEventArgs e)
        {
            List<SaveFileItem> targets = GetTargetItems(false);
            if (targets.Count == 0)
            {
                MessageBox.Show(this, Loc.Get("DlgSelectSaveMsg"), Loc.Get("DlgInfoTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            await RunBatchAsync(targets, false);
        }

        private async void BtnCleanAll_Click(object sender, RoutedEventArgs e)
        {
            if (_saveItems.Count == 0)
            {
                MessageBox.Show(this, Loc.Get("DlgListEmptyMsg"), Loc.Get("DlgInfoTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                this,
                Loc.Format("DlgCleanAllMsg", _saveItems.Count),
                Loc.Get("DlgCleanAllTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Yes)
            {
                await RunBatchAsync(_saveItems.ToList(), false);
            }
        }

        private List<SaveFileItem> GetTargetItems(bool all)
        {
            if (all)
            {
                return _saveItems.ToList();
            }

            List<SaveFileItem> checkedItems = _saveItems.Where(delegate(SaveFileItem x) { return x.IsSelected; }).ToList();
            if (checkedItems.Count > 0)
            {
                return checkedItems;
            }

            SaveFileItem current = GridSaves.SelectedItem as SaveFileItem;
            if (current != null)
            {
                return new List<SaveFileItem> { current };
            }

            return new List<SaveFileItem>();
        }

        private async Task RunBatchAsync(List<SaveFileItem> targets, bool dryRun)
        {
            if (_isBusy)
            {
                return;
            }

            if (!_oodle.IsLoaded)
            {
                MessageBox.Show(this, Loc.Get("DlgOodleNotLoadedMsg"), Loc.Get("DlgOodleNotLoadedTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool locationsOnly = (ChkLocationsOnly.IsChecked == true);

            SetBusy(true, false);
            ProgressBarMain.Minimum = 0;
            ProgressBarMain.Maximum = targets.Count;
            ProgressBarMain.Value = 0;

            Log(Loc.Format(dryRun ? "LogBatchStartDry" : "LogBatchStartClean", targets.Count));

            for (int i = 0; i < targets.Count; i++)
            {
                SaveFileItem item = targets[i];
                item.StatusCode = dryRun ? "StatusAnalyzing" : "StatusCleaning";
                UpdateItemStatusText(item);

                SaveOperationResult res = await Task.Run(delegate
                {
                    return SaveCleanerService.ProcessSave(_oodle, item.FilePath, dryRun, locationsOnly);
                });

                if (res.Stats != null && res.Stats.FoundFModelMarker)
                {
                    item.Stats = res.Stats;
                    if (GridSaves.SelectedItem == item)
                    {
                        DisplayStats(res.Stats);
                    }
                }

                if (res.CrcWarning)
                {
                    Log(Loc.Format("LogCrcWarn", item.FileName, res.ExpectedCrc, res.ActualCrc));
                }

                if (!res.Success)
                {
                    item.StatusCode = "StatusError";
                    UpdateItemStatusText(item);
                    Log(Loc.Format("LogFileError", item.FileName, res.ErrorMessage));
                }
                else
                {
                    int targetCount = locationsOnly ? res.Stats.DiscoveredLocationCount : res.Stats.DiscoveredCount;
                    if (targetCount == 0)
                    {
                        item.StatusCode = "StatusNothing";
                        item.StatusCount = 0;
                        UpdateItemStatusText(item);
                        Log(Loc.Format("LogNothing", item.FileName, res.Stats.ExploredCount, res.Stats.DiscoveredLocationCount, res.Stats.DiscoveredOtherCount));
                    }
                    else if (dryRun)
                    {
                        item.StatusCode = "count";
                        item.StatusCount = targetCount;
                        UpdateItemStatusText(item);
                        Log(Loc.Format("LogDryRun",
                            item.FileName,
                            res.Stats.TotalCount,
                            res.Stats.ExploredCount,
                            res.Stats.DiscoveredLocationCount,
                            res.Stats.DiscoveredOtherCount,
                            res.Stats.DefaultCount,
                            res.Stats.HiddenCount));
                    }
                    else
                    {
                        item.StatusCode = "StatusDone";
                        item.StatusCount = 0;
                        UpdateItemStatusText(item);
                        item.SizeBytes = res.FinalSizeBytes;
                        Log(Loc.Format("LogCleaned", item.FileName, res.ReplacedCount, Path.GetFileName(res.BackupPath)));
                    }
                }

                ProgressBarMain.Value = i + 1;
            }

            Log(Loc.Get("LogBatchDone"));
            SetBusy(false, false);
        }

        private void GridSaves_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SaveFileItem item = GridSaves.SelectedItem as SaveFileItem;
            if (item != null && item.Stats != null && item.Stats.FoundFModelMarker)
            {
                DisplayStats(item.Stats);
            }
            else
            {
                ResetStatsPanel();
            }
        }

        private void DisplayStats(MarkerStats stats)
        {
            StatTotal.Text = stats.TotalCount.ToString();
            StatExplored.Text = stats.ExploredCount.ToString();
            StatLocations.Text = stats.DiscoveredLocationCount.ToString();
            StatOther.Text = stats.DiscoveredOtherCount.ToString();
            StatDefault.Text = stats.DefaultCount.ToString();
            StatHidden.Text = stats.HiddenCount.ToString();
        }

        private void ResetStatsPanel()
        {
            StatTotal.Text = "—";
            StatExplored.Text = "—";
            StatLocations.Text = "—";
            StatOther.Text = "—";
            StatDefault.Text = "—";
            StatHidden.Text = "—";
        }

        private void SetBusy(bool busy, bool indeterminate)
        {
            _isBusy = busy;
            BtnAnalyze.IsEnabled = !busy;
            BtnCleanSelected.IsEnabled = !busy;
            BtnCleanAll.IsEnabled = !busy;
            BtnBrowseSaves.IsEnabled = !busy;
            BtnRefreshSaves.IsEnabled = !busy;
            BtnSelectOodle.IsEnabled = !busy;
            ChkLocationsOnly.IsEnabled = !busy;
            ProgressBarMain.IsIndeterminate = indeterminate;
        }

        private void Log(string message)
        {
            string line = string.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, message, Environment.NewLine);
            TxtLog.AppendText(line);
            TxtLog.ScrollToEnd();
        }
    }
}
