namespace STranslate.Plugin.Translate.EcdictOffline;

public class Settings
{
    /// <summary>
    /// 自定义 stardict.db 路径（留空则默认读取插件缓存目录下的 stardict.db）
    /// </summary>
    public string DatabasePath { get; set; } = string.Empty;

    /// <summary>
    /// 是否同时显示英文释义（definition 字段）
    /// </summary>
    public bool ShowEnglishDefinition { get; set; } = false;

    /// <summary>
    /// 是否显示考试标签与词频星级（四六级/考研/雅思/托福/柯林斯/牛津3000）
    /// </summary>
    public bool ShowExamTags { get; set; } = true;
}
