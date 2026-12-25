# skin.json 编辑器 / Manifest editor

此处保留 1.6.5 发布包中的独立 Windows 编辑器源码。1.7.2 继续提供原有 EXE。编辑器仅用于准备清单，不参与 Mod 编译。新增底模请核对 `character` 和实际贴图名称，详见[制作说明](../../docs/custom-skins.md)。

This is the standalone editor source distributed with the 1.6.5 release. The same executable is provided with 1.7.2. It is optional and is built separately with a Windows .NET 10 SDK.

```powershell
dotnet build ./tools/SkinJsonEditor/1.6.5/BuBuSkinJsonEditor.csproj -c Release
```
