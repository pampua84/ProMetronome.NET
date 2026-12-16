using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Services;

public sealed class PresetServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"metronome-tests-{Guid.NewGuid():N}");
    private readonly string _file;
    private readonly PresetService _service;

    public PresetServiceTests()
    {
        _file = Path.Combine(_folder, "presets.json");
        _service = new PresetService(_file);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private IReadOnlyList<Preset> Load()
    {
        Assert.True(_service.TryLoadPresets(out var presets));
        return presets;
    }

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_file, content);
    }

    [Fact]
    public void Missing_file_gives_no_presets()
    {
        Assert.Empty(Load());
    }

    [Fact]
    public void Missing_file_in_an_existing_directory_gives_no_presets()
    {
        Directory.CreateDirectory(_folder);

        Assert.Empty(Load());
    }

    [Fact]
    public void Directory_at_the_preset_file_path_is_a_failed_load()
    {
        Directory.CreateDirectory(_file);

        Assert.False(_service.TryLoadPresets(out _));
    }

    [Fact]
    public void Saved_presets_can_be_loaded_again()
    {
        _service.SavePresets([new Preset { Name = "Waltz", Bpm = 90, BeatsPerMeasure = 3, BeatValue = 4, Subdivision = Subdivision.Triplet }]);

        var preset = Assert.Single(Load());

        Assert.Equal(("Waltz", 90, 3, 4, Subdivision.Triplet),
            (preset.Name, preset.Bpm, preset.BeatsPerMeasure, preset.BeatValue, preset.Subdivision));
    }

    [Fact]
    public void Files_written_by_earlier_versions_still_load()
    {
        WriteFile("""[{"Name":"Old","Bpm":100,"BeatsPerMeasure":4,"BeatValue":4,"Subdivision":2}]""");

        Assert.Equal(Subdivision.Eighth, Assert.Single(Load()).Subdivision);
    }

    [Fact]
    public void Null_entries_are_skipped()
    {
        WriteFile("""[null,{"Name":"Kept"}]""");

        Assert.Equal("Kept", Assert.Single(Load()).Name);
    }

    [Fact]
    public void Unreadable_file_is_backed_up_before_it_can_be_overwritten()
    {
        WriteFile("not json");

        Assert.Empty(Load());
        _service.SavePresets([]);

        Assert.Equal("not json", File.ReadAllText(_file + ".bak"));
    }

    [Fact]
    public void Blocked_replacement_preserves_the_previous_file_and_leaves_no_temporary_file()
    {
        WriteFile("[{\"Name\":\"Original\"}]");
        using var reader = File.Open(_file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        Assert.False(_service.SavePresets([]));

        Assert.Equal("Original", Assert.Single(Load()).Name);
        Assert.Equal(_file, Assert.Single(Directory.GetFiles(_folder)));
    }

    [Fact]
    public void A_locked_file_is_a_failed_load_and_not_an_empty_list()
    {
        WriteFile("[]");
        using (File.Open(_file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(_service.TryLoadPresets(out _));
        }

        Assert.True(_service.TryLoadPresets(out _));
    }

    [Fact]
    public void Corrupt_file_that_cannot_be_backed_up_is_a_failed_load()
    {
        WriteFile("not json");
        Directory.CreateDirectory(_file + ".bak"); // a folder where the backup should go

        Assert.False(_service.TryLoadPresets(out _));
    }

    [Fact]
    public void Save_failure_does_not_throw()
    {
        Directory.CreateDirectory(_file); // a folder where the file should be

        Assert.False(_service.SavePresets([]));
    }
}
