using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class NetworkManager : MonoBehaviour
{
    [Header("Server Configuration")]
    public string serverUrl = "https://localhost:7000";
    
    [Header("Connection Status")]
    public bool isConnected = false;
    public bool isConnecting = false;
    
    public static NetworkManager Instance { get; private set; }
    
    public event Action OnConnected;
    public event Action OnDisconnected;
    public event Action<string> OnConnectionError;
    public event Action<RoomResponse> OnRoomUpdated;
    public event Action<RoomResponse> OnJoinedRoom;
    public event Action OnLeftRoom;
    public event Action OnGameStarted;
    public event Action OnGameEnded;
    public event Action<int, string> OnPlayerConnected;
    public event Action<int, string> OnPlayerDisconnected;
    public event Action<PlayerMovementData> OnPlayerPositionUpdated;
    public event Action<PlayerHealthData> OnPlayerHealthUpdated;
    public event Action<int, string> OnWeaponEquipped;
    public event Action<WeaponFireData> OnWeaponFired;
    public event Action<int> OnPlayerRespawned;
    public event Action<string> OnError;
    
    private string accessToken;
    private bool isPolling = false;
    private float pollInterval = 0.1f;
    private float lastPollTime = 0f;
    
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
    
    private void Start()
    {
        accessToken = AuthenticationManager.Instance.currentToken;
    }
    
    public void Connect()
    {
        if (isConnected || isConnecting)
            return;
        
        isConnecting = true;
        
        try
        {
            isConnected = true;
            isConnecting = false;
            isPolling = true;
            OnConnected?.Invoke();
        }
        catch (Exception ex)
        {
            isConnecting = false;
            OnConnectionError?.Invoke($"Failed to connect: {ex.Message}");
        }
    }
    
    public void Disconnect()
    {
        isConnected = false;
        isPolling = false;
        OnDisconnected?.Invoke();
    }
    
    private void Update()
    {
        if (isPolling && isConnected)
        {
            if (Time.time - lastPollTime >= pollInterval)
            {
                StartCoroutine(PollForUpdates());
                lastPollTime = Time.time;
            }
        }
    }
    
    private IEnumerator PollForUpdates()
    {
        yield return StartCoroutine(GetGameUpdates());
    }
    
    private IEnumerator GetGameUpdates()
    {
        using (UnityWebRequest request = UnityWebRequest.Get($"{serverUrl}/api/game/updates"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var updates = JsonConvert.DeserializeObject<GameUpdates>(request.downloadHandler.text);
                    ProcessGameUpdates(updates);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to parse game updates: {ex.Message}");
                }
            }
        }
    }
    
    private void ProcessGameUpdates(GameUpdates updates)
    {
        if (updates == null) return;
        
        foreach (var roomUpdate in updates.RoomUpdates)
        {
            OnRoomUpdated?.Invoke(roomUpdate);
        }
        
        foreach (var playerUpdate in updates.PlayerUpdates)
        {
            OnPlayerPositionUpdated?.Invoke(playerUpdate);
        }
        
        foreach (var healthUpdate in updates.HealthUpdates)
        {
            OnPlayerHealthUpdated?.Invoke(healthUpdate);
        }
        
        if (updates.GameStarted)
        {
            OnGameStarted?.Invoke();
        }
        
        if (updates.GameEnded)
        {
            OnGameEnded?.Invoke();
        }
    }
    
    public void JoinRoom(int roomId)
    {
        if (!isConnected) return;
        StartCoroutine(JoinRoomCoroutine(roomId));
    }
    
    public void LeaveRoom()
    {
        if (!isConnected) return;
        StartCoroutine(LeaveRoomCoroutine());
    }
    
    public void StartGame(int roomId)
    {
        if (!isConnected) return;
        StartCoroutine(StartGameCoroutine(roomId));
    }
    
    public void UpdatePosition(PlayerMovementData data)
    {
        if (!isConnected) return;
        StartCoroutine(UpdatePositionCoroutine(data));
    }
    
    public void UpdateHealth(PlayerHealthData data)
    {
        if (!isConnected) return;
        StartCoroutine(UpdateHealthCoroutine(data));
    }
    
    public void EquipWeapon(string weaponName)
    {
        if (!isConnected) return;
        StartCoroutine(EquipWeaponCoroutine(weaponName));
    }
    
    public void FireWeapon(WeaponFireData data)
    {
        if (!isConnected) return;
        StartCoroutine(FireWeaponCoroutine(data));
    }
    
    public void Respawn()
    {
        if (!isConnected) return;
        StartCoroutine(RespawnCoroutine());
    }
    
    private IEnumerator JoinRoomCoroutine(int roomId)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/join", "POST"))
        {
            string jsonData = JsonConvert.SerializeObject(new { RoomId = roomId });
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to join room: {request.error}");
            }
        }
    }
    
    private IEnumerator LeaveRoomCoroutine()
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/leave", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to leave room: {request.error}");
            }
        }
    }
    
    private IEnumerator StartGameCoroutine(int roomId)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/rooms/{roomId}/start", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to start game: {request.error}");
            }
        }
    }
    
    private IEnumerator UpdatePositionCoroutine(PlayerMovementData data)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/position", "POST"))
        {
            string jsonData = JsonConvert.SerializeObject(data);
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to update position: {request.error}");
            }
        }
    }
    
    private IEnumerator UpdateHealthCoroutine(PlayerHealthData data)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/health", "POST"))
        {
            string jsonData = JsonConvert.SerializeObject(data);
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to update health: {request.error}");
            }
        }
    }
    
    private IEnumerator EquipWeaponCoroutine(string weaponName)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/weapon/equip", "POST"))
        {
            string jsonData = JsonConvert.SerializeObject(new { WeaponName = weaponName });
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to equip weapon: {request.error}");
            }
        }
    }
    
    private IEnumerator FireWeaponCoroutine(WeaponFireData data)
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/weapon/fire", "POST"))
        {
            string jsonData = JsonConvert.SerializeObject(data);
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to fire weapon: {request.error}");
            }
        }
    }
    
    private IEnumerator RespawnCoroutine()
    {
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/game/respawn", "POST"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            yield return request.SendWebRequest();
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                OnError?.Invoke($"Failed to respawn: {request.error}");
            }
        }
    }
    
    public void UpdateAccessToken(string newToken)
    {
        accessToken = newToken;
    }
    
    private void OnDestroy()
    {
        Disconnect();
    }
    
    private void OnApplicationQuit()
    {
        Disconnect();
    }
}

[Serializable]
public class WeaponFireData
{
    public int PlayerId;
    public string WeaponName;
    public float StartX;
    public float StartY;
    public float StartZ;
    public float DirectionX;
    public float DirectionY;
    public float DirectionZ;
    public DateTime Timestamp;
}

[Serializable]
public class GameUpdates
{
    public List<RoomResponse> RoomUpdates = new List<RoomResponse>();
    public List<PlayerMovementData> PlayerUpdates = new List<PlayerMovementData>();
    public List<PlayerHealthData> HealthUpdates = new List<PlayerHealthData>();
    public bool GameStarted = false;
    public bool GameEnded = false;
}
