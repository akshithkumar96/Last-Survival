using Microsoft.EntityFrameworkCore;
using LastSurvivalServer.Data;
using LastSurvivalServer.DTOs;
using LastSurvivalServer.Models;

namespace LastSurvivalServer.Services;

public class MatchmakingService : IMatchmakingService
{
    private readonly GameDbContext _context;

    public MatchmakingService(GameDbContext context)
    {
        _context = context;
    }

    public async Task<RoomResponse> CreateRoomAsync(CreateRoomRequest request, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            throw new UnauthorizedAccessException("User not found");

        var room = new GameRoom
        {
            Name = request.RoomName,
            MapName = request.MapName,
            MaxPlayers = request.MaxPlayers,
            CurrentPlayers = 0,
            Status = GameRoomStatus.Waiting,
            CreatedAt = DateTime.UtcNow
        };

        _context.GameRooms.Add(room);
        await _context.SaveChangesAsync();

        var player = new Player
        {
            UserId = userId,
            GameRoomId = room.Id,
            PlayerName = user.Username,
            ConnectionId = string.Empty,
            Health = 100f,
            MaxHealth = 100f,
            IsAlive = true,
            JoinedAt = DateTime.UtcNow
        };

        _context.Players.Add(player);
        room.CurrentPlayers = 1;
        await _context.SaveChangesAsync();

        return await GetRoomByIdAsync(room.Id) ?? new RoomResponse();
    }

    public async Task<RoomResponse> JoinRoomAsync(JoinRoomRequest request, int userId, string connectionId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            throw new UnauthorizedAccessException("User not found");

        var room = await _context.GameRooms
            .Include(r => r.Players)
            .FirstOrDefaultAsync(r => r.Id == request.RoomId);

        if (room == null)
            throw new ArgumentException("Room not found");

        if (room.Status != GameRoomStatus.Waiting)
            throw new InvalidOperationException("Room is not available for joining");

        if (room.CurrentPlayers >= room.MaxPlayers)
            throw new InvalidOperationException("Room is full");

        var existingPlayer = await _context.Players
            .FirstOrDefaultAsync(p => p.UserId == userId && p.GameRoomId == request.RoomId);

        if (existingPlayer != null)
        {
            existingPlayer.ConnectionId = connectionId;
            existingPlayer.LastSeen = DateTime.UtcNow;
        }
        else
        {
            var player = new Player
            {
                UserId = userId,
                GameRoomId = request.RoomId,
                PlayerName = user.Username,
                ConnectionId = connectionId,
                Health = 100f,
                MaxHealth = 100f,
                IsAlive = true,
                JoinedAt = DateTime.UtcNow,
                LastSeen = DateTime.UtcNow
            };

            _context.Players.Add(player);
            room.CurrentPlayers++;
        }

        await _context.SaveChangesAsync();
        return await GetRoomByIdAsync(request.RoomId) ?? new RoomResponse();
    }

    public async Task<bool> LeaveRoomAsync(int userId)
    {
        var player = await _context.Players
            .Include(p => p.GameRoom)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (player == null)
            return false;

        var room = player.GameRoom;
        if (room.Status == GameRoomStatus.InProgress)
            return false;

        _context.Players.Remove(player);
        room.CurrentPlayers--;

        if (room.CurrentPlayers == 0)
        {
            _context.GameRooms.Remove(room);
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<RoomResponse>> GetAvailableRoomsAsync()
    {
        var rooms = await _context.GameRooms
            .Where(r => r.Status == GameRoomStatus.Waiting)
            .Include(r => r.Players)
            .ToListAsync();

        return rooms.Select(room => new RoomResponse
        {
            Id = room.Id,
            Name = room.Name,
            MapName = room.MapName,
            MaxPlayers = room.MaxPlayers,
            CurrentPlayers = room.CurrentPlayers,
            Status = room.Status,
            Players = room.Players.Select(p => new PlayerInfo
            {
                Id = p.Id,
                PlayerName = p.PlayerName,
                Health = p.Health,
                IsAlive = p.IsAlive,
                Kills = p.Kills,
                Deaths = p.Deaths,
                Score = p.Score
            }).ToList()
        }).ToList();
    }

    public async Task<RoomResponse?> GetRoomByIdAsync(int roomId)
    {
        var room = await _context.GameRooms
            .Include(r => r.Players)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null)
            return null;

        return new RoomResponse
        {
            Id = room.Id,
            Name = room.Name,
            MapName = room.MapName,
            MaxPlayers = room.MaxPlayers,
            CurrentPlayers = room.CurrentPlayers,
            Status = room.Status,
            Players = room.Players.Select(p => new PlayerInfo
            {
                Id = p.Id,
                PlayerName = p.PlayerName,
                Health = p.Health,
                IsAlive = p.IsAlive,
                Kills = p.Kills,
                Deaths = p.Deaths,
                Score = p.Score
            }).ToList()
        };
    }

    public async Task<bool> StartGameAsync(int roomId, int userId)
    {
        var room = await _context.GameRooms
            .Include(r => r.Players)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null || room.Status != GameRoomStatus.Waiting)
            return false;

        var player = room.Players.FirstOrDefault(p => p.UserId == userId);
        if (player == null)
            return false;

        room.Status = GameRoomStatus.InProgress;
        room.StartedAt = DateTime.UtcNow;

        foreach (var roomPlayer in room.Players)
        {
            roomPlayer.Health = 100f;
            roomPlayer.IsAlive = true;
            roomPlayer.Kills = 0;
            roomPlayer.Deaths = 0;
            roomPlayer.Score = 0;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EndGameAsync(int roomId, int userId)
    {
        var room = await _context.GameRooms.FindAsync(roomId);
        if (room == null || room.Status != GameRoomStatus.InProgress)
            return false;

        room.Status = GameRoomStatus.Finished;
        room.EndedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }
}
