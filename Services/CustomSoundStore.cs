namespace Tomo.Services;

/// <summary>
/// Stores the user's uploaded alarm sound as a single file in app data — the native
/// equivalent of the web app's IndexedDB blob (src/lib/idb.ts).
/// </summary>
public interface ICustomSoundStore
{
    bool HasCustom { get; }
    string? Name { get; }
    string? FilePath { get; }
    Task ImportAsync(Stream source, string name);
    void Delete();
}

public sealed class CustomSoundStore : ICustomSoundStore
{
    private readonly string _dir = FileSystem.AppDataDirectory;
    private string FilePathInternal => Path.Combine(_dir, "custom-sound");
    private string NamePath => Path.Combine(_dir, "custom-sound.name");

    public bool HasCustom => File.Exists(FilePathInternal);

    public string? Name => File.Exists(NamePath) ? File.ReadAllText(NamePath) : null;

    public string? FilePath => HasCustom ? FilePathInternal : null;

    public async Task ImportAsync(Stream source, string name)
    {
        await using var dest = File.Create(FilePathInternal);
        await source.CopyToAsync(dest);
        File.WriteAllText(NamePath, name);
    }

    public void Delete()
    {
        if (File.Exists(FilePathInternal)) File.Delete(FilePathInternal);
        if (File.Exists(NamePath)) File.Delete(NamePath);
    }
}
