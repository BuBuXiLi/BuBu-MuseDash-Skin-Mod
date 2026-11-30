# 喵斯快跑自定义皮肤 / Muse Dash Custom Skins

**Current release: 1.6.5** · Author: 布布西里 / BuBuXiLi

为《喵斯快跑》原版角色替换材质贴图，沿用原有角色、Spine 骨架、插槽、动画和玩法。模组在 MelonLoader 中显示为 **Muse Dash Custom Skins**，最终 DLL 文件名保持 `bubu.dll`。

Texture replacement for existing Muse Dash characters. Original characters, Spine rigs, slots, animations, and gameplay remain intact. MelonLoader displays the mod as **Muse Dash Custom Skins**; the DLL filename remains `bubu.dll`.

## Downloads / 下载

- [Muse Dash Custom Skins 1.6.5 release](https://github.com/BuBuXiLi/BuBu-MuseDash-Skin-Mod/releases/tag/v1.6.5) — mod package, source archive, editor, and guide.
- The repository history retains the original 1.6.0 binary and source snapshot; the current source tree is 1.6.5.

## Features / 功能

- Six built-in presets for five legacy characters plus El_Clear. The 1.6.5 update replaces only the El_Clear preset and its menu and picker preview.
- Per-character choice of original appearance, built-in preset, or community skin; saved choices and the original five preference keys remain compatible.
- Community skins installed as separate folders under the game-root `Custom Skin` directory. Updating `bubu.dll` does not overwrite these folders.
- One-time migration checks only the exact legacy `Mods/bubu.pak` beside the DLL, imports changed known textures, preserves the original PAK, and retains the old five toggle settings.
- The integrated `skin.json` editor generates and checks manifests for the supported schema. It does not unpack game bundles or infer unknown texture names from pixels.

## Installation / 安装

1. Exit the game and put `Mods/bubu.dll` from the release package in the game's `Mods` directory.
2. For a legacy installation, keep the exact `Mods/bubu.pak` until the first successful launch completes migration. Other PAK files are not scanned. The source legacy PAK is retained.
3. Place each skin's folder, with `skin.json` and its PNGs, under `Custom Skin` in the game root. If the game was open while adding skins, restart it once.
4. In the lobby, open **角色换肤 / Character Skins**, select a skin for the character, and choose **应用 / Apply**.

## Editor / 编辑器

The standalone Windows `skin.json` editor EXE is attached to the 1.6.5 release; its source is in [`tools/SkinJsonEditor/1.6.5/`](tools/SkinJsonEditor/1.6.5/). The step-by-step authoring guide is [`docs/自定义皮肤制作与安装指南-1.6.5.md`](docs/自定义皮肤制作与安装指南-1.6.5.md).

独立 Windows `skin.json` 编辑器 EXE 附在 1.6.5 Release 里，源码位于 [`tools/SkinJsonEditor/1.6.5/`](tools/SkinJsonEditor/1.6.5/)。详细制作说明见 [`docs/自定义皮肤制作与安装指南-1.6.5.md`](docs/自定义皮肤制作与安装指南-1.6.5.md)。

## Source and compatibility / 源码与环境

The C# project and bundled preset resources are in [`src/`](src/). Build notes are in [`src/构建说明.md`](src/构建说明.md). Verified setup: Windows Steam Muse Dash 6.8.0, MelonLoader 0.7.3, and .NET 6. Other skin mods may conflict when replacing the same material.

C# 工程和内置预设资源位于 [`src/`](src/)，构建说明见 [`src/构建说明.md`](src/构建说明.md)。已验证环境为 Windows Steam 版《喵斯快跑》6.8.0、MelonLoader 0.7.3、.NET 6。其他换肤模组若同时替换同一材质，可能发生覆盖冲突。
