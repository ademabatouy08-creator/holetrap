// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class ConsoleViewModel : NotifyPropertyChangedViewModel
{
    private string _logText = string.Empty;

    public ConsoleViewModel()
    {
        RefreshCommand = new RelayCommand(Refresh);
        Refresh();
    }

    public string LogText
    {
        get => _logText;
        set
        {
            if (_logText == value) return;
            _logText = value;
            OnPropertyChanged();
        }
    }

    public IRelayCommand RefreshCommand { get; }

    public void Refresh()
    {
        try
        {
            string path = Path.Combine(Paths.Logs, "latest.log");
            if (!File.Exists(path))
            {
                LogText = Strings.Menu_Console_NoLog;
                return;
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            const int maxChars = 24000;
            using var reader = new StreamReader(stream);
            if (stream.Length > maxChars)
                stream.Seek(-maxChars, SeekOrigin.End);

            LogText = reader.ReadToEnd().Replace("\0", string.Empty);
        }
        catch (Exception ex)
        {
            LogText = ex.Message;
        }
    }
}
