namespace AStoryWealth.Installer;

public partial class MainWindow
{
    // ---------- page 3: install ----------

    /// <summary>Fresh start from Setup: empty log, counters and buttons.</summary>
    private void ClearInstallPage()
    {
        ClearLog();
        ResetRunState();
        BtnResume.IsVisible = BtnRetry.IsVisible = BtnInstallBack.IsVisible = false;
    }

    /// <summary>Per-run state that must not leak from one attempt into the next.</summary>
    private void ResetRunState()
    {
        TxtItem.ClearValue(TextBlock.ForegroundProperty);
        TxtItem.Text = "";
        TxtSpeed.Text = "";
        TxtCounts.Text = "";
        PbOverall.Value = 0;
        ShowDownloads([]);
    }

    /// <summary>One row per file downloading now: name, MB done of its size and speed, and its own bar. Rows are reused.</summary>
    private void ShowDownloads(IReadOnlyList<InstallRunner.DownloadSlot>? slots)
    {
        slots ??= [];
        while (PnlDownloads.Children.Count > slots.Count) PnlDownloads.Children.RemoveAt(PnlDownloads.Children.Count - 1);
        while (PnlDownloads.Children.Count < slots.Count)
        {
            var name = new TextBlock { Classes = { "sub" }, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
            var size = new TextBlock { Classes = { "sub" }, Margin = new Avalonia.Thickness(12, 0, 0, 0) };
            Grid.SetColumn(size, 1);
            var bar = new ProgressBar { Height = 6, MinHeight = 6, Minimum = 0, Maximum = 100 };
            PnlDownloads.Children.Add(new StackPanel
            {
                Spacing = 3,
                Children = { new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { name, size } }, bar },
            });
        }
        for (var i = 0; i < slots.Count; i++)
        {
            var d = slots[i];
            var row = (StackPanel)PnlDownloads.Children[i];
            var grid = (Grid)row.Children[0];
            ((TextBlock)grid.Children[0]).Text = ShortModName(d.Label);
            ((TextBlock)grid.Children[1]).Text = (d.MbTotal > 0 ? $"{Mb(d.MbDone)} of {Mb(d.MbTotal)}" : Mb(d.MbDone)) + $"  ·  {d.MbPerSec:F1} MB/s";
            ((ProgressBar)row.Children[1]).Value = d.Percent;
        }
        PnlDownloads.IsVisible = slots.Count > 0;

        static string Mb(double mb) => mb >= 1000 ? $"{mb / 1000:F2} GB" : $"{mb:F0} MB";
    }

    /// <summary>Install page controls and the left nav follow whether a run is active.</summary>
    private void SetRunning(bool running)
    {
        BtnCancel.IsVisible = running;
        if (running) { BtnResume.IsVisible = BtnRetry.IsVisible = BtnInstallBack.IsVisible = BtnOpenPage.IsVisible = false; }
        else BtnOpenPage.IsVisible = false;
        Nav.IsEnabled = !running;
    }

    /// <summary>A run stopped without finishing: offer to continue it or go back to Setup.</summary>
    private void OfferContinue(bool retryFailedOnly)
    {
        TxtSpeed.Text = "";
        ShowDownloads([]);
        BtnRetry.IsVisible = retryFailedOnly;
        BtnResume.IsVisible = !retryFailedOnly;
        BtnInstallBack.IsVisible = true;
    }

    private void OnInstallBack(object? sender, RoutedEventArgs e)
    {
        if (_installing) return;
        ApplyResumeGroups();
        ShowPage(1);
    }

    private void OnOpenModPage(object? sender, RoutedEventArgs e)
    {
        if (ManualDownloader.CurrentUrl is { } url) ManualDownloader.OpenPage(url);
    }

    private async void OnPickWatchDir(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        { Title = "Choose where your browser saves downloads", AllowMultiple = false });
        if (folders.Count > 0) TxtWatchDir.Text = folders[0].Path.LocalPath;
    }
}
