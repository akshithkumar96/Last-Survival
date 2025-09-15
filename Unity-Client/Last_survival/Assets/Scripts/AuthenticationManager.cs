using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class AuthenticationManager : MonoBehaviour
{
    [Header("Server Configuration")]
    public string serverUrl = "https://localhost:7000";
    
    [Header("Authentication Data")]
    public string currentToken = "";
    public string currentUsername = "";
    public string currentEmail = "";
    
    public static AuthenticationManager Instance { get; private set; }
    
    public event Action<bool, string> OnLoginResult;
    public event Action<bool, string> OnRegisterResult;
    public event Action<bool> OnTokenValidationResult;
    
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
    
    public void Login(string username, string password)
    {
        StartCoroutine(LoginCoroutine(username, password));
    }
    
    public void Register(string username, string email, string password)
    {
        StartCoroutine(RegisterCoroutine(username, email, password));
    }
    
    public void ValidateToken()
    {
        if (string.IsNullOrEmpty(currentToken))
        {
            OnTokenValidationResult?.Invoke(false);
            return;
        }
        
        StartCoroutine(ValidateTokenCoroutine());
    }
    
    private IEnumerator LoginCoroutine(string username, string password)
    {
        var loginRequest = new LoginRequest
        {
            Username = username,
            Password = password
        };
        
        string jsonData = JsonConvert.SerializeObject(loginRequest);
        
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/auth/login", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var authResponse = JsonConvert.DeserializeObject<AuthResponse>(request.downloadHandler.text);
                
                if (authResponse.Success)
                {
                    currentToken = authResponse.Token;
                    currentUsername = authResponse.Username;
                    currentEmail = authResponse.Email;
                    
                    PlayerPrefs.SetString("AuthToken", currentToken);
                    PlayerPrefs.SetString("Username", currentUsername);
                    PlayerPrefs.SetString("Email", currentEmail);
                    PlayerPrefs.Save();
                    
                    OnLoginResult?.Invoke(true, "Login successful");
                }
                else
                {
                    OnLoginResult?.Invoke(false, authResponse.Message);
                }
            }
            else
            {
                OnLoginResult?.Invoke(false, $"Login failed: {request.error}");
            }
        }
    }
    
    private IEnumerator RegisterCoroutine(string username, string email, string password)
    {
        var registerRequest = new RegisterRequest
        {
            Username = username,
            Email = email,
            Password = password
        };
        
        string jsonData = JsonConvert.SerializeObject(registerRequest);
        
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/auth/register", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                var authResponse = JsonConvert.DeserializeObject<AuthResponse>(request.downloadHandler.text);
                
                if (authResponse.Success)
                {
                    currentToken = authResponse.Token;
                    currentUsername = authResponse.Username;
                    currentEmail = authResponse.Email;
                    
                    PlayerPrefs.SetString("AuthToken", currentToken);
                    PlayerPrefs.SetString("Username", currentUsername);
                    PlayerPrefs.SetString("Email", currentEmail);
                    PlayerPrefs.Save();
                    
                    OnRegisterResult?.Invoke(true, "Registration successful");
                }
                else
                {
                    OnRegisterResult?.Invoke(false, authResponse.Message);
                }
            }
            else
            {
                OnRegisterResult?.Invoke(false, $"Registration failed: {request.error}");
            }
        }
    }
    
    private IEnumerator ValidateTokenCoroutine()
    {
        string jsonData = JsonConvert.SerializeObject(currentToken);
        
        using (UnityWebRequest request = new UnityWebRequest($"{serverUrl}/api/auth/validate", "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                bool isValid = JsonConvert.DeserializeObject<bool>(request.downloadHandler.text);
                OnTokenValidationResult?.Invoke(isValid);
            }
            else
            {
                OnTokenValidationResult?.Invoke(false);
            }
        }
    }
    
    public void LoadSavedCredentials()
    {
        currentToken = PlayerPrefs.GetString("AuthToken", "");
        currentUsername = PlayerPrefs.GetString("Username", "");
        currentEmail = PlayerPrefs.GetString("Email", "");
    }
    
    public void Logout()
    {
        currentToken = "";
        currentUsername = "";
        currentEmail = "";
        
        PlayerPrefs.DeleteKey("AuthToken");
        PlayerPrefs.DeleteKey("Username");
        PlayerPrefs.DeleteKey("Email");
        PlayerPrefs.Save();
    }
    
    public bool IsAuthenticated()
    {
        return !string.IsNullOrEmpty(currentToken);
    }
}

[Serializable]
public class LoginRequest
{
    public string Username;
    public string Password;
}

[Serializable]
public class RegisterRequest
{
    public string Username;
    public string Email;
    public string Password;
}

[Serializable]
public class AuthResponse
{
    public string Token;
    public string Username;
    public string Email;
    public bool Success;
    public string Message;
}
