# RoomItemTransformUI

gogh 装修 mod：**点家具就能调位置 / 旋转 / 大小**。

- 快捷键：`F5` 开关 · `H` 隐藏 · `Ctrl+G` 精调 · `X`/`Y`/`Z` 锁轴 · `M` 切 拖拽/滚轮 · `Esc` 退出
- 大小 0.1~10（官方 0.5~2）；复制/粘贴坐标按世界坐标（跨父级也对齐）；设置入口：ModSettingsHub
- 安装：DLL 放 `<gogh>\Mods\`（需要 `ModSettingsHub.Api.dll`）
- 构建：`dotnet build -c Release -p:GameDir="<gogh 安装目录>"` · 教程：`使用教程_中文.md`

文件：`ItemTransformUIMod.cs` · `使用教程_中文.md` · `RoomItemTransformUI.csproj`
