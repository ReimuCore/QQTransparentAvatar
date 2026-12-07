# QQTransparentAvatar · QQ 透明头像上传工具

通过**已登录的本机 NapCat**，上传并保留 QQ 头像的 PNG 透明背景。提供简单的 Windows 桌面窗口，方便选图、核对账号和执行上传。

支持拖入图片、棋盘格/深浅底色预览、账号核对、旧头像备份，以及上传后的真实透明像素检查。

界面采用 Win98 风格，项目的核心功能是透明头像上传。

![应用界面示意](docs/screenshot.png)

**[下载 Windows 版 v1.0.3](dist/QQTransparentAvatar-v1.0.3.zip?raw=true)** · [更新记录](CHANGELOG.md) · [MIT 许可证](LICENSE)

> 这是头像上传工具，不是 QQ 登录器。它依赖本机 NapCat 已经能够正常登录目标账号，不提供独立登录、解封或绕过账号限制的能力。

## 运行依赖

| 组件 | 要求 | 用途 |
| --- | --- | --- |
| Windows | x64 桌面环境 | 运行 WinForms 窗口 |
| .NET | **.NET 9 Windows Desktop Runtime** | 运行图形界面；普通用户不需要 SDK |
| Node.js | 功能最低要求 18；建议使用仍受支持的 LTS 版本 | 本机 NapCat 通信和头像下载，无需 `npm install` |
| NapCatQQ | 本机部署，管理端可用，并支持本文列出的接口 | 复用已登录 QQ 的头像设置能力 |
| QQ | 能被当前 NapCat 正常登录的版本 | 实际上传头像 |

运行时下载：[.NET 9](https://dotnet.microsoft.com/download/dotnet/9.0)（选择 Windows Desktop Runtime）、[Node.js](https://nodejs.org/en/download)、[NapCat 文档](https://napneko.pages.dev/)。

**维护说明：**当前构建目标是 `net9.0-windows`。根据 [微软支持策略](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)，.NET 9 已于 2026-11-10 结束官方支持；长期维护应迁移到受支持的目标框架，例如 .NET 10 LTS。本项目保留当前已验证的构建目标，没有内置运行时或自动更新系统组件。[Node.js 支持状态](https://nodejs.org/en/about/previous-releases)也应一并检查。

## 安装与首次配置

1. 下载上面的 ZIP，**完整解压到固定、可写的目录**。保留 DLL、JSON 和 `backend.mjs`，不要只复制 EXE，也不要长期从压缩包临时预览目录运行。
2. 双击 `QQTransparentAvatar.exe`，点击右上角“设置”。
3. 选择 NapCat 安装目录。Shell 版应选择包含 `NapCatWinBootMain.exe` 的目录，程序会尝试查找管理配置。
4. 若未自动找到配置，手动选择该实例使用的 `webui.json`。常见位置如下，其中版本号以你的安装为准：

   ```text
   NapCat安装目录/
     versions/<QQ版本>/resources/app/napcat/config/webui.json
   ```

5. Node.js 会从默认安装位置和 `PATH` 中查找。若未找到，在设置中手动选择 `node.exe`。
6. 在“目标 QQ”填写**完整 QQ 号**，在 NapCat 登录相同账号，再点击“检测登录”。公开版不预填任何账号或个人安装路径。

程序从管理配置读取端口和 Token，仅连接 `127.0.0.1`。默认管理端口通常是 `6099`，实际以配置为准。**不用额外开启 OneBot HTTP 服务或 WebSocket 服务，也不用复制 Token 到本工具。**

“启动 NapCat”按钮只适用于上述 Windows Shell 启动器：它会把填写的 QQ 号作为启动参数。若现有 NapCat 登录的是其他账号，请先关闭该次 NapCat，再启动目标账号；扫码或登录确认由使用者完成。其他部署方式请自行启动 NapCat。

## 设置头像

1. 选择或拖入 PNG 图片。
2. 切换棋盘格、深色或浅色底色，确认透明区域。
3. 检查“目标 QQ”和当前登录账号是否一致。
4. 点击“上传透明头像”，等待结果。

图片必须为正方形 PNG，边长不超过 `4096` 像素、文件不超过 `20 MB`，而且**实际含有透明或半透明像素**。只改扩展名，或在完全不透明图片里保留空的 Alpha 通道，都不能获得透明背景。

上传流程会备份旧头像，在备份后重新核对账号和在线状态，然后上传一次。PNG 字节不会在本工具中转成 JPG。完成后读取 QQ 返回的 `100px` 和 `640px` 头像，检查真实像素的透明度。

“上传成功”表示接口接受了请求；“透明背景已保留”还需要服务器返回的新头像通过像素检查。头像缓存未更新、下载失败或无法确认新图时，会显示“透明效果暂待确认”。不同 QQ 客户端的显示仍需实际查看。

## 配置与本地数据

所有工具自身的数据都在 EXE 旁边的 `data/`，不会修改 NapCat 原配置。

| 位置 | 内容 |
| --- | --- |
| `data/settings.json` | QQ 号、安装路径、配置路径、Node.js 路径、上次选择的图片路径 |
| `data/results/*-before-*` | 上传前下载的旧头像备份 |
| `data/results/*-after-*` | 上传后下载的头像 |
| `data/results/*-result.json` | 时间、账号、文件路径、接口结果及图片校验信息 |

设置文件示意（路径需自行替换，**不要加入真实 Token**）：

```json
{
  "Uin": "你的完整QQ号",
  "NapCatRoot": "D:\\Apps\\NapCat",
  "ConfigPath": "D:\\Apps\\NapCat\\versions\\QQ版本\\resources\\app\\napcat\\config\\webui.json",
  "NodePath": "C:\\Program Files\\nodejs\\node.exe",
  "LastImage": ""
}
```

管理 Token 只在内存中使用，不进入命令行、日志或结果文件。结束时会注销本工具创建的临时管理会话。程序不读取聊天记录，不发送聊天消息，也不自动重试上传。备份失败会记录在结果中，不能保证每次都能取到旧头像。

## 技术实现与接口

- **界面：**C# / .NET WinForms，自绘标题栏、立体边框、按钮和透明底色预览。
- **像素检查：**System.Drawing，读取真实 Alpha 像素，避免只凭 PNG 扩展名或透明通道头判断。
- **通信组件：**Node.js 内置 `fetch`、文件系统和加密模块，无额外 npm 依赖。
- **进程通信：**WinForms 启动后台 Node 进程，用逐行 JSON 交换状态；Token 不通过启动参数传递。

本版使用的 NapCat 管理接口：

| 接口 | 使用方式 |
| --- | --- |
| `POST /api/auth/login` | 按本机配置完成管理端认证 |
| `POST /api/Debug/call` | 调用 `get_login_info`、`get_status` 和 `set_qq_avatar` |
| `POST /api/auth/logout` | 注销本次临时管理会话 |

NapCat 的 `set_qq_avatar` 支持图片路径，见 [官方接口文档](https://napneko.pages.dev/develop/api/doc#set-qq-avatar-%E8%AE%BE%E7%BD%AEqq%E5%A4%B4%E5%83%8F-normal)。本版调用链是本地文件解析 → `UserApi.setQQAvatar(path)` → QQ 原生 `getProfileService().setHeader(path)`。QQ 内核最终如何处理和显示图片仍由 QQ 决定。

头像备份和校验从腾讯 `https://q1.qlogo.cn/g` 下载头像。应用运行时只访问本机 NapCat 管理端和此头像读取接口。

**兼容边界：**需要 NapCat 提供上述管理端调试接口；只支持同一台 Windows 电脑上的文件路径；不直接支持远程 NapCat、Linux/Docker 容器内路径或管理端两步验证。程序不会自动调整安全设置。其他 NapCat 版本请先用“检测登录”确认接口兼容。

## 常见问题

| 现象 | 检查方法 |
| --- | --- |
| 提示缺少 .NET | 安装 Windows Desktop Runtime，不是只装 ASP.NET Core Runtime |
| 找不到 Node.js | 安装受支持的 Node.js LTS，或在设置中选择 `node.exe` |
| NapCat 尚未运行 | 启动 NapCat，核对管理配置及端口，并完成 QQ 登录 |
| 登录账号不一致 | 在 NapCat 切换到目标账号，再重新检测；工具不会自动改用另一个号 |
| 无法管理认证、接口不存在 | 检查是否选择了当前实例的配置；旧版或不同部署的接口可能不兼容 |
| PNG 没有透明像素 | 在图片编辑器里删除背景，并导出带透明区域的 PNG |
| 请求中断、状态未确认 | 先在 QQ 检查实际头像，再决定是否重试，避免重复上传 |
| 上传后还是旧头像 | 重新打开相关聊天或稍候检查；接口成功不代表客户端缓存已经刷新 |
| 重开后设置/备份不见了 | 检查是否从临时预览目录运行；请把完整文件夹解压到固定目录 |

## 从源码构建

开发环境需 **.NET 9 SDK**（含 Windows Desktop 引用程序集）、Node.js 和 PowerShell。运行时与 SDK 不是同一项依赖。

```powershell
# 构建、测试并生成 dist/ 下的发布包
.\scripts\build.ps1

# 单独运行通信逻辑测试，不连接真实 QQ
node --test .\tests\backend.test.mjs

# 单独编译
dotnet publish .\src\QQTransparentAvatar.csproj -c Release -o .\artifacts\app

# 自绘控件尺寸、最小化恢复和缩放检查，不联网
.\artifacts\app\QQTransparentAvatar.exe --paint-test .\artifacts\paint-test.json
```

后端包含 7 项隔离测试；界面包含 92 项绘制回归检查。它们不修改真实 QQ 头像。另有真实 NapCat 连接与透明头像上传的本机验证记录；完整鼠标点击流程尚未完成自动化验证。

## 项目结构

```text
src/       WinForms 界面、像素检查与 Node 通信组件
tests/     后端隔离测试
scripts/   构建、测试、打包脚本
docs/      界面示意
dist/      可下载的干净发布包
```

运行数据、真实头像、NapCat 配置、令牌和开发环境文件均不应提交到仓库。反馈问题时请提供应用版本、NapCat 版本、系统环境和脱敏后的错误信息，不要上传 `webui.json`。

## 许可与致谢

项目采用 [MIT License](LICENSE)。应用未内置 QQ、NapCat、Node.js 或 .NET 安装包；这些组件的许可和使用约束分别以各自项目为准。感谢 [NapCatQQ](https://napneko.pages.dev/) 提供的本机 QQ 接口能力。
