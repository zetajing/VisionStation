using System.Text.Json;
using Microsoft.Data.Sqlite;
using Vision.Algorithms;
using Vision.Core.Contracts;
using Vision.Core.Models;

namespace Vision.Infrastructure.Storage;

/// <summary>保存图像和 SQLite 记录。所有成功记录都能找到对应的原图与处理图。</summary>
public sealed class SqliteResultStore : IResultStore
{
    private readonly AppPaths paths;
    private readonly string connectionString;

    public SqliteResultStore(AppPaths paths)
    {
        this.paths = paths;
        connectionString = new SqliteConnectionStringBuilder { DataSource = paths.Database }.ToString();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS InspectionResults (
                Sequence INTEGER PRIMARY KEY AUTOINCREMENT,
                InspectionId TEXT NOT NULL UNIQUE,
                RequestId TEXT NOT NULL UNIQUE,
                StartedAt TEXT NOT NULL,
                Verdict TEXT NOT NULL,
                Payload TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_InspectionResults_StartedAt ON InspectionResults(StartedAt);
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SaveAsync(InspectionRun run, CancellationToken cancellationToken)
    {
        InspectionResult result = run.Result;
        if (!Guid.TryParseExact(result.InspectionId, "N", out _))
            throw new ArgumentException("检测记录编号必须为规范 GUID。");
        string directory = Path.Combine(paths.Images, result.StartedAt.ToLocalTime().ToString("yyyy-MM-dd"));
        Directory.CreateDirectory(directory);
        List<string> written = new();
        try
        {
            if (run.OriginalImage != null)
            {
                result.OriginalImagePath = Path.Combine(directory, result.InspectionId + ".original.png");
                await SaveImageAsync(run.OriginalImage, result.OriginalImagePath, cancellationToken);
                written.Add(result.OriginalImagePath);
            }
            if (run.ProcessedImage != null)
            {
                result.ProcessedImagePath = Path.Combine(directory, result.InspectionId + ".binary.png");
                await SaveImageAsync(run.ProcessedImage, result.ProcessedImagePath, cancellationToken);
                written.Add(result.ProcessedImagePath);
            }
            using SqliteConnection connection = new(connectionString);
            await connection.OpenAsync(cancellationToken);
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO InspectionResults(InspectionId, RequestId, StartedAt, Verdict, Payload)
                VALUES($id, $request, $time, $verdict, $payload);
                """;
            command.Parameters.AddWithValue("$id", result.InspectionId);
            command.Parameters.AddWithValue("$request", result.RequestId);
            command.Parameters.AddWithValue("$time", result.StartedAt.ToUniversalTime().ToString("O"));
            command.Parameters.AddWithValue("$verdict", result.Verdict.ToString());
            command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(result));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch
        {
            // 未提交数据库的图片不能伪装成完整检测记录；只清理由本次创建的文件。
            foreach (string file in written)
                File.Delete(file);
            result.OriginalImagePath = "";
            result.ProcessedImagePath = "";
            throw;
        }
    }

    public async Task<IReadOnlyList<InspectionResult>> ReadRecentAsync(int limit, CancellationToken cancellationToken)
    {
        if (limit < 1 || limit > 10000)
            throw new ArgumentOutOfRangeException(nameof(limit));
        using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(cancellationToken);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Payload FROM InspectionResults ORDER BY Sequence DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<InspectionResult> results = new();
        while (await reader.ReadAsync(cancellationToken))
        {
            InspectionResult result = JsonSerializer.Deserialize<InspectionResult>(reader.GetString(0))
                ?? throw new InvalidDataException("检测记录无法反序列化。");
            results.Add(result);
        }
        return results;
    }

    private static async Task SaveImageAsync(ImageFrame image, string destination, CancellationToken cancellationToken)
    {
        string temporary = destination + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            await Task.Run(() => ImageCodec.SavePng(image, temporary), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, false);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public async Task<InspectionResult?> FindByRequestAsync(string request_id, CancellationToken token)
    {
        using SqliteConnection connection = new(connectionString);
        await connection.OpenAsync(token);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT Payload FROM InspectionResults WHERE RequestId = $request;";
        command.Parameters.AddWithValue("$request", request_id);
        if (await command.ExecuteScalarAsync(token) is not string payload)
            return null;
        return JsonSerializer.Deserialize<InspectionResult>(payload)
            ?? throw new InvalidDataException("检测记录无法反序列化。");
    }
}
