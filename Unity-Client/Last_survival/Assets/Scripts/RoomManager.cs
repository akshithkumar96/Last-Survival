using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class RoomManager : MonoBehaviour
{
    [Header("Server Configuration")]
    public string serverUrl = "https://localhost:7000";
    
    [Header("Current Room Data")]
    public RoomResponse currentRoom;
    public List<RoomResponse> availableRooms = new List<RoomResponse>();
    
    public static RoomManager Instance { get; private set; }
    
    public event Action<RoomResponse> OnRoomCreated;
    public event Action<RoomResponse> OnRoomJoined;
    public event Action OnRoomLeft;
    public event Action<List<RoomResponse>> OnRoomsListUpdated;
    public event Action<string> OnRoomError;
    public event Action OnGameStarted;
    public event Action OnGameEnded;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    public void CreateRoom(string roomName, string mapName, int maxPlayers = 10)
    {
        StartCoroutine(CreateRoomCoroutine(roomName, mapName, maxPlayers));
    }
    
    public void JoinRoom(int roomId)
    {
        StartCoroutine(JoinRoomCoroutine(roomId));
    }
    
    public void LeaveRoom()
    {
        StartCoroutine(LeaveRoomCoroutine());
    }
    
    public void GetAvailableRooms()
    {
        StartCoroutine(GetAvailableRoomsCoroutine());
    }
    
    public void GetRoom(int roomId)
    {
        StartCoroutine(GetRoomCoroutine(roomId));
    }
    
    public void StartGame(int roomId)
    {
        StartCoroutine(StartGameCoroutine(roomId));
    }
    
    public void EndGame(int roomId)
    {
        StartCoroutine(EndGameCoroutine(roomId));
    }
    
    private IEnumerator CreateRoomCoroutine(string roomName, string mapName, int maxPlayers)
    {
        var createRoomRequest = new CreateRoomRequest
        {
            RoomName = roomName,
            MapName = mapName,
            MaxPlayers = maxPlayers
        };
        
        string jsonData = JsonConvert.SerializeObject(createRoomRequest);
        
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var room = JsonConvert.DeserializeObject<RoomResponse>(request.downloadHandler.text);
                currentRoom = room;
                OnRoomCreated?.Invoke(room);
            }
            else
            {
                OnRoomError?.Invoke($"Failed to create room: {request.error}");
            }
        }
    }
    
    private IEnumerator JoinRoomCoroutine(int roomId)
    {
        var joinRoomRequest = new JoinRoomRequest
        {
            RoomId = roomId
        };
        
        string jsonData = JsonConvert.SerializeObject(joinRoomRequest);
        
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/join", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var room = JsonConvert.DeserializeObject<RoomResponse>(request.downloadHandler.text);
                currentRoom = room;
                OnRoomJoined?.Invoke(room);
            }
            else
            {
                OnRoomError?.Invoke($"Failed to join room: {request.error}");
            }
        }
    }
    
    private IEnumerator LeaveRoomCoroutine()
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/leave", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                currentRoom = null;
                OnRoomLeft?.Invoke();
            }
            else
            {
                OnRoomError?.Invoke($"Failed to leave room: {request.error}");
            }
        }
    }
    
    private IEnumerator GetAvailableRoomsCoroutine()
    {
        using (UnityWebRequest request = UnityWebRequest.Get($"{serverUrl}/api/game/rooms"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var rooms = JsonConvert.DeserializeObject<List<RoomResponse>>(request.downloadHandler.text);
                availableRooms = rooms ?? new List<RoomResponse>();
                OnRoomsListUpdated?.Invoke(availableRooms);
            }
            else
            {
                OnRoomError?.Invoke($"Failed to get rooms: {request.error}");
            }
        }
    }
    
    private IEnumerator GetRoomCoroutine(int roomId)
    {
        using (UnityWebRequest request = UnityWebRequest.Get($"{serverUrl}/api/game/rooms/{roomId}"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var room = JsonConvert.DeserializeObject<RoomResponse>(request.downloadHandler.text);
                if (room != null)
                {
                    currentRoom = room;
                }
            }
            else
            {
                OnRoomError?.Invoke($"Failed to get room: {request.error}");
            }
        }
    }
    
    private IEnumerator StartGameCoroutine(int roomId)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/{roomId}/start", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                OnGameStarted?.Invoke();
            }
            else
            {
                OnRoomError?.Invoke($"Failed to start game: {request.error}");
            }
        }
    }
    
    private IEnumerator EndGameCoroutine(int roomId)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/{roomId}/end", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {AuthenticationManager.Instance.currentToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                OnGameEnded?.Invoke();
            }
            else
            {
                OnRoomError?.Invoke($"Failed to end game: {request.error}");
            }
        }
    }
}

[Serializable]
public class CreateRoomRequest
{
    public string RoomName;
    public string MapName;
    public int MaxPlayers;
}

[Serializable]
public class JoinRoomRequest
{
    public int RoomId;
}

[Serializable]
public class RoomResponse
{
    public int Id;
    public string Name;
    public string MapName;
    public int MaxPlayers;
    public int CurrentPlayers;
    public GameRoomStatus Status;
    public List<PlayerInfo> Players = new List<PlayerInfo>();
}

[Serializable]
public class PlayerInfo
{
    public int Id;
    public string PlayerName;
    public float Health;
    public bool IsAlive;
    public int Kills;
    public int Deaths;
    public int Score;
}

public enum GameRoomStatus
{
    Waiting,
    InProgress,
    Finished
}
