#if UNITY_EDITOR
using System;
using UnityEngine;

// Run integration checks in a player frame, where Screen reports the game display
// rather than whichever Editor window happened to repaint most recently.
public sealed class ControlLayoutValidationDriver : MonoBehaviour
{
    public Action run;
    void Update() => run?.Invoke();
}
#endif
