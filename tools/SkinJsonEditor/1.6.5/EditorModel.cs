using System.Drawing.Imaging;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BubuSkinEditor;

internal sealed record AtlasTarget(string Name, int Width, int Height)
{
    internal Size Size => new(Width, Height);
}
internal sealed record CharacterProfile(string Id, string Name, AtlasTarget[] Targets)
{
    public override string ToString() => Name + "  ·  " + Id;
}

internal static class BuiltInCharacters
{
    internal static readonly CharacterProfile[] All =
    [
        new("neko", "NEKO", [new("char_5_neko", 2048, 1024)]),
        new("bloodheir", "夜勤血裔布若", [new("char_2_bloodheir", 2048, 1024)]),
        new("thief", "怪盗凛",
        [
            new("char_1_thief", 2048, 2048), new("char_1_thief_fail", 2048, 1024),
            new("char_1_thief_victory_show", 2048, 2048), new("card_4", 2048, 512), new("tail", 128, 32)
        ]),
        new("sleepy", "梦游少女",
        [
            new("char_1_sleepy", 2048, 512), new("char_1_sleep_fail", 2048, 1024),
            new("1_sleepy_main_show", 2048, 512), new("1_sleepy_main_show_hexie", 2048, 512),
            new("1_sleepy_victory", 2048, 2048), new("1_sleepy_victory_hexie", 2048, 2048)
        ]),
        new("amiya", "阿米娅", [new("char_9_amiya", 2048, 1024)]),
        new("el-clear", "El_Clear", [new("char_7_clear", 2048, 2048)])
    ];

    internal static (CharacterProfile Owner, AtlasTarget Target)? FindOwner(string target)
    {
        foreach (CharacterProfile profile in All)
            foreach (AtlasTarget atlas in profile.Targets)
                if (target.Equals(atlas.Name, StringComparison.OrdinalIgnoreCase))
                    return (profile, atlas);
        return null;
    }
}

internal sealed record PngFile(string Path, Size Size)
{
    internal string Name => System.IO.Path.GetFileName(Path);

    internal static PngFile Read(string file)
    {
        if (!System.IO.Path.GetExtension(file).Equals(".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("请选择 PNG 图集。");
        using var stream = File.OpenRead(file);
        try
        {
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            if (image.RawFormat.Guid != ImageFormat.Png.Guid)
                throw new InvalidDataException("文件内容不是 PNG。");
            return new PngFile(System.IO.Path.GetFullPath(file), image.Size);
        }
        catch (ArgumentException)
        {
            throw new InvalidDataException("PNG 无法解码，可能已经损坏。");
        }
    }
}

internal sealed class AtlasRow(PngFile artwork, string target = "")
{
    internal PngFile Artwork { get; set; } = artwork;
    internal string Target { get; set; } = target;
    internal PngFile? Reference { get; set; }
}

internal enum ValidationLevel { Confirmed, Unverified, Error }

internal sealed record RowValidation(ValidationLevel Level, string Text);

internal static class ManifestRules
{
    internal static bool IsId(string? value) => value is { Length: > 0 and <= 64 } &&
        value.All(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_');

    internal static string FormatSize(Size size) => $"{size.Width} × {size.Height}";

    internal static RowValidation Describe(AtlasRow row, string character, IReadOnlyList<AtlasRow> rows)
    {
        string target = row.Target.Trim();
        if (row.Artwork.Size.IsEmpty)
            return new(ValidationLevel.Error, "PNG 缺失或无效，请更换");
        if (target.Length == 0)
            return new(ValidationLevel.Error, "待填写原版贴图名");
        if (target.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || target.Any(ch => ch is '/' or '\\' || char.IsControl(ch)))
            return new(ValidationLevel.Error, "填写贴图名，去掉路径及 .png");
        if (rows.Count(item => target.Equals(item.Target.Trim(), StringComparison.OrdinalIgnoreCase)) > 1)
            return new(ValidationLevel.Error, "同一贴图目标填写了两次");

        var known = BuiltInCharacters.FindOwner(target);
        if (known is { } match && character != match.Owner.Id)
            return new(ValidationLevel.Error, $"属于「{match.Owner.Name}」");

        Size expected = known?.Target.Size ?? row.Reference?.Size ?? Size.Empty;
        if (expected.IsEmpty)
            return new(ValidationLevel.Unverified, "请确认贴图名与尺寸");
        if (row.Reference is { } reference && reference.Size != expected)
            return new(ValidationLevel.Error, $"所选原图尺寸应为 {FormatSize(expected)}");
        if (row.Artwork.Size != expected)
            return new(ValidationLevel.Error, $"PNG 应为 {FormatSize(expected)}");
        if (target.Equals("tail", StringComparison.OrdinalIgnoreCase) ||
            target.Equals("card_4", StringComparison.OrdinalIgnoreCase))
            return new(ValidationLevel.Confirmed, "尺寸一致 · 游戏还会校验材质名");
        return new(ValidationLevel.Confirmed, "尺寸一致");
    }
}

internal sealed record SkinDocument(string Id, string Name, string Character, string? CharacterName,
    Dictionary<string, string> Textures)
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All),
        WriteIndented = true
    };

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; init; }

    internal static SkinDocument Read(string file)
    {
        var document = JsonSerializer.Deserialize<SkinDocument>(File.ReadAllText(file), Json);
        if (document == null || !ManifestRules.IsId(document.Id) || document.Id == "preset" ||
            !ManifestRules.IsId(document.Character) || string.IsNullOrWhiteSpace(document.Name) ||
            document.Textures is not { Count: > 0 })
            throw new InvalidDataException("文件缺少有效的 id、name、character 或 textures。");
        if (!BuiltInCharacters.All.Any(profile => profile.Id == document.Character) &&
            string.IsNullOrWhiteSpace(document.CharacterName))
            throw new InvalidDataException("其他原版角色需要填写 characterName。");
        foreach (string fileName in document.Textures.Values)
            if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName) ||
                fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                !fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("textures 的每个文件名必须指向同目录 PNG。");
        return document;
    }
}

internal sealed record SkinExport(SkinDocument Document, Dictionary<string, string> Sources)
{
    internal static SkinExport Prepare(SkinDocument identity, IReadOnlyList<AtlasRow> rows)
    {
        var targets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var namesByPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (AtlasRow row in rows)
        {
            string path = row.Artwork.Path;
            if (!namesByPath.TryGetValue(path, out var fileName))
            {
                fileName = row.Artwork.Name;
                for (int index = 2; sources.ContainsKey(fileName); index++)
                    fileName = $"{Path.GetFileNameWithoutExtension(row.Artwork.Name)}-{index}.png";
                namesByPath.Add(path, fileName);
                sources.Add(fileName, path);
            }
            targets.Add(row.Target.Trim(), fileName);
        }
        return new(identity with { Textures = targets }, sources);
    }

    internal string Json => JsonSerializer.Serialize(Document, SkinDocument.Json) + Environment.NewLine;

    internal bool CanSaveManifestTo(string folder) => Sources.All(pair =>
        Path.GetFullPath(Path.Combine(folder, pair.Key)).Equals(pair.Value, StringComparison.OrdinalIgnoreCase));

    internal string SaveManifest(string folder, bool overwrite)
    {
        if (!CanSaveManifestTo(folder))
            throw new IOException("PNG 文件必须和 skin.json 位于同一个目录。");
        string output = Path.Combine(folder, "skin.json");
        string staging = Path.Combine(folder, $".bubu-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(staging, Json);
            File.Move(staging, output, overwrite);
        }
        finally { File.Delete(staging); }
        return output;
    }

    internal string ExportFolder(string parent)
    {
        string output = Path.Combine(parent, $"{Document.Character}--{Document.Id}");
        if (Directory.Exists(output) || File.Exists(output))
            throw new IOException($"目录已存在：{output}\n可选择另一个导出位置。");
        string staging = Path.Combine(parent, $".bubu-editor-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            foreach (var (name, source) in Sources)
                File.Copy(source, Path.Combine(staging, name));
            File.WriteAllText(Path.Combine(staging, "skin.json"), Json);
            Directory.Move(staging, output);
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                foreach (string file in Directory.EnumerateFiles(staging)) File.Delete(file);
                Directory.Delete(staging);
            }
        }
        return output;
    }
}
