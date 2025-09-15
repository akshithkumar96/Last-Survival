using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UIController : MonoBehaviour
{
    [Header("Authentication UI")]
    public GameObject loginPanel;
    public GameObject registerPanel;
    public TMP_InputField loginUsernameField;
    public TMP_InputField loginPasswordField;
    public TMP_InputField registerUsernameField;
    public TMP_InputField registerEmailField;
    public TMP_InputField registerPasswordField;
    public Button loginButton;
    public Button registerButton;
    public Button showRegisterButton;
    public Button showLoginButton;
    public TMP_Text authStatusText;
    
    [Header("Lobby UI")]
    public GameObject lobbyPanel;
    public GameObject roomListPanel;
    public Transform roomListContent;
    public GameObject roomItemPrefab;
    public TMP_InputField roomNameField;
    public TMP_InputField mapNameField;
    public TMP_InputField maxPlayersField;
    public Button createRoomButton;
    public Button refreshRoomsButton;
    public Button logoutButton;
    
    [Header("Game UI")]
    public GameObject gamePanel;
    public TextMeshProUGUI playerHealthText;
    public TextMeshProUGUI playerScoreText;
    public Button leaveGameButton;
    
    [Header("Status UI")]
    public TextMeshProUGUI connectionStatusText;
    public TextMeshProUGUI gameStateText;
    
    private List<GameObject> roomItems = new List<GameObject>();
    
    private void Start()
    {
        InitializeUI();
        SubscribeToEvents();
    }
    
    private void InitializeUI()
    {
        ShowLoginPanel();
        UpdateConnectionStatus("Disconnected");
        UpdateGameState("Main Menu");
    }
    
    private void SubscribeToEvents()
    {
        AuthenticationManager.Instance.OnLoginResult += OnLoginResult;
        AuthenticationManager.Instance.OnRegisterResult += OnRegisterResult;
        
        RoomManager.Instance.OnRoomsListUpdated += OnRoomsListUpdated;
        RoomManager.Instance.OnRoomJoined += OnRoomJoined;
        RoomManager.Instance.OnRoomLeft += OnRoomLeft;
        RoomManager.Instance.OnGameStarted += OnGameStarted;
        RoomManager.Instance.OnGameEnded += OnGameEnded;
        
        NetworkManager.Instance.OnConnected += OnNetworkConnected;
        NetworkManager.Instance.OnDisconnected += OnNetworkDisconnected;
        
        GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
    }
    
    private void ShowLoginPanel()
    {
        loginPanel.SetActive(true);
        registerPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        gamePanel.SetActive(false);
    }
    
    private void ShowRegisterPanel()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(true);
        lobbyPanel.SetActive(false);
        gamePanel.SetActive(false);
    }
    
    private void ShowLobbyPanel()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        gamePanel.SetActive(false);
    }
    
    private void ShowGamePanel()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(false);
        lobbyPanel.SetActive(false);
        gamePanel.SetActive(true);
    }
    
    public void OnLoginButtonClicked()
    {
        string username = loginUsernameField.text;
        string password = loginPasswordField.text;
        
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            UpdateAuthStatus("Please enter username and password", false);
            return;
        }
        
        GameManager.Instance.Login(username, password);
        UpdateAuthStatus("Logging in...", true);
    }
    
    public void OnRegisterButtonClicked()
    {
        string username = registerUsernameField.text;
        string email = registerEmailField.text;
        string password = registerPasswordField.text;
        
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            UpdateAuthStatus("Please fill all fields", false);
            return;
        }
        
        GameManager.Instance.Register(username, email, password);
        UpdateAuthStatus("Registering...", true);
    }
    
    public void OnShowRegisterButtonClicked()
    {
        ShowRegisterPanel();
    }
    
    public void OnShowLoginButtonClicked()
    {
        ShowLoginPanel();
    }
    
    public void OnCreateRoomButtonClicked()
    {
        string roomName = roomNameField.text;
        string mapName = mapNameField.text;
        int maxPlayers = 10;
        
        if (int.TryParse(maxPlayersField.text, out int parsedMaxPlayers))
        {
            maxPlayers = parsedMaxPlayers;
        }
        
        if (string.IsNullOrEmpty(roomName) || string.IsNullOrEmpty(mapName))
        {
            UpdateAuthStatus("Please enter room name and map name", false);
            return;
        }
        
        GameManager.Instance.CreateRoom(roomName, mapName, maxPlayers);
    }
    
    public void OnRefreshRoomsButtonClicked()
    {
        RoomManager.Instance.GetAvailableRooms();
    }
    
    public void OnLogoutButtonClicked()
    {
        GameManager.Instance.Logout();
        ShowLoginPanel();
        UpdateAuthStatus("Logged out", true);
    }
    
    public void OnLeaveGameButtonClicked()
    {
        GameManager.Instance.LeaveGame();
    }
    
    private void OnLoginResult(bool success, string message)
    {
        UpdateAuthStatus(message, success);
        if (success)
        {
            ShowLobbyPanel();
            NetworkManager.Instance.Connect();
        }
    }
    
    private void OnRegisterResult(bool success, string message)
    {
        UpdateAuthStatus(message, success);
        if (success)
        {
            ShowLobbyPanel();
            NetworkManager.Instance.Connect();
        }
    }
    
    private void OnRoomsListUpdated(List<RoomResponse> rooms)
    {
        ClearRoomList();
        
        foreach (var room in rooms)
        {
            CreateRoomItem(room);
        }
    }
    
    private void OnRoomJoined(RoomResponse room)
    {
        UpdateAuthStatus($"Joined room: {room.Name}", true);
    }
    
    private void OnRoomLeft()
    {
        UpdateAuthStatus("Left room", true);
    }
    
    private void OnGameStarted()
    {
        ShowGamePanel();
        UpdateAuthStatus("Game started!", true);
    }
    
    private void OnGameEnded()
    {
        ShowLobbyPanel();
        UpdateAuthStatus("Game ended", true);
    }
    
    private void OnNetworkConnected()
    {
        UpdateConnectionStatus("Connected");
    }
    
    private void OnNetworkDisconnected()
    {
        UpdateConnectionStatus("Disconnected");
    }
    
    private void OnGameStateChanged(GameState newState)
    {
        UpdateGameState(newState.ToString());
        
        switch (newState)
        {
            case GameState.MainMenu:
                ShowLoginPanel();
                break;
            case GameState.Lobby:
                ShowLobbyPanel();
                break;
            case GameState.InGame:
                ShowGamePanel();
                break;
            case GameState.GameOver:
                ShowLobbyPanel();
                break;
        }
    }
    
    private void CreateRoomItem(RoomResponse room)
    {
        GameObject roomItem = Instantiate(roomItemPrefab, roomListContent);
        roomItems.Add(roomItem);
        
        var roomNameText = roomItem.transform.Find("RoomName").GetComponent<TextMeshProUGUI>();
        var roomInfoText = roomItem.transform.Find("RoomInfo").GetComponent<TextMeshProUGUI>();
        var joinButton = roomItem.transform.Find("JoinButton").GetComponent<Button>();
        
        roomNameText.text = room.Name;
        roomInfoText.text = $"{room.CurrentPlayers}/{room.MaxPlayers} players - {room.MapName} - {room.Status}";
        
        joinButton.onClick.RemoveAllListeners();
        joinButton.onClick.AddListener(() => OnJoinRoomClicked(room.Id));
        
        if (room.CurrentPlayers >= room.MaxPlayers || room.Status != GameRoomStatus.Waiting)
        {
            joinButton.interactable = false;
        }
    }
    
    private void OnJoinRoomClicked(int roomId)
    {
        GameManager.Instance.JoinRoom(roomId);
    }
    
    private void ClearRoomList()
    {
        foreach (var item in roomItems)
        {
            if (item != null)
            {
                Destroy(item);
            }
        }
        roomItems.Clear();
    }
    
    private void UpdateAuthStatus(string message, bool isSuccess)
    {
        authStatusText.text = message;
        authStatusText.color = isSuccess ? Color.green : Color.red;
    }
    
    private void UpdateConnectionStatus(string status)
    {
        connectionStatusText.text = $"Connection: {status}";
        connectionStatusText.color = status == "Connected" ? Color.green : Color.red;
    }
    
    private void UpdateGameState(string state)
    {
        gameStateText.text = $"State: {state}";
    }
    
    private void Update()
    {
        if (GameManager.Instance.isInGame)
        {
            UpdateGameUI();
        }
    }
    
    private void UpdateGameUI()
    {
        if (PositionManager.Instance != null)
        {
            playerHealthText.text = $"Health: {PositionManager.Instance.lastSentHealth:F0}";
        }
        
        playerScoreText.text = "Score: 0";
    }
    
    private void OnDestroy()
    {
        if (AuthenticationManager.Instance != null)
        {
            AuthenticationManager.Instance.OnLoginResult -= OnLoginResult;
            AuthenticationManager.Instance.OnRegisterResult -= OnRegisterResult;
        }
        
        if (RoomManager.Instance != null)
        {
            RoomManager.Instance.OnRoomsListUpdated -= OnRoomsListUpdated;
            RoomManager.Instance.OnRoomJoined -= OnRoomJoined;
            RoomManager.Instance.OnRoomLeft -= OnRoomLeft;
            RoomManager.Instance.OnGameStarted -= OnGameStarted;
            RoomManager.Instance.OnGameEnded -= OnGameEnded;
        }
        
        if (NetworkManager.Instance != null)
        {
            NetworkManager.Instance.OnConnected -= OnNetworkConnected;
            NetworkManager.Instance.OnDisconnected -= OnNetworkDisconnected;
        }
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
        }
    }
}
