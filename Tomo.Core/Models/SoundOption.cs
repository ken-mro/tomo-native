namespace Tomo.Models;

/// <summary>
/// A selectable alarm sound. Built-in sounds map to a bundled WAV in Resources/Raw;
/// the custom option points at a user-uploaded file in app data. Mirrors the source
/// app's BUILT_IN_SOUNDS list (src/lib/sounds.ts) plus the custom sentinel.
/// </summary>
public sealed class SoundOption
{
    public required string Id { get; init; }

    /// <summary>Resource key for the localized display name (e.g. "Sounds_Bell").</summary>
    public required string NameKey { get; init; }

    /// <summary>Bundled Raw asset filename, or null for the custom sound.</summary>
    public string? RawFile { get; init; }

    public bool IsCustom => Id == CustomId;

    public const string CustomId = "custom";

    /// <summary>The four royalty-free built-in sounds, in display order.</summary>
    public static readonly IReadOnlyList<SoundOption> BuiltIn = new[]
    {
        new SoundOption { Id = "bell", NameKey = "Sounds_Bell", RawFile = "bell.wav" },
        new SoundOption { Id = "digital", NameKey = "Sounds_Digital", RawFile = "digital.wav" },
        new SoundOption { Id = "chime", NameKey = "Sounds_Chime", RawFile = "chime.wav" },
        new SoundOption { Id = "gentle", NameKey = "Sounds_Gentle", RawFile = "gentle.wav" },
    };

    /// <summary>Fallback sound id used when a selected custom sound is missing.</summary>
    public const string FallbackId = "bell";
}
