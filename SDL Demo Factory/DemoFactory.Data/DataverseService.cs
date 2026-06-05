using DemoFactory.Core.Interfaces;
using DemoFactory.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DemoFactory.Data;

public class DataverseService : IDataverseService
{
    private readonly ServiceClient _client;
    private readonly ILogger<DataverseService> _logger;

    // Dataverse table and column logical names
    private const string TableName = "itc_slidetiming";
    private const string SlideIdColumn = "itc_slideid";
    private const string CueTimingsColumn = "itc_cuetimings";
    private const string AudioRefColumn = "itc_audiofilereference";

    public DataverseService(ServiceClient client, ILogger<DataverseService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task SaveTimingAsync(TimingMap timing)
    {
        var entity = new Entity(TableName)
        {
            [SlideIdColumn] = timing.SlideId,
            [CueTimingsColumn] = System.Text.Json.JsonSerializer.Serialize(timing.CueTimings),
            [AudioRefColumn] = timing.AudioFileReference ?? string.Empty
        };

        await Task.Run(() => _client.Create(entity));
        _logger.LogInformation("Saved timing for slide {SlideId} to Dataverse", timing.SlideId);
    }

    public async Task<TimingMap?> GetTimingAsync(string slideId)
    {
        var query = new QueryExpression(TableName)
        {
            ColumnSet = new ColumnSet(SlideIdColumn, CueTimingsColumn, AudioRefColumn),
            Criteria = new FilterExpression()
        };
        query.Criteria.AddCondition(SlideIdColumn, ConditionOperator.Equal, slideId);

        var result = await Task.Run(() => _client.RetrieveMultiple(query));
        var entity = result.Entities.FirstOrDefault();
        if (entity == null) return null;

        return MapEntityToTimingMap(entity);
    }

    public async Task<List<TimingMap>> GetAllTimingsAsync(string deckId)
    {
        var query = new QueryExpression(TableName)
        {
            ColumnSet = new ColumnSet(SlideIdColumn, CueTimingsColumn, AudioRefColumn),
            Criteria = new FilterExpression()
        };
        // Filter by deckId prefix (e.g. "deck1_slide1" starts with "deck1")
        query.Criteria.AddCondition(SlideIdColumn, ConditionOperator.BeginsWith, deckId);

        var result = await Task.Run(() => _client.RetrieveMultiple(query));
        return result.Entities.Select(MapEntityToTimingMap).ToList();
    }

    private static TimingMap MapEntityToTimingMap(Entity entity)
    {
        var json = entity.GetAttributeValue<string>(CueTimingsColumn) ?? "{}";
        var cues = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, double>>(json)
                   ?? new Dictionary<string, double>();

        return new TimingMap
        {
            SlideId = entity.GetAttributeValue<string>(SlideIdColumn) ?? string.Empty,
            CueTimings = cues,
            AudioFileReference = entity.GetAttributeValue<string>(AudioRefColumn)
        };
    }
}
