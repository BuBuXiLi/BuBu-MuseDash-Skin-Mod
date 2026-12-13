# 自定义皮肤 / Custom skins

从换肤菜单进入 **＋ 自定义皮肤 → 打开皮肤文件夹**。将解压后的皮肤目录放入游戏根目录下的 `Custom Skin`，重启游戏。每套皮肤单独一个文件夹。

Open **＋ 自定义皮肤 → 打开皮肤文件夹** and place each unpacked skin directly under `Custom Skin`. Restart the game.

```text
Custom Skin/
  MyRin/
    skin.json
    battle.png
    preview.png
```

以下示例为打工战士凛添加一套外观。请自行提供匹配游戏原图的 `battle.png`。 / Example for Rin. Supply a PNG matching the original game texture.

```json
{
  "id": "my_rin",
  "name": "My Rin",
  "character": "char_1_worker",
  "characterName": "打工战士凛",
  "textures": { "char_1_worker": "battle.png" }
}
```

- `id` 在同一角色下唯一，不可用 `preset`。`id`、`character` 只用小写英文字母、数字、短横线或下划线，长度 1–64。 / Use unique skin IDs per character. The ID `preset` is reserved. Both IDs use 1–64 lowercase ASCII letters, digits, hyphens or underscores.
- 同一底模复用 [README](../README.md) 中的 `character`。新角色需要独立标识及 `characterName`。不要占用其他角色的贴图名称。 / Reuse the listed ID for an existing character. New ones require a distinct ID and a display name. Do not claim textures owned by another character.
- `textures` 左侧是游戏内实际贴图名，右侧是同目录 PNG 文件名。图片尺寸必须与原图匹配。 / Map actual in-game texture names to PNG filenames in the same folder. Match the original dimensions.
- 可选 `preview.png` 最大 8 MiB，宽高各不超过 2048 像素。 / Optional preview limit is 8 MiB and 2048 pixels per side.
- 「定位」跳到外观所在页。检查启用状态，选择后点「应用并保存」。未设置过外观的新底模只有一套皮肤时，可能默认启用。 / Locate opens the relevant page. Check the current selection and apply changes. A single skin for a new character may be enabled by default.

## 排查 / Troubleshooting

无条目时检查目录是否多嵌套了一层。已识别但没有效果时核对目标贴图名、尺寸和其他 Mod 冲突。普通自定义皮肤支持贴图替换，内置角色专用的骨骼加载逻辑不适用于任意外部骨骼文件。

If a skin is missing, check folder depth. If recognized but invisible, verify texture names, dimensions and conflicting mods. The built-in rig loaders do not import arbitrary external skeletons.
