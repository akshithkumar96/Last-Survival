using LastSurvivalServer.Models;

namespace LastSurvivalServer.DTOs;

public class CreateRoomRequest
{
    public string RoomName { get; set; } = string.Empty;
    public string MapName { get; set; } = string.Empty;
    public int MaxPlayers { get; set; } = 10;
}

public class JoinRoomRequest
{
    public int RoomId { get; set; }
}

public class RoomResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MapName { get; set; } = string.Empty;
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; }
    public GameRoomStatus Status { get; set; }
    public List<PlayerInfo> Players { get; set; } = new();
}

public class PlayerInfo
{
    public int Id { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public float Health { get; set; }
    public bool IsAlive { get; set; }
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public int Score { get; set; }
}

public class PlayerMovementData
{
    public int PlayerId { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public float RotationX { get; set; }
    public float RotationY { get; set; }
    public float RotationZ { get; set; }
    public DateTime Timestamp { get; set; }
}

public class PlayerHealthData
{
    public int PlayerId { get; set; }
    public float Health { get; set; }
    public float MaxHealth { get; set; }
    public bool IsAlive { get; set; }
    public int? AttackerId { get; set; }
}

public class WeaponData
{
    public int PlayerId { get; set; }
    public string WeaponName { get; set; } = string.Empty;
    public WeaponType Type { get; set; }
    public int AmmoCount { get; set; }
    public bool IsEquipped { get; set; }
}

public class WeaponFireData
{
    public int PlayerId { get; set; }
    public string WeaponName { get; set; } = string.Empty;
    public float StartX { get; set; }
    public float StartY { get; set; }
    public float StartZ { get; set; }
    public float DirectionX { get; set; }
    public float DirectionY { get; set; }
    public float DirectionZ { get; set; }
    public DateTime Timestamp { get; set; }
}
