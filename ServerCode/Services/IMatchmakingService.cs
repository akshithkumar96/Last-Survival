using LastSurvivalServer.DTOs;

namespace LastSurvivalServer.Services;

public interface IMatchmakingService
{
    Task<RoomResponse> CreateRoomAsync(CreateRoomRequest request, int userId);
    Task<RoomResponse> JoinRoomAsync(JoinRoomRequest request, int userId, string connectionId);
    Task<bool> LeaveRoomAsync(int userId);
    Task<List<RoomResponse>> GetAvailableRoomsAsync();
    Task<RoomResponse?> GetRoomByIdAsync(int roomId);
    Task<bool> StartGameAsync(int roomId, int userId);
    Task<bool> EndGameAsync(int roomId, int userId);
}
