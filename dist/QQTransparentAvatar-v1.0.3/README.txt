QQTransparentAvatar - QQ 透明头像上传工具 v1.0.3

运行依赖：Windows x64、.NET 9 Windows Desktop Runtime、受支持的 Node.js LTS、已能登录目标账号的本机 NapCat。
本包不包含这些运行环境。当前目标框架 .NET 9 已结束官方支持，长期维护应升级目标框架；完整说明见仓库 README.md。

1. 完整解压到固定、可写的文件夹，再双击 QQTransparentAvatar.exe。不要只复制 EXE。
2. 点击“设置”，选择本机 NapCat 安装目录、管理配置 webui.json 和 node.exe。
3. 填写自己的完整 QQ 号，在 NapCat 登录相同账号，再点击“检测登录”。
4. 选择或拖入正方形透明 PNG，确认预览后点击“上传透明头像”。
5. “查看备份”可打开旧头像、新头像和本次结果。

图片限制：正方形，最大4096像素，最大20MB，实际存在透明或半透明像素。
管理端通过本机127.0.0.1连接，无需额外开启OneBot HTTP或WebSocket服务。
“启动 NapCat”仅适用于包含 NapCatWinBootMain.exe 的 Windows Shell 目录。
若登录账号不一致，请先在NapCat切换账号。工具不会自动改用其他账号。
管理端两步验证、远程部署和容器文件路径暂不支持。

设置和结果位于EXE旁边的data目录。Token不会保存到本工具的设置、日志或结果中。
接口成功不等于所有QQ客户端立即刷新；结果未确认时先检查QQ中的实际头像，再决定是否重试。
程序不会读取聊天记录、发送聊天消息或自动重复上传。

v1.0.3：统一项目和应用名称，突出透明头像上传用途。
v1.0.2：移除个人默认配置，完善公开仓库与说明。
v1.0.1：修复零尺寸标题栏绘制异常，并通过92项绘制回归检查。

源码按MIT许可证提供，详见LICENSE。QQ、NapCat、Node.js和.NET分别遵循其自身许可及使用约束。
