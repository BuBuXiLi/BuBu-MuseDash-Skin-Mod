# BuBu · Muse Dash Custom Skins

**1.7.2** · 布布西里 / BuBuXiLi · Windows · MelonLoader

[下载最新正式版 / Latest release](https://github.com/BuBuXiLi/BuBu-MuseDash-Skin-Mod/releases/latest)　·　[安装自定义皮肤 / Custom skins](docs/custom-skins.md)　·　[构建 / Build](src/构建说明.md)

1.7.2 将阿米娅的内置战斗外观从「玉米阿米娅」更新为「寰宇独奏」。在「角色换肤」里选择阿米娅即可预览。主界面和胜负结算沿用原有效果。八套预设随 DLL 一起安装。

Version 1.7.2 replaces Amiya’s Corn preset with **Cosmic Solo** in battle. Select Amiya in the skin menu to preview it. The home screen and results are unchanged. All eight presets ship in one DLL.

<img src="docs/amiya-cosmic-solo.png" width="460" alt="阿米娅 · 寰宇独奏 / Amiya · Cosmic Solo">

*Fever 挥剑 · 使用战斗资源离线渲染 / Fever slash rendered offline from the battle assets.*

## 安装与更新 / Install or update

1. 退出游戏。已安装 MelonLoader 的玩家请下载 `Muse_Dash_Custom_Skins_1.7.2.zip`，把 `Mods/bubu.dll` 放进游戏根目录的 `Mods` 文件夹。
2. 更新时覆盖同名 DLL，旧版备份移到 `Mods` 之外。保留个人设置及 `Custom Skin`。从早期双文件版升级时，首次迁移完成前请保留原来的 `Mods/bubu.pak`。
3. 启动游戏，点击商店上方的「角色换肤」。左侧选角色，右侧预览外观，点击「应用并保存」。选「原版」可关闭该角色的换肤。

1. Close the game. With MelonLoader installed, download `Muse_Dash_Custom_Skins_1.7.2.zip` and put `bubu.dll` in the game's `Mods` folder.
2. Replace the old DLL. Keep backups outside `Mods` and retain your settings and `Custom Skin` folders. If upgrading from the legacy two-file edition, leave `Mods/bubu.pak` in place until the first migration finishes.
3. Open **角色换肤** above the Shop, select a character on the left, preview a skin on the right and choose **应用并保存** (Apply and save). Choose **原版** to restore the original look.

## 内置外观 / Built-in presets

| 角色 / Character | 外观 / Preset | `character` |
|---|---|---|
| NEKO | 尾鸟绽 | `neko` |
| 夜勤血裔布若 | Teto | `bloodheir` |
| 怪盗凛 | 白毛凛 | `thief` |
| 梦游少女 | 黑白梦游 | `sleepy` |
| 阿米娅 | 寰宇独奏 / Cosmic Solo | `amiya` |
| El_Clear | EL=FAIL R29 | `el-clear` |
| 魔法师玛莉嘉 | 派莓 / Pieberry | `char_3_magic` |
| 打工战士凛 | 猫姬 / Neco-Arc | `char_1_worker` |

## 自定义皮肤 / Community skins

点击「＋ 自定义皮肤」打开目录、查看加载状态或定位外观。每个皮肤文件夹直接包含 `skin.json` 和对应 PNG，重启游戏后识别。制作清单可使用独立的 `MuseDashSkinJsonEditor_1.6.5.exe`，普通玩家无需安装编辑器。

Open **＋ 自定义皮肤** to find the skin folder, check status or locate a skin. Put one manifest and its PNGs in each skin folder and restart the game. The standalone 1.6.5 manifest editor is optional.

寰宇独奏、猫姬和派莓使用专用骨骼与图集。外部皮肤通过同尺寸 PNG 替换对应材质。多个 Mod 同时修改同一材质可能冲突。

Cosmic Solo, Neco-Arc and Pieberry use dedicated rigs and atlases. External skins replace textures with matching PNGs. Mods targeting the same material may conflict.

## 制作与致谢 / Credits

- 程序、皮肤制作与维护 / Development and maintenance — 布布西里 (BuBuXiLi)
- 重音 Teto 原图集 / Original Teto atlas — Akrswoop. 补全与完善 / Additional work — 布布西里.
- 感谢测试和反馈的玩家。欢迎通过 [Issues](https://github.com/BuBuXiLi/BuBu-MuseDash-Skin-Mod/issues) 提交复现步骤及脱敏日志。 / Please report steps to reproduce and redact personal data from logs.

本项目免费发布，部分美术使用 AI 辅助。项目代码采用 [MIT](LICENSE)。游戏、角色和第三方素材的权利归各自权利人所有，代码许可证不授予第三方素材的额外使用权。

Free fan project. Some artwork was AI-assisted. Project code uses the [MIT license](LICENSE). Game assets, characters and third-party works remain the property of their respective owners. The code license grants no additional rights to those works.
