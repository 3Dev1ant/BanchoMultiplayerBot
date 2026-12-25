using BanchoMultiplayerBot.Data;
using BanchoMultiplayerBot.Interfaces;

namespace BanchoMultiplayerBot.Commands;

public class BanMapCommand : IPlayerCommand
{
    public string Command => "BanMap";

    public List<string>? Aliases => [];

    public bool AllowGlobal => false;

    public bool Administrator => true;

    public int MinimumArguments => 0;

    public string? Usage => "!banmap [beatmapid] [reason]";

    // Handled by the behavior
    public Task ExecuteAsync(CommandEventContext context) => Task.CompletedTask;
}
