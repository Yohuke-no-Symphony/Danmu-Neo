<p align="center">
  <img src="Sources/Yohuke.DanmuNeo/Assets/favicon.png" width="112" alt="Yohuke Danmu Neo 图标" />
</p>

<h1 align="center">Yohuke Danmu Neo</h1>

<p align="center">在一个窗口里看 B 站直播、收弹幕、发同传。</p>

<p align="center">
  <a href="https://github.com/Yohuke-no-Symphony/Danmu-Neo/releases">下载</a> ·
  <a href="#快速开始">快速开始</a> ·
  <a href="docs/usage.md">使用说明</a>
</p>

![Yohuke Danmu Neo 直播工作台](Screenshots/1.webp)

## 功能

- 直播追帧，弹幕、SC、大航海、礼物和红包分开显示。
- 发同传、按时间轴发歌词、按规则转发弹幕。
- 管理多个直播间和 B 站账号，拖动面板并保存自己的布局。
- 给直播打点、保存原分辨率截图，导出发送历史和直播记录。

## 快速开始

Windows x64 下载 `*-win-x64-setup.exe`。Apple 芯片 Mac 下载 `*-osx-arm64.dmg`，把应用拖进「应用程序」。首次打开遇到系统提示时，按 DMG 里的《首次打开说明》操作。

1. 打开 **设置 → 账号登录 → 新增账号**，用哔哩哔哩 App 扫码登录。
2. 在 **工作区** 面板右键点击 **默认工作区**，选 **添加直播间**。可以用主播昵称、UID 或房间号查找。
3. 选中直播间，在标题栏点 **监听**。要看画面，在 **追帧** 面板点播放。
4. 在 **输入框** 写好译文，按 **Enter** 或点 **发送**。

## 从源码运行

安装 .NET 10 SDK 后执行以下命令。

```sh
git clone --recurse-submodules https://github.com/Yohuke-no-Symphony/Danmu-Neo.git
cd Danmu-Neo
dotnet run --project Sources/Yohuke.DanmuNeo/Yohuke.DanmuNeo.csproj
```

测试和打包命令见[构建与发布](docs/building.md)。

## 许可证

[GPLv3](LICENSE)
