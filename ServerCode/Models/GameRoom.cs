namespace LastSurvivalServer.Models;

public class GameRoom
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MapName { get; set; } = string.Empty;
    public int MaxPlayers { get; set; } = 10;
    public int CurrentPlayers { get; set; } = 0;
    public GameRoomStatus Status { get; set; } = GameRoomStatus.Waiting;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public List<Player> Players { get; set; } = new();
}

public enum GameRoomStatus
{
    Waiting,
    InProgress,
    Finished
}
