using BanchoMultiplayerBot.Data;
using BanchoMultiplayerBot.Interfaces;

namespace BanchoMultiplayerBot.Commands;

public class BanCommand : IPlayerCommand
{
    public string Command => "Ban";

    public List<string>? Aliases => [ ];

    public bool AllowGlobal => false;

    public bool Administrator => true;

    public int MinimumArguments => 1;

    public string? Usage => "!ban <osu_id>"	;

    // Handled by the behavior
    public Task ExecuteAsync(CommandEventContext context) => Task.CompletedTask;
}