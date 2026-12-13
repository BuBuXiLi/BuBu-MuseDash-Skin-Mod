namespace BubuSkinEditor;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var editor = new EditorForm();
        if (args.Length == 1)
            editor.Shown += (_, _) => editor.OpenManifestFile(args[0]);
        Application.Run(editor);
    }
}
