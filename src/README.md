# BuBu 1.7.2 · Mod source

[构建步骤 / Build guide](构建说明.md) · [自定义皮肤 / Custom skins](../docs/custom-skins.md)

| 文件 / Files | 职责 / Purpose |
|---|---|
| Main.cs, MenuInput.cs | 启动、场景与菜单输入 / Startup and input handling |
| SkinMenuView.cs, CustomLibrary.cs, Clips.cs, UI/ | 换肤窗口与动画预览 / Menu and animated previews |
| SkinCatalog.cs, SkinSwitch.cs | 外观注册、选择、材质替换 / Catalog, selections and material binding |
| NecoSpine.cs, PieberrySpine.cs, A18Spine.cs, PresetArt/, A18/ | 战斗角色专用骨骼和图集 / Battle rigs and atlases |
| LegacySkinImport.cs, TexturePack.cs, Official-1.5.4.pak | 旧格式迁移与预设基准资源 / Legacy migration and baseline presets |

保留 `Official-1.5.4.pak` 文件名。它是嵌入资源，玩家无需单独安装。旧仓库里的 `MenuArt/` 未参与 1.7.2 构建。

Keep the baseline PAK filename unchanged. It is embedded during the build. Legacy `MenuArt/` files are unused by 1.7.2.
