using BanchoMultiplayerBot.Data;
using BanchoMultiplayerBot.Interfaces;

namespace BanchoMultiplayerBot.Commands;

public class HostBanCommand : IPlayerCommand
{
    public string Command => "HostBan";
    public List<string>? Aliases => ["hb"];
    public bool AllowGlobal => false;
    public bool Administrator => true;
    public int MinimumArguments => 1;
    public string? Usage => "!hostban <osu_id>";
    public Task ExecuteAsync(CommandEventContext context) => Task.CompletedTask;
}
