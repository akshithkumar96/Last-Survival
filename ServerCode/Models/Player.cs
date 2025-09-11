namespace LastSurvivalServer.Models;

public class Player
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int GameRoomId { get; set; }
    public string ConnectionId { get; set; } = string.Empty;
    public string PlayerName { get; set; } = string.Empty;
    public float Health { get; set; } = 100f;
    public float MaxHealth { get; set; } = 100f;
    public bool IsAlive { get; set; } = true;
    public int Kills { get; set; } = 0;
    public int Deaths { get; set; } = 0;
    public int Score { get; set; } = 0;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeen { get; set; }
    public User User { get; set; } = null!;
    public GameRoom GameRoom { get; set; } = null!;
    public List<Weapon> Weapons { get; set; } = new();
}

public class PlayerPosition
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public float RotationX { get; set; }
    public float RotationY { get; set; }
    public float RotationZ { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
