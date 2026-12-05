using Microsoft.Extensions.Logging;
using STranslate.Plugin.Translate.EcdictOffline.View;
using STranslate.Plugin.Translate.EcdictOffline.ViewModel;
using System.IO;
using System.Windows.Controls;

namespace STranslate.Plugin.Translate.EcdictOffline;

public class Main : DictionaryPluginBase
{
    private Control? _settingUi;
    private SettingsViewModel? _viewModel;
    private Settings Settings { get; set; } = null!;
    private IPluginContext Context { get; set; } = null!;

    public override Control GetSettingUI()
    {
        _viewModel ??= new SettingsViewModel(Context, Settings);
        _settingUi ??= new SettingsView { DataContext = _viewModel };
        return _settingUi;
    }

    public override void Init(IPluginContext context)
    {
        Context = context;
        Settings = context.LoadSettingStorage<Settings>();

        try
        {
            SQLitePCL.Batteries_V2.Init();
        }
        catch (Exception ex)
        {
            Context.Logger.LogWarning(ex, "SQLitePCL Batteries_V2 initialization warning.");
        }
    }

    public override void Dispose()
    {
        _viewModel?.Dispose();
    }

    public override async Task TranslateAsync(string content, DictionaryResult result, CancellationToken cancellationToken = default)
    {
        var query = NormalizeQuery(content);
        if (string.IsNullOrWhiteSpace(query) || ContainsChinese(query))
        {
            result.ResultType = DictionaryResultType.NoResult;
            return;
        }

        var dbPath = EcdictRepository.ResolveDatabasePath(Context, Settings);
        if (!File.Exists(dbPath))
        {
            result.ResultType = DictionaryResultType.Error;
            result.Text = $"未找到离线词典文件 stardict.db：{dbPath}\n请在插件设置中配置路径，或将 stardict.db 放到默认缓存目录。";
            return;
        }

        try
        {
            var entry = await EcdictRepository.QueryWordAsync(dbPath, query, cancellationToken);
            if (entry == null)
            {
                result.ResultType = DictionaryResultType.NoResult;
                return;
            }

            // 若当前词形本身缺少音标且存在原型（exchange 0:lemma），顺带查询原型补全音标
            EcdictEntry? lemmaEntry = null;
            if (string.IsNullOrWhiteSpace(entry.Phonetic))
            {
                var lemma = EcdictParser.ExtractLemma(entry.Exchange);
                if (!string.IsNullOrWhiteSpace(lemma) &&
                    !lemma.Equals(entry.Word, StringComparison.OrdinalIgnoreCase))
                {
                    lemmaEntry = await EcdictRepository.QueryWordAsync(dbPath, lemma, cancellationToken);
                }
            }

            EcdictParser.PopulateResult(entry, lemmaEntry, Settings, result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Context.Logger.LogError(ex, "ECDICT offline lookup failed for '{Word}'.", query);
            result.ResultType = DictionaryResultType.Error;
            result.Text = $"离线词典查询失败：{ex.Message}";
        }
    }

    private static string NormalizeQuery(string content)
    {
        return content.Trim().Trim('.', ',', ';', ':', '!', '?', '"', '\'', '(', ')').Trim();
    }

    private static bool ContainsChinese(string text)
    {
        foreach (var ch in text)
        {
            if (ch is >= '\u4E00' and <= '\u9FFF' or >= '\u3400' and <= '\u4DBF')
                return true;
        }

        return false;
    }
}
