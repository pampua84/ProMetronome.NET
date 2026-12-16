using MetronomeApp.Models;
using MetronomeApp.Services;

namespace MetronomeApp.Tests.Services;

public sealed class ThemeServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly List<AppTheme> _applied = [];

    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ThemeService Create() => new(FilePath, _applied.Add);

    [Fact]
    public void The_first_start_is_dark()
    {
        Assert.Equal(AppTheme.Dark, Create().Current);
        Assert.Equal([AppTheme.Dark], _applied);
    }

    [Fact]
    public void A_change_is_applied_and_remembered()
    {
        Create().Change(AppTheme.Light);

        Assert.Equal(AppTheme.Light, Create().Current);
        Assert.Equal([AppTheme.Dark, AppTheme.Light, AppTheme.Light], _applied);
        Assert.Equal("""{"Theme":"Light"}""", File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"Theme":"Pink"}""")]
    [InlineData("""{"Theme":7}""")]
    public void An_unusable_file_falls_back_to_dark(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, content);

        Assert.Equal(AppTheme.Dark, Create().Current);
    }

    [Fact]
    public void A_failed_save_still_changes_the_theme()
    {
        Directory.CreateDirectory(FilePath); // a folder in place of the file

        var service = Create();
        service.Change(AppTheme.Light);

        Assert.Equal(AppTheme.Light, service.Current);
    }
}
