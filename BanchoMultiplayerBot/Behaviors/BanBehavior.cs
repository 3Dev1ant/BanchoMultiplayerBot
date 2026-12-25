using BanchoMultiplayerBot.Attributes;
using BanchoMultiplayerBot.Behaviors.Data;
using BanchoMultiplayerBot.Data;
using BanchoMultiplayerBot.Database.Models;
using BanchoMultiplayerBot.Database.Repositories;
using BanchoMultiplayerBot.Extensions;
using BanchoMultiplayerBot.Interfaces;
using BanchoMultiplayerBot.Providers;
using BanchoSharp.Multiplayer;
using Serilog;

namespace BanchoMultiplayerBot.Behaviors
{
    public class BanBehavior(BehaviorEventContext context) : IBehavior, IBehaviorDataConsumer
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> LastApiCheckCache = new();
        private readonly BehaviorDataProvider<BanBehaviorData> _dataProvider = new(context.Lobby);
        private BanBehaviorData Data => _dataProvider.Data;
        public async Task SaveData() => await _dataProvider.SaveData();

        [BanchoEvent(BanchoEventType.PlayerJoined)]
        public async Task OnPlayerJoined(MultiplayerPlayer player)
        {
            var bans = await ResolveUserAndGetActiveBans(player.Name);

            if (bans.All(x => x.HostBan))
            {
                return;
            }

            if (!Data.JoinedRecords.TryGetValue(player.Name, out BanBehaviorData.PlayerJoinedRecord? record))
            {
                record = new BanBehaviorData.PlayerJoinedRecord
                {
                    Name = player.Name,
                    Frequency = 0,
                    LastJoinTime = DateTime.UtcNow,
                };

                Data.JoinedRecords.Add(player.Name, record);
            }

            if ((DateTime.UtcNow - record.LastJoinTime).TotalMinutes > 15)
            {
                Log.Information("BanBehavior: Resetting join frequency for user '{User}'", player.Name);
                record.Frequency = 0;
            }

            record.Frequency++;
            record.LastJoinTime = DateTime.UtcNow;

            Log.Information("BanBehavior: Banned user '{User}' joined the room, current join frequency {Frequency}",
                player.Name, record.Frequency);

            var method = record.Frequency > 5 ? "ban" : "kick";

            context.SendMessage($"!mp {method} {player.Name.ToIrcNameFormat()}");
        }

        [BotEvent(BotEventType.CommandExecuted, "HostBan")]
        public async Task OnHostBanCommandExecuted(CommandEventContext commandEventContext)
        {
            await HandleBanCommand(commandEventContext, hostBan: true);
        }

        [BotEvent(BotEventType.CommandExecuted, "Ban")]
        public async Task OnBanCommandExecuted(CommandEventContext commandEventContext)
        {
            await HandleBanCommand(commandEventContext, hostBan: false);
        }

        [BotEvent(BotEventType.CommandExecuted, "BanMapset")]
        public async Task OnBanMapsetCommandExecuted(CommandEventContext commandEventContext)
        {
            await HandleMapBanCommand(commandEventContext, isMapSet: true);
        }

        [BotEvent(BotEventType.CommandExecuted, "BanMap")]
        public async Task OnBanMapCommandExecuted(CommandEventContext commandEventContext)
        {
            await HandleMapBanCommand(commandEventContext, isMapSet: false);
        }

        private async Task HandleMapBanCommand(CommandEventContext commandEventContext, bool isMapSet)
        {
            int targetId;
            string? reason = null;

            if (commandEventContext.Arguments.Length > 0 && int.TryParse(commandEventContext.Arguments[0], out int parsedId))
            {
                targetId = parsedId;
                if (commandEventContext.Arguments.Length > 1)
                {
                    reason = string.Join(" ", commandEventContext.Arguments.Skip(1));
                }
            }
            else
            {
                var mapDataProvider = new BehaviorDataProvider<MapManagerBehaviorData>(context.Lobby);
                var currentMap = mapDataProvider.Data.BeatmapInfo;

                targetId = isMapSet ? currentMap.SetId : currentMap.Id;

                if (targetId == 0)
                {
                    context.SendMessage($"Usage: {commandEventContext.PlayerCommand.Usage}");
                    return;
                }

                if (commandEventContext.Arguments.Length > 0)
                {
                    reason = string.Join(" ", commandEventContext.Arguments);
                }
            }

            await using var mapBanRepository = new MapBanRepository();

            await mapBanRepository.AddAsync(new MapBan
            {
                BeatmapSetId = isMapSet ? targetId : null,
                BeatmapId = isMapSet ? null : targetId,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason
            });

            await mapBanRepository.SaveAsync();

            var label = isMapSet ? "Map set" : "Beatmap";
            var reasonSuffix = !string.IsNullOrWhiteSpace(reason) ? $" (Reason: {reason})" : string.Empty;
            context.SendMessage($"{label} {targetId} has been banned successfully.{reasonSuffix}");
        }

        private async Task HandleBanCommand(CommandEventContext commandEventContext, bool hostBan)
        {
            if (commandEventContext.Arguments.Length < 1 || !int.TryParse(commandEventContext.Arguments[0], out int osuUserId))
            {
                context.SendMessage($"Usage: {commandEventContext.PlayerCommand.Usage}");
                return;
            }

            var apiResult = await context.UsingApiClient(async api => await api.GetUserAsync(osuUserId));
            if (apiResult.IsFailure || apiResult.Value == null)
            {
                context.SendMessage($"Could not find osu! user with ID {osuUserId}.");
                return;
            }

            var targetName = apiResult.Value.Username;

            await using var userRepository = new UserRepository();
            var user = await userRepository.FindOrCreateUserAsync(targetName, osuUserId);
            LastApiCheckCache[targetName.ToIrcNameFormat().ToLowerInvariant()] = DateTime.UtcNow;

            await using var banRepository = new PlayerBanRepository();
            await banRepository.CreateBan(user, hostBan, "", null);
            await banRepository.SaveAsync();

            var banType = hostBan ? "host-banned" : "banned";
            context.SendMessage($"Player {targetName} ({osuUserId}) has been {banType} successfully.");

            if (!hostBan)
            {
                var onlinePlayer = context.MultiplayerLobby.Players.FirstOrDefault(x => x.Name.ToIrcNameFormat().Equals(targetName.ToIrcNameFormat(), StringComparison.OrdinalIgnoreCase));
                if (onlinePlayer != null)
                {
                    context.SendMessage($"!mp kick {onlinePlayer.Name.ToIrcNameFormat()}");
                }
            }
        }

        private async Task<List<PlayerBan>> ResolveUserAndGetActiveBans(string playerName)
        {
            await using var userRepository = new UserRepository();

            var normalizedName = playerName.ToIrcNameFormat().ToLowerInvariant();
            var existingUser = await userRepository.FindUserAsync(playerName);

            var needApiLookup = existingUser?.UserId == null ||
                                !LastApiCheckCache.TryGetValue(normalizedName, out var lastCheck) ||
                                (DateTime.UtcNow - lastCheck).TotalDays >= 14;

            User user;
            if (needApiLookup)
            {
                int? osuUserId = null;
                var apiResult = await context.UsingApiClient(async api => await api.GetUserAsync(playerName));
                if (!apiResult.IsFailure && apiResult.Value != null)
                {
                    osuUserId = (int)apiResult.Value.Id;
                }

                user = await userRepository.FindOrCreateUserAsync(playerName, osuUserId);
                LastApiCheckCache[normalizedName] = DateTime.UtcNow;
            }
            else
            {
                user = existingUser!;
            }

            return user.Bans
                .Where(x => x.Active && (x.Expire == null || x.Expire > DateTime.UtcNow))
                .ToList();
        }
    }
}
