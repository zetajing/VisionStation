using PersonTrack.Core.Models;
using PersonTrack.Core.Tracking;

namespace PersonTrack.Infrastructure.Storage;

/// <summary>把一帧分析结果写入 SQLite：事件去重、行程更新、轨迹抽样、日志。所有写操作串行调用。</summary>
public sealed class PersonTrackRecorder
{
    private readonly PersonTrackDatabase database;

    public PersonTrackRecorder(PersonTrackDatabase database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public async Task RecordAsync(FrameAnalysisResult result, PersonAnalysisEngine engine,
        CancellationToken cancellation_token = default)
    {
        foreach (DoorEvent item in result.DoorEvents)
            await database.InsertDoorEventAsync(item, cancellation_token);
        foreach (AreaEvent item in result.AreaEvents)
            await database.InsertAreaEventAsync(item, cancellation_token);
        foreach (JourneyRecord item in result.Journeys)
            await database.SaveJourneyAsync(item, cancellation_token);
        foreach (DoorReviewRecord item in result.Reviews)
            await database.InsertReviewAsync(item, cancellation_token);

        if (result.TrajectorySamples.Count > 0)
        {
            Dictionary<TrackKey, TrackSnapshot> snapshots = engine.GetTrackSnapshots().ToDictionary(snapshot => snapshot.Key);
            foreach (TrajectorySample sample in result.TrajectorySamples)
            {
                if (snapshots.TryGetValue(sample.Key, out TrackSnapshot? snapshot))
                    await database.UpsertTrajectoryAsync(snapshot, cancellation_token);
            }
            await database.InsertTrajectorySamplesAsync(result.TrajectorySamples, cancellation_token);
        }

        foreach (TrackEvent item in result.TrackEvents)
        {
            await database.WriteLogAsync("Info", "Track", item.Kind + " " + item.TrajectoryId
                + " @ " + item.VideoOffsetMs + " ms", cancellation_token);
        }
        foreach (AnalysisLogEntry item in result.Logs)
            await database.WriteLogAsync(item.Level, item.Source, item.Message, cancellation_token);
    }
}

