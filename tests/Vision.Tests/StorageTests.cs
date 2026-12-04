using Vision.Algorithms;
using Vision.Core.Models;
using Vision.Core.Services;
using Vision.Infrastructure.Devices;
using Vision.Infrastructure.Samples;
using Vision.Infrastructure.Storage;

namespace Vision.Tests;

/// <summary>真实文件、SQLite 和原生 OpenCV 的集成验证。</summary>
public sealed class StorageTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "VisionStationTests", Guid.NewGuid().ToString("N"));

    [TestCase]
    public async Task NativeSqliteMeetsMinimumPatchedVersion()
    {
        using Microsoft.Data.Sqlite.SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        using Microsoft.Data.Sqlite.SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT sqlite_version();";
        string version = (string)(await command.ExecuteScalarAsync())!;
        // CVE-2025-6965 的修复要求 SQLite 3.50.2 或更高，验证实际加载的原生库。
        Check.True(Version.Parse(version).CompareTo(new Version(3, 50, 2)) >= 0);
    }

    [TestCase]
    public async Task PublishedRecipeVersionsDoNotOverwritePreviousFiles()
    {
        AppPaths paths = new(root);
        RecipeRepository repository = new(paths);
        InspectionRecipe draft = new();
        InspectionRecipe first = await repository.PublishAsync(draft);
        draft.ExpectedCount = 2;
        InspectionRecipe second = await repository.PublishAsync(draft);
        IReadOnlyList<InspectionRecipe> all = await repository.ReadAllAsync();
        Check.Equal(1, first.Version);
        Check.Equal(2, second.Version);
        Check.Equal(3, all.Single(recipe => recipe.Version == 1).ExpectedCount);
        Check.Equal(2, all.Single(recipe => recipe.Version == 2).ExpectedCount);
    }

    [TestCase]
    public async Task OfflineInspectionStoresImagesAndCanBeReplayed()
    {
        AppPaths paths = new(root);
        SampleImageGenerator.EnsureCreated(paths);
        SqliteResultStore store = new(paths);
        await store.InitializeAsync();
        InspectionStation station = new(new FileImageSource(), new BlobCountAlgorithm(), store, new SimulatedPlcGateway());
        InspectionRun run = await station.RunAsync(new InspectionRequest
        {
            ImagePath = Path.Combine(paths.Samples, "01_OK_3-parts.png")
        }, new InspectionRecipe(), CancellationToken.None);
        Check.Equal(QualityVerdict.OK, run.Result.Verdict);
        InspectionResult saved = Check.Single(await store.ReadRecentAsync(10, CancellationToken.None));
        Check.True(File.Exists(saved.OriginalImagePath));
        Check.True(File.Exists(saved.ProcessedImagePath));
        ImageFrame replay = ImageCodec.Load(saved.OriginalImagePath);
        AnalysisOutput output = new BlobCountAlgorithm().Inspect(replay, new InspectionRecipe(), CancellationToken.None);
        Check.Equal(saved.ActualCount, output.ActualCount);
        Check.Equal(saved.RequestId, run.Result.RequestId);
    }

    [TestCase]
    public async Task DuplicateRequestDoesNotOverwriteRecordOrLeaveExtraImages()
    {
        AppPaths paths = new(root);
        SampleImageGenerator.EnsureCreated(paths);
        SqliteResultStore store = new(paths);
        await store.InitializeAsync();
        InspectionStation station = new(new FileImageSource(), new BlobCountAlgorithm(), store, new SimulatedPlcGateway());
        InspectionRequest request = new()
        {
            RequestId = "same-request",
            ImagePath = Path.Combine(paths.Samples, "01_OK_3-parts.png")
        };
        InspectionRun first = await station.RunAsync(request, new InspectionRecipe(), CancellationToken.None);
        await Check.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => station.RunAsync(request, new InspectionRecipe(), CancellationToken.None));
        InspectionResult retained = Check.Single(await store.ReadRecentAsync(10, CancellationToken.None));
        Check.Equal(first.Result.InspectionId, retained.InspectionId);
        Check.Equal(2, Directory.GetFiles(paths.Images, "*.png", SearchOption.AllDirectories).Length);
        Check.Equal(StationState.Faulted, station.State);
    }

    public void Dispose()
    {
        // 只删除本测试在临时目录创建的 GUID 子目录，不接触用户运行数据。
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        string allowedRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "VisionStationTests")) + Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(root);
        if (target.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(target))
            Directory.Delete(target, true);
    }
}
