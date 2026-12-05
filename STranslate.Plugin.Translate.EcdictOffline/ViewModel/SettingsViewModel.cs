using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.ComponentModel;
using System.IO;

namespace STranslate.Plugin.Translate.EcdictOffline.ViewModel;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly IPluginContext _context;
    private readonly Settings _settings;

    public string DefaultDatabasePath { get; }

    [ObservableProperty]
    public partial string DatabasePath { get; set; }

    [ObservableProperty]
    public partial bool ShowEnglishDefinition { get; set; }

    [ObservableProperty]
    public partial bool ShowExamTags { get; set; }

    [ObservableProperty]
    public partial string DatabaseStatus { get; set; } = string.Empty;

    public SettingsViewModel(IPluginContext context, Settings settings)
    {
        _context = context;
        _settings = settings;
        DefaultDatabasePath = Path.Combine(context.MetaData.PluginCacheDirectoryPath, "stardict.db");

        DatabasePath = settings.DatabasePath;
        ShowEnglishDefinition = settings.ShowEnglishDefinition;
        ShowExamTags = settings.ShowExamTags;

        PropertyChanged += OnPropertyChanged;
        _ = RefreshDatabaseStatusAsync();
    }

    [RelayCommand]
    private void BrowseDatabase()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select ECDICT stardict.db",
            Filter = "SQLite Database (*.db;*.sqlite;*.sqlite3)|*.db;*.sqlite;*.sqlite3|All Files (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() == true)
        {
            DatabasePath = dialog.FileName;
        }
    }

    [RelayCommand]
    private async Task RefreshDatabaseStatusAsync()
    {
        var activePath = EcdictRepository.ResolveDatabasePath(_context, _settings);
        var (exists, count, error) = await EcdictRepository.CheckDatabaseAsync(activePath);

        if (!exists)
        {
            DatabaseStatus = $"未找到词典文件：{activePath}";
        }
        else if (!string.IsNullOrWhiteSpace(error))
        {
            DatabaseStatus = $"词典文件异常：{error}";
        }
        else
        {
            DatabaseStatus = $"已就绪：{count:N0} 词条（{activePath}）";
        }
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(DatabasePath):
                _settings.DatabasePath = DatabasePath;
                _context.SaveSettingStorage<Settings>();
                _ = RefreshDatabaseStatusAsync();
                break;
            case nameof(ShowEnglishDefinition):
                _settings.ShowEnglishDefinition = ShowEnglishDefinition;
                _context.SaveSettingStorage<Settings>();
                break;
            case nameof(ShowExamTags):
                _settings.ShowExamTags = ShowExamTags;
                _context.SaveSettingStorage<Settings>();
                break;
        }
    }

    public void Dispose()
    {
        PropertyChanged -= OnPropertyChanged;
    }
}
