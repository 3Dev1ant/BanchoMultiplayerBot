using BanchoMultiplayerBot.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace BanchoMultiplayerBot.Database.Repositories;

public class MapBanRepository : BaseRepository<MapBan>
{
    public async Task<bool> IsMapBanned(int? beatmapSetId, int? beatmapId)
    {
        return await GetMapBan(beatmapSetId, beatmapId) != null;
    }

    public async Task<MapBan?> GetMapBan(int? beatmapSetId, int? beatmapId)
    {
        if (beatmapId == null && beatmapSetId == null)
        {
            return null;
        }

        return await BotDbContext.MapBans
            .FirstOrDefaultAsync(x => (beatmapSetId != null && x.BeatmapSetId == beatmapSetId) ||
                                      (beatmapId != null && x.BeatmapId == beatmapId));
    }
}
