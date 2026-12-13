using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;

[Serializable]
public class GoogleUserProfile
{
    public string id, email, name, picture;
}

/// <summary>Browser OAuth with a private, single-use polling handoff. Profile data never authenticates an account.</summary>
public class GoogleLogin : MonoBehaviour
{
    [SerializeField] private string backendBaseUrl = "https://lt-ahmed.onrender.com";
    public GameObject loadingBar, signInWithGoogleButton;
    public GoogleUserProfile userProfile;
    public bool IsWaitingForBrowser { get; private set; }
    public event Action<string> OnSignInFailed;
    private Coroutine pollRoutine;
    private UnityWebRequest activeRequest;
    private string state, verifier;
    private string requestFailureMessage;
    private string linkPlayerId;
    private int attempt;
    private double requestStarted;
    [Serializable] private class StartRequest { public string challenge; }
    [Serializable] private class PollRequest { public string state, verifier; }
    [Serializable] private class AuthResponse
    {
        public string state, authorizationUrl, status, message, idToken, connectionId, email, name, picture;
    }
    private static string Url64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public void LoginWithGoogle()
    {
        StartSignIn(null);
    }

    public void ConnectGoogleToCurrentPlayer()
    {
        string player = PlayFabManager.Instance?.StorePlayerId;
        if (string.IsNullOrEmpty(player)) { Failed("Sign in before connecting Google in Settings."); return; }
        StartSignIn(player);
    }

    private void StartSignIn(string targetPlayer)
    {
        if (IsWaitingForBrowser) { Trace("Ignored another click while waiting for the browser."); return; }
        attempt++;
        if (PlayFabManager.Instance == null)
        { Warn("Cannot start: PlayFabManager is missing. Open Login_Screen and check its PlayFabManager component."); Failed("Sign-in service is unavailable. Please use email."); return; }
        if (PlayFabManager.Instance.IsAuthenticating)
        { Warn("Ignored Google sign-in while another PlayFab authentication request is active."); return; }
        if (!Uri.TryCreate(backendBaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
        { Warn("Invalid backendBaseUrl. Set GoogleLogin's backend URL to the plain HTTPS Render service URL."); Failed("Google sign-in is unavailable. Please use email."); return; }
        Trace($"Starting sign-in; backend={Origin(uri)}; platform={Application.platform}; editor={Application.isEditor}; request timeout=15s.");
        var secret = new byte[32];
        using (var random = RandomNumberGenerator.Create()) random.GetBytes(secret);
        verifier = Url64(secret);
        string challenge;
        using (var sha = SHA256.Create()) challenge = Url64(sha.ComputeHash(Encoding.UTF8.GetBytes(verifier)));
        IsWaitingForBrowser = true;
        linkPlayerId = targetPlayer;
        pollRoutine = StartCoroutine(Authenticate(challenge));
    }

    private UnityWebRequest Post(string path, object body)
    {
        requestStarted = Time.realtimeSinceStartupAsDouble;
        var request = new UnityWebRequest(backendBaseUrl.TrimEnd('/') + path, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 15;
        return request;
    }
    // The response body can contain an ID token or profile. Never print it or raw request errors.
    private AuthResponse ReadResponse(string stage)
    {
        var request = activeRequest;
        activeRequest = null;
        requestFailureMessage = null;
        try
        {
            if (request.result != UnityWebRequest.Result.Success)
            {
                Warn($"{stage}: result={request.result}; HTTP={request.responseCode}; elapsed={Time.realtimeSinceStartupAsDouble - requestStarted:F1}s. " +
                    RequestHelp(request.result, request.responseCode, request.error, stage));
                requestFailureMessage = request.responseCode > 0
                    ? $"Google sign-in failed (HTTP {request.responseCode}). Please retry or use email."
                    : "Google sign-in could not connect. Please check your connection or use email.";
                return null;
            }
            try
            {
                var response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                if (response != null) return response;
            }
            catch (ArgumentException) { }
            Warn($"{stage}: HTTP={request.responseCode}, but the response was not a valid authentication JSON object. Check the deployed backend and route; response body omitted.");
            requestFailureMessage = "Google sign-in received an invalid server response. Please retry or use email.";
            return null;
        }
        finally { request.Dispose(); }
    }

    private static string RequestHelp(UnityWebRequest.Result result, long code, string error, string stage)
    {
        // Only classify the native error; its raw text could contain a URL or credentials.
        string native = (error ?? "").ToLowerInvariant();
        if (native.Contains("resolve") || native.Contains("dns"))
            return "DNS lookup failed. Check the backend hostname, internet connection, VPN, and DNS settings.";
        if (native.Contains("timed out") || native.Contains("timeout"))
            return "Request timed out after 15s. Check the service status; a sleeping Render instance may need time to wake before retrying.";
        if (native.Contains("ssl") || native.Contains("tls") || native.Contains("certificate"))
            return "TLS/certificate failure. Check the HTTPS certificate and device clock; do not disable certificate validation.";
        if (code == 503 && stage == "start")
            return "The backend is unavailable. If its root status says ready:false, check Render startup logs for the failing CLIENT_ID, CLIENT_SECRET, REDIRECT_URI, or PLAYFAB_GOOGLE_CONNECTION_ID variable. Save and redeploy the same service the game uses.";
        if (code == 404 && stage == "poll")
            return "The sign-in handoff expired or was lost after a backend restart. Restart Google sign-in; use one backend instance for the current in-memory handoff.";
        if (code == 404 || code == 405 || code == 410)
            return "The authentication route is missing or outdated. Confirm the backend URL and deploy the updated auth-app.js with npm start (sever.js).";
        if (code == 429) return "Too many requests. Wait one minute and retry sign-in once.";
        if (code >= 500) return "Backend/server failure. Check Render service health and logs, then retry.";
        if (code == 400) return "The backend rejected the sign-in request. Use matching current game and backend versions, then restart sign-in.";
        if (code == 401 || code == 403) return "The request was blocked. Check proxy/access restrictions for the backend authentication routes.";
        if (result == UnityWebRequest.Result.DataProcessingError) return "Unity could not process the response. Check the backend deployment and response format.";
        return "Could not reach the authentication backend. Check connectivity, the HTTPS backend URL, and Render service status.";
    }

    private static string Origin(Uri uri) => uri.Scheme + "://" + uri.Authority;
    private void Trace(string message) => Debug.Log($"[GoogleAuth][attempt {attempt}] {message}", this);
    private void Warn(string message) => Debug.LogWarning($"[GoogleAuth][attempt {attempt}] {message}", this);
    private IEnumerator Authenticate(string challenge)
    {
        Trace("POST /auth/google/start; requesting a browser sign-in flow.");
        activeRequest = Post("/auth/google/start", new StartRequest { challenge = challenge });
        yield return activeRequest.SendWebRequest();
        var started = ReadResponse("start");
        if (started == null)
        { Failed(requestFailureMessage); yield break; }
        if (string.IsNullOrEmpty(started.state) || !Uri.TryCreate(started.authorizationUrl, UriKind.Absolute, out var browser))
        { Warn("start: HTTP succeeded, but state or authorizationUrl is missing/invalid. Deploy the current backend; response body omitted."); Failed("Google sign-in received an invalid server response. Please retry or use email."); yield break; }
        if (browser.Scheme != Uri.UriSchemeHttps || browser.Authority != new Uri(backendBaseUrl).Authority ||
            browser.AbsolutePath != "/auth/google/authorize" || !string.IsNullOrEmpty(browser.UserInfo))
        {
            Warn($"start: authorization URL rejected before opening the browser. Expected HTTPS origin {Origin(new Uri(backendBaseUrl))} and path /auth/google/authorize; received origin {Origin(browser)}. Check Render REDIRECT_URI; it must use the same hostname. Query/state omitted.");
            Failed("Google sign-in is unavailable. Please use email or try again later."); yield break;
        }
        state = started.state;
        Trace("start: succeeded. Requesting the default browser for /auth/google/authorize; query/state omitted.");
        try { Application.OpenURL(started.authorizationUrl); }
        catch (Exception exception)
        { Warn($"Browser launch threw {exception.GetType().Name}. Check the OS default browser and whether this player platform supports external URLs; exception details omitted."); Failed("Google sign-in could not open your browser. Please use email or try again."); yield break; }
        Trace("Browser-open request sent; Unity does not confirm that a browser window opened. Waiting for completion (up to 5 minutes).");
        double deadline = Time.realtimeSinceStartupAsDouble + 300;
        double nextWaitingLog = Time.realtimeSinceStartupAsDouble + 30;
        while (Time.realtimeSinceStartupAsDouble < deadline)
        {
            activeRequest = Post("/auth/google/poll", new PollRequest { state = state, verifier = verifier });
            yield return activeRequest.SendWebRequest();
            var result = ReadResponse("poll");
            if (result == null) { Failed(requestFailureMessage); yield break; }
            if (result.status == "complete" && !string.IsNullOrEmpty(result.idToken) && !string.IsNullOrEmpty(result.connectionId))
            {
                Trace("poll: Google identity received. Passing the credential to PlayFab; token and profile omitted.");
                IsWaitingForBrowser = false; pollRoutine = null; state = verifier = null;
                userProfile = new GoogleUserProfile { email = result.email, name = result.name, picture = result.picture };
                if (PlayFabManager.Instance == null) { Failed("Sign-in service is unavailable."); yield break; }
                string targetPlayer = linkPlayerId;
                linkPlayerId = null;
                if (targetPlayer != null)
                    PlayFabManager.Instance.LinkGoogleIdentity(result.idToken, result.connectionId, targetPlayer);
                else PlayFabManager.Instance.LoginWithGoogleIdentity(result.idToken, result.connectionId, result.email, result.picture);
                yield break;
            }
            if (result.status != "pending")
            {
                Warn(result.status == "failed"
                    ? "poll: backend reports Google verification failed/cancelled. Check the Google callback error in the browser and OAuth client/redirect configuration; no raw provider message is logged."
                    : "poll: unexpected or incomplete authentication result. Check that the game and backend versions match; response body omitted.");
                Failed("Google sign-in was cancelled or could not complete. Please try again."); yield break;
            }
            if (Time.realtimeSinceStartupAsDouble >= nextWaitingLog)
            {
                Trace("poll: still pending. If no browser opened, check the OS default browser; otherwise finish the Google page. You can cancel and retry.");
                nextWaitingLog = Time.realtimeSinceStartupAsDouble + 30;
            }
            yield return new WaitForSecondsRealtime(2);
        }
        Warn("poll: five-minute sign-in deadline elapsed. Restart sign-in and complete the Google browser page before it expires.");
        Failed("Google sign-in timed out. Please try again.");
    }
    public void CancelSignIn()
    {
        if (IsWaitingForBrowser || activeRequest != null) Trace("Cancelled locally (user action or component disabled); pending request aborted and private handoff cleared.");
        if (pollRoutine != null) StopCoroutine(pollRoutine);
        pollRoutine = null;
        if (activeRequest != null) { activeRequest.Abort(); activeRequest.Dispose(); activeRequest = null; }
        // The server handoff expires after five minutes; clearing the verifier also prevents local reuse.
        state = verifier = null;
        linkPlayerId = null;
        IsWaitingForBrowser = false;
    }
    private void Failed(string message)
    {
        Warn("Sign-in stopped: " + message);
        IsWaitingForBrowser = false; pollRoutine = null; state = verifier = linkPlayerId = null;
        OnSignInFailed?.Invoke(message);
    }
    private void OnDisable() => CancelSignIn();
}
