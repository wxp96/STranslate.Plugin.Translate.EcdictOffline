# STranslate.Plugin.Translate.EcdictOffline

基于 [ECDICT](https://github.com/skywind3000/ECDICT) SQLite（`stardict.db`）的 STranslate 离线英文音标词典插件。

## 特性
- **完全离线、毫秒级查词**：只读模式打开 `stardict.db`，不产生 WAL/SHM 锁文件。
- **原生音标 UI**：展示 IPA 音标（无音标词形自动回查原型补全）、词性分组中文释义、可选英文释义、词形变化（复数/过去式/分词/比较级等）以及四六级/考研/雅思/托福/牛津3000/柯林斯星级标签。
- **备份与升级友好**：大词典文件默认放在插件缓存目录或用户自定义外置路径，升级插件不丢失，WebDAV/S3 云端备份保持轻量。

## 使用方法
1. 从 [skywind3000/ECDICT Releases](https://github.com/skywind3000/ECDICT/releases) 下载 `ecdict-sqlite-28.zip` 并解压出 `stardict.db`。
2. 在插件设置中点击 **浏览...** 选中 `stardict.db`（或直接放入设置页提示的默认缓存目录）。
3. 朗读发音直接使用 STranslate 主界面 TTS 按钮/快捷键（配合 `Edge Direct TTS` 插件）。

## 本地打包 `.spkg`（Windows / .NET 10 SDK）
```powershell
dotnet build STranslate.Plugin.Translate.EcdictOffline/STranslate.Plugin.Translate.EcdictOffline.csproj -c Release
```
产物位于：`.artifacts/plugins/STranslate.Plugin.Translate.EcdictOffline.spkg`，直接拖入 STranslate 插件页即可安装。
