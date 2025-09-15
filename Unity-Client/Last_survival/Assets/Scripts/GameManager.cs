using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Game State")]
    public GameState currentState = GameState.MainMenu;
    public bool isInGame = false;
    
    [Header("Player Data")]
    public int currentPlayerId = -1;
    public string currentPlayerName = "";
    
    public static GameManager Instance { get; private set; }
    
    public event Action<GameState> OnGameStateChanged;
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
    
    private void Start()
    {
        InitializeManagers();
        LoadSavedCredentials();
        SetGameState(GameState.MainMenu);
    }
    
    private void InitializeManagers()
    {
        AuthenticationManager.Instance.OnLoginResult += OnLoginResult;
        AuthenticationManager.Instance.OnRegisterResult += OnRegisterResult;
        AuthenticationManager.Instance.OnTokenValidationResult += OnTokenValidationResult;
        
        RoomManager.Instance.OnRoomJoined += OnRoomJoined;
        RoomManager.Instance.OnRoomLeft += OnRoomLeft;
        RoomManager.Instance.OnGameStarted += GameStarted;
        RoomManager.Instance.OnGameEnded += GameEnded;
        RoomManager.Instance.OnRoomError += OnRoomError;
        
        NetworkManager.Instance.OnConnected += OnNetworkConnected;
        NetworkManager.Instance.OnDisconnected += OnNetworkDisconnected;
        NetworkManager.Instance.OnPlayerConnected += OnPlayerConnected;
        NetworkManager.Instance.OnPlayerDisconnected += OnPlayerDisconnected;
        NetworkManager.Instance.OnPlayerPositionUpdated += OnPlayerPositionUpdated;
        NetworkManager.Instance.OnPlayerHealthUpdated += OnPlayerHealthUpdated;
        NetworkManager.Instance.OnError += OnNetworkError;
        
        PositionManager.Instance.OnPlayerPositionUpdated += OnPositionUpdate;
        PositionManager.Instance.OnPlayerHealthUpdated += OnHealthUpdate;
    }
    
    private void LoadSavedCredentials()
    {
        AuthenticationManager.Instance.LoadSavedCredentials();
        
        if (AuthenticationManager.Instance.IsAuthenticated())
        {
            AuthenticationManager.Instance.ValidateToken();
        }
    }
    
    public void SetGameState(GameState newState)
    {
        if (currentState == newState) return;
        
        currentState = newState;
        OnGameStateChanged?.Invoke(currentState);
        
        switch (currentState)
        {
            case GameState.MainMenu:
                HandleMainMenuState();
                break;
            case GameState.Lobby:
                HandleLobbyState();
                break;
            case GameState.InGame:
                HandleInGameState();
                break;
            case GameState.GameOver:
                HandleGameOverState();
                break;
        }
    }
    
    private void HandleMainMenuState()
    {
        isInGame = false;
        Time.timeScale = 1f;
    }
    
    private void HandleLobbyState()
    {
        isInGame = false;
        Time.timeScale = 1f;
        RoomManager.Instance.GetAvailableRooms();
    }
    
    private void HandleInGameState()
    {
        isInGame = true;
        Time.timeScale = 1f;
        PositionManager.Instance.EnablePositionUpdates(true);
    }
    
    private void HandleGameOverState()
    {
        isInGame = false;
        Time.timeScale = 0f;
        PositionManager.Instance.EnablePositionUpdates(false);
    }
    
    public void Login(string username, string password)
    {
        AuthenticationManager.Instance.Login(username, password);
    }
    
    public void Register(string username, string email, string password)
    {
        AuthenticationManager.Instance.Register(username, email, password);
    }
    
    public void Logout()
    {
        if (isInGame)
        {
            LeaveGame();
        }
        
        AuthenticationManager.Instance.Logout();
        SetGameState(GameState.MainMenu);
    }
    
    public void CreateRoom(string roomName, string mapName, int maxPlayers = 10)
    {
        RoomManager.Instance.CreateRoom(roomName, mapName, maxPlayers);
    }
    
    public void JoinRoom(int roomId)
    {
        RoomManager.Instance.JoinRoom(roomId);
    }
    
    public void LeaveRoom()
    {
        RoomManager.Instance.LeaveRoom();
        NetworkManager.Instance.LeaveRoom();
    }
    
    public void StartGame()
    {
        if (RoomManager.Instance.currentRoom != null)
        {
            RoomManager.Instance.StartGame(RoomManager.Instance.currentRoom.Id);
            NetworkManager.Instance.StartGame(RoomManager.Instance.currentRoom.Id);
        }
    }
    
    public void LeaveGame()
    {
        if (RoomManager.Instance.currentRoom != null)
        {
            RoomManager.Instance.EndGame(RoomManager.Instance.currentRoom.Id);
        }
        
        LeaveRoom();
        SetGameState(GameState.Lobby);
    }
    
    public void Respawn()
    {
        NetworkManager.Instance.Respawn();
    }
    
    private void OnLoginResult(bool success, string message)
    {
        if (success)
        {
            currentPlayerName = AuthenticationManager.Instance.currentUsername;
            NetworkManager.Instance.UpdateAccessToken(AuthenticationManager.Instance.currentToken);
            SetGameState(GameState.Lobby);
        }
    }
    
    private void OnRegisterResult(bool success, string message)
    {
        if (success)
        {
            currentPlayerName = AuthenticationManager.Instance.currentUsername;
            NetworkManager.Instance.UpdateAccessToken(AuthenticationManager.Instance.currentToken);
            SetGameState(GameState.Lobby);
        }
    }
    
    private void OnTokenValidationResult(bool isValid)
    {
        if (isValid)
        {
            currentPlayerName = AuthenticationManager.Instance.currentUsername;
            NetworkManager.Instance.UpdateAccessToken(AuthenticationManager.Instance.currentToken);
            SetGameState(GameState.Lobby);
        }
        else
        {
            SetGameState(GameState.MainMenu);
        }
    }
    
    private void OnRoomJoined(RoomResponse room)
    {
        NetworkManager.Instance.JoinRoom(room.Id);
        SetGameState(GameState.Lobby);
    }
    
    private void OnRoomLeft()
    {
        SetGameState(GameState.Lobby);
    }
    
    private void GameStarted()
    {
        SetGameState(GameState.InGame);
        OnGameStarted?.Invoke();
    }
    
    private void GameEnded()
    {
        SetGameState(GameState.GameOver);
        OnGameEnded?.Invoke();
    }
    
    private void OnRoomError(string error)
    {
        Debug.LogError($"Room Error: {error}");
    }
    
    private void OnNetworkConnected()
    {
        Debug.Log("Connected to game server");
    }
    
    private void OnNetworkDisconnected()
    {
        Debug.Log("Disconnected from game server");
        if (isInGame)
        {
            SetGameState(GameState.MainMenu);
        }
    }
    
    private void OnPlayerConnected(int playerId, string playerName)
    {
        Debug.Log($"Player connected: {playerName} (ID: {playerId})");
    }
    
    private void OnPlayerDisconnected(int playerId, string playerName)
    {
        Debug.Log($"Player disconnected: {playerName} (ID: {playerId})");
    }
    
    private void OnPlayerPositionUpdated(PlayerMovementData data)
    {
        if (data.PlayerId != currentPlayerId)
        {
            // Handle other players' position updates
            Debug.Log($"Player {data.PlayerId} moved to ({data.X}, {data.Y}, {data.Z})");
        }
    }
    
    private void OnPlayerHealthUpdated(PlayerHealthData data)
    {
        if (data.PlayerId != currentPlayerId)
        {
            // Handle other players' health updates
            Debug.Log($"Player {data.PlayerId} health: {data.Health}/{data.MaxHealth}");
        }
    }
    
    private void OnPositionUpdate(PlayerMovementData data)
    {
        NetworkManager.Instance.UpdatePosition(data);
    }
    
    private void OnHealthUpdate(PlayerHealthData data)
    {
        NetworkManager.Instance.UpdateHealth(data);
    }
    
    private void OnNetworkError(string error)
    {
        Debug.LogError($"Network Error: {error}");
    }
    
    public void SetCurrentPlayerId(int playerId)
    {
        currentPlayerId = playerId;
        PositionManager.Instance.Initialize(playerId);
    }
    
    private void OnDestroy()
    {
        if (AuthenticationManager.Instance != null)
        {
            AuthenticationManager.Instance.OnLoginResult -= OnLoginResult;
            AuthenticationManager.Instance.OnRegisterResult -= OnRegisterResult;
            AuthenticationManager.Instance.OnTokenValidationResult -= OnTokenValidationResult;
        }
        
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnRoomJoined -= OnRoomJoined;
            RoomManager.Instance.OnRoomLeft -= OnRoomLeft;
            RoomManager.Instance.OnGameStarted -= GameStarted;
            RoomManager.Instance.OnGameEnded -= GameEnded;
            RoomManager.Instance.OnRoomError -= OnRoomError;
        }
        
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.OnConnected -= OnNetworkConnected;
            NetworkManager.Instance.OnDisconnected -= OnNetworkDisconnected;
            NetworkManager.Instance.OnPlayerConnected -= OnPlayerConnected;
            NetworkManager.Instance.OnPlayerDisconnected -= OnPlayerDisconnected;
            NetworkManager.Instance.OnPlayerPositionUpdated -= OnPlayerPositionUpdated;
            NetworkManager.Instance.OnPlayerHealthUpdated -= OnPlayerHealthUpdated;
            NetworkManager.Instance.OnError -= OnNetworkError;
        }
        
        if (PositionManager.Instance != null)
        {
            PositionManager.Instance.OnPlayerPositionUpdated -= OnPositionUpdate;
            PositionManager.Instance.OnPlayerHealthUpdated -= OnHealthUpdate;
        }
    }
}

public enum GameState
{
    MainMenu,
    Lobby,
    InGame,
    GameOver
}
