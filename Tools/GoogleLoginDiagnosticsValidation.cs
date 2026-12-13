using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using PlayFab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;

// Exercises the real UnityWebRequest/error path against a local HTTP fixture.
// Never opens a browser or contacts Google, Render, or PlayFab.
[InitializeOnLoad]
public static class GoogleLoginDiagnosticsValidation
{
    static readonly List<string> report = new List<string>();
    static readonly List<string> logs = new List<string>();
    static GoogleLogin google;
    static TcpListener listener;
    static Task responder;
    static IEnumerator flow;
    static int index;
    static double deadline;
    static string uiError;
    const string Marker = "PRIVATE-CREDENTIAL-MARKER";
    static readonly (int code, string body, string expected)[] cases = {
        (503, "{\"message\":\"" + Marker + "\"}", "HTTP=503"),
        (404, "{\"message\":\"" + Marker + "\"}", "authentication route is missing"),
        (200, "<html>" + Marker + "</html>", "not a valid authentication JSON object"),
        (200, "{\"message\":\"" + Marker + "\"}", "state or authorizationUrl is missing/invalid"),
        (200, "{\"state\":\"" + Marker + "\",\"authorizationUrl\":\"https://wrong.example/auth/google/authorize?state=" + Marker + "\"}", "authorization URL rejected")
    };
    static GoogleLoginDiagnosticsValidation() { EditorApplication.update += Tick; }
    static void Check(bool value, string text) { if (!value) throw new Exception(text); report.Add("PASS: " + text); }
    static FieldInfo Field(string name) => typeof(GoogleLogin).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    static MethodInfo Method(string name) => typeof(GoogleLogin).GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
    static void Capture(string message, string stack, LogType type) { if (message.StartsWith("[GoogleAuth]")) logs.Add(message); }

    public static void Run()
    {
        try {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            google = new GameObject("Google diagnostics fixture").AddComponent<GoogleLogin>();
            google.OnSignInFailed += message => uiError = message;
            Application.logMessageReceived += Capture;
            ValidateHelp();
            Begin();
        } catch (Exception error) { Fail(error); }
    }
    static void ValidateHelp()
    {
        foreach (var test in new[] {
            ("Cannot resolve host " + Marker, "DNS lookup failed"),
            ("Request timed out " + Marker, "Request timed out"),
            ("SSL certificate invalid " + Marker, "TLS/certificate failure")
        }) {
            string help = (string)Method("RequestHelp").Invoke(null, new object[] { UnityWebRequest.Result.ConnectionError, 0L, test.Item1, "start" });
            Check(help.Contains(test.Item2) && !help.Contains(Marker), "Native error is classified without echoing sensitive text: " + test.Item2);
        }
        var logError = typeof(PlayFabManager).GetMethod("LogGoogleAuthenticationError", BindingFlags.Static | BindingFlags.NonPublic);
        logError.Invoke(null, new object[] { "LoginWithOpenIdConnect", new PlayFabError {
            HttpCode = 400, Error = PlayFabErrorCode.MisconfiguredIdentityProvider, ErrorMessage = Marker,
            ErrorDetails = new Dictionary<string, List<string>> { { "IdToken", new List<string> { Marker } } }
        }});
        string output = string.Join("\n", logs);
        Check(output.Contains("HTTP=400") && output.Contains("MisconfiguredIdentityProvider") && output.Contains("google-cold-state"),
            "PlayFab diagnostics include HTTP status, SDK error code, and configuration guidance");
        Check(!output.Contains(Marker), "PlayFab provider messages and credential details are never logged");
    }
    static void Begin()
    {
        if (index == cases.Length) { Finish(0); return; }
        logs.Clear(); uiError = null;
        var test = cases[index];
        listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        responder = Task.Run(async () => {
            using (var client = await listener.AcceptTcpClientAsync())
            using (var stream = client.GetStream()) {
                var buffer = new byte[8192];
                var received = new StringBuilder();
                while (true) {
                    int count = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (count == 0) throw new IOException("Request ended before its body");
                    received.Append(Encoding.UTF8.GetString(buffer, 0, count));
                    string text = received.ToString();
                    int end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                    if (end < 0) continue;
                    int length = 0;
                    foreach (string line in text.Substring(0, end).Split(new[] { "\r\n" }, StringSplitOptions.None))
                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) length = int.Parse(line.Substring(15).Trim());
                    if (Encoding.UTF8.GetByteCount(text.Substring(end + 4)) >= length) break;
                }
                byte[] body = Encoding.UTF8.GetBytes(test.body);
                byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 {test.code} Fixture\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(header, 0, header.Length);
                await stream.WriteAsync(body, 0, body.Length);
            }
        });
        // Invoke the request coroutine directly to exercise responses over loopback HTTP.
        // LoginWithGoogle still requires HTTPS for every real sign-in.
        Field("backendBaseUrl").SetValue(google, "http://127.0.0.1:" + port);
        Field("verifier").SetValue(google, Marker);
        Field("<IsWaitingForBrowser>k__BackingField").SetValue(google, true);
        flow = (IEnumerator)Method("Authenticate").Invoke(google, new object[] { "fixture-challenge" });
        deadline = EditorApplication.timeSinceStartup + 15;
        Check(flow.MoveNext(), "Authentication sends a real UnityWebRequest for fixture " + index);
    }
    static void Tick()
    {
        if (flow == null) return;
        try {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Local request fixture timed out");
            if (responder.IsFaulted) throw responder.Exception;
            if (flow.Current is UnityWebRequestAsyncOperation request && !request.isDone) return;
            if (flow.MoveNext()) throw new Exception("Failure response unexpectedly advanced toward browser/polling");
            flow = null;
            string output = string.Join("\n", logs);
            Check(output.Contains(cases[index].expected), "Unity logs the actionable failure: " + cases[index].expected);
            Check(!output.Contains(Marker) && !(uiError ?? "").Contains(Marker), "Response credentials/state are absent from Console and UI for fixture " + index);
            Check(!string.IsNullOrEmpty(uiError) && !google.IsWaitingForBrowser && Field("verifier").GetValue(google) == null && Field("activeRequest").GetValue(google) == null,
                "Failure restores login state and disposes the request for fixture " + index);
            Check(!output.Contains("Browser-open request sent"), "Rejected response never requests a browser for fixture " + index);
            listener.Stop(); listener = null;
            index++; Begin();
        } catch (Exception error) { Fail(error); }
    }
    static void Fail(Exception error) { report.Add("FAIL: " + error.GetType().Name + ": " + error.Message); Finish(1); }
    static void Finish(int code)
    {
        flow = null;
        listener?.Stop();
        Application.logMessageReceived -= Capture;
        File.WriteAllLines("/private/tmp/cold-state-google-diagnostics-validation.txt", report);
        Debug.Log("GOOGLE DIAGNOSTICS VALIDATION " + (code == 0 ? "PASSED" : "FAILED") + ": " + report.Count + " checks");
        EditorApplication.Exit(code);
    }
}
