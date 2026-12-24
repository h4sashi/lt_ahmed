using UnityEngine;

// The time the viewer sees pass, unaffected by slow motion. Normally that is real time. While the
// Unity Recorder runs, every frame counts as one frame of video however long it takes to render,
// and sound is captured to match, so takedowns must follow the same clock.
public static class TakedownClock
{
    public static bool IsRecording => Time.captureDeltaTime > 0f;
    public static float DeltaTime => IsRecording ? Time.captureDeltaTime : Time.unscaledDeltaTime;
}
