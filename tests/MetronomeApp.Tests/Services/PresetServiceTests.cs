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

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_file, content);
    }

    [Fact]
    public void Missing_file_gives_no_presets()
    {
        Assert.Empty(_service.LoadPresets());
    }

    [Fact]
    public void Saved_presets_can_be_loaded_again()
    {
        _service.SavePresets([new Preset { Name = "Waltz", Bpm = 90, BeatsPerMeasure = 3, BeatValue = 4, Subdivision = Subdivision.Triplet }]);

        var preset = Assert.Single(_service.LoadPresets());

        Assert.Equal(("Waltz", 90, 3, 4, Subdivision.Triplet),
            (preset.Name, preset.Bpm, preset.BeatsPerMeasure, preset.BeatValue, preset.Subdivision));
    }

    [Fact]
    public void Files_written_by_earlier_versions_still_load()
    {
        WriteFile("""[{"Name":"Old","Bpm":100,"BeatsPerMeasure":4,"BeatValue":4,"Subdivision":2}]""");

        Assert.Equal(Subdivision.Eighth, Assert.Single(_service.LoadPresets()).Subdivision);
    }

    [Fact]
    public void Null_entries_are_skipped()
    {
        WriteFile("""[null,{"Name":"Kept"}]""");

        Assert.Equal("Kept", Assert.Single(_service.LoadPresets()).Name);
    }

    [Fact]
    public void Unreadable_file_is_backed_up_before_it_can_be_overwritten()
    {
        WriteFile("not json");

        Assert.Empty(_service.LoadPresets());
        _service.SavePresets([]);

        Assert.Equal("not json", File.ReadAllText(_file + ".bak"));
    }

    [Fact]
    public void Save_failure_does_not_throw()
    {
        Directory.CreateDirectory(_file); // a folder where the file should be

        var exception = Record.Exception(() => _service.SavePresets([]));

        Assert.Null(exception);
    }
}
