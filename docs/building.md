# 构建与发布

[从源码运行](../README.md#从源码运行)

## 构建和测试

安装 .NET 10 SDK，在仓库根目录执行以下命令。`Core` 子模块提供 B 站 API、协议模型和服务。

```sh
git submodule update --init --recursive
dotnet restore Sources/Yohuke.DanmuNeo.sln
dotnet build Sources/Yohuke.DanmuNeo.sln --no-restore
dotnet test Sources/Yohuke.DanmuNeo.sln --no-restore
```

应用测试位于 `Sources/Yohuke.DanmuNeo.Tests`。可以给 `dotnet test` 加 `--filter` 运行受本次改动影响的测试。构建和测试依次执行，避免争用 Avalonia 生成文件。

生成当前平台的发布目录可用 `dotnet publish Sources/Yohuke.DanmuNeo/Yohuke.DanmuNeo.csproj -c Release`。

## 打包

使用 PowerShell 7.2 或更新版本运行 [release.ps1](../release.ps1)。打包 Windows x64 需要 NSIS 3.11 或更新版本。在 macOS 上可用 `brew install makensis` 安装。

```powershell
pwsh -NoProfile -File ./release.ps1
```

在 macOS 上默认同时生成 Windows x64 和 macOS ARM64 安装包。在 Windows 上默认生成 Windows x64 安装包。只打一个平台时，指定对应目标。

```powershell
pwsh -NoProfile -File ./release.ps1 -RuntimeIdentifier win-x64
pwsh -NoProfile -File ./release.ps1 -RuntimeIdentifier osx-arm64
```

macOS 目标需要在 macOS 上运行。只打 macOS 包时无需安装 NSIS。Windows 编译器可以通过 `-NsisPath` 指定，也可放在 `PATH` 或 Windows 的标准 NSIS 安装目录。

默认产物在 `Artifacts/Publish/`。安装包已包含 .NET 运行时和语言包。

| 平台 | 安装包 |
| --- | --- |
| Windows x64 | `Yohuke-Danmu-Neo-{版本}-win-x64-setup.exe` |
| macOS ARM64 | `Yohuke-Danmu-Neo-{版本}-osx-arm64.dmg` |

版本默认取项目的 `AssemblyVersion`，可用 `-Version` 覆盖。指定版本时使用两到四段数字，每段最多 65534。`-Clean` 会清空整个输出目录。使用 `-SkipRestore` 前需还原所选目标的依赖。

### Windows 安装器

安装器默认面向当前用户，也可以在向导中选所有用户。两种安装范围使用不同目录，升级时会运行同一范围的旧卸载器。可以从「已安装的应用」或开始菜单卸载，卸载会保留用户数据和额外放入安装目录的文件。

静默安装用 `/S`，可选 `/CurrentUser` 或 `/AllUsers`，后者需要管理员权限。`/DesktopShortcut` 会创建桌面快捷方式。自定义目录参数 `/D=` 放在最后，路径有空格也无需单独加引号。安装或卸载前先关闭应用。

把下面命令中的版本号换成实际安装包的版本。

```powershell
Start-Process -FilePath ./Yohuke-Danmu-Neo-0.0.2-win-x64-setup.exe -Wait `
    -ArgumentList '/S /CurrentUser /DesktopShortcut /D=C:\Apps\Danmu Neo'
```

静默卸载用 `Uninstall.exe /S /CurrentUser` 或 `Uninstall.exe /S /AllUsers`，范围与安装时一致。

### macOS DMG

默认使用 ad hoc 签名。使用 Developer ID 签名时指定 `-MacCodeSignIdentity`，公证另行提交。DMG 内含 App、Applications 快捷方式和[首次打开说明](../Packaging/macOS/README.txt)。

```powershell
pwsh -NoProfile -File ./release.ps1 -RuntimeIdentifier osx-arm64 -MacCodeSignIdentity "Developer ID Application: Example Company (TEAMID)"
```

### 安装器测试

安装 Pester 5.7.1 或更新版本后，可以运行发布脚本和 NSIS 清单测试。

```powershell
pwsh -NoProfile -Command "Invoke-Pester -Path ./Sources/Yohuke.DanmuNeo.Tests/Release.Tests.ps1,./Sources/Yohuke.DanmuNeo.Tests/WindowsInstaller.Tests.ps1 -CI"
```

Windows 安装生命周期测试需要在已安装 NSIS 的管理员 PowerShell 中运行。测试会编译并运行安装器，使用独立的注册表键、安装目录和快捷方式。

```powershell
pwsh -NoProfile -Command "Invoke-Pester -Path ./Sources/Yohuke.DanmuNeo.Tests/WindowsInstaller.Integration.Tests.ps1 -CI"
```

## 语言包

语言源文件位于 [I18n/Languages](../Sources/Yohuke.DanmuNeo/I18n/Languages)。新增翻译可以复制现有 JSON，设置 `LanguageName` 和 `LanguageID`，保留 `Strings` 中的键和 `{0}` 等参数。英文提供回退文本。

构建和打包时会把语言包放到可执行文件旁的 `i18n/`。macOS App 对应 `Contents/MacOS/i18n/`。翻译文件放入目录后，重启应用即可在设置中选用。
