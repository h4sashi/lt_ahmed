using System;
using System.Collections.Generic;
using UnityEngine;

// Hide actor UI without disabling its objects, AI, or health updates.
public sealed class TakedownUI : IDisposable
{
    readonly Dictionary<Canvas, bool> canvases = new Dictionary<Canvas, bool>();
    readonly HashSet<NPCController> guards = new HashSet<NPCController>();
    readonly PlayerScript player;

    public TakedownUI(PlayerScript owner)
    {
        player = owner;
        HideCanvases(player.gameObject);
        Refresh();
    }

    public void Refresh()
    {
        // Include guards spawned during the animation, and inactive reaction bubbles.
        foreach (var guard in NPCController.allNPCs)
            if (guard != null && guard.gameObject.scene == player.gameObject.scene && guards.Add(guard))
                HideCanvases(guard.gameObject);
    }

    void HideCanvases(GameObject actor)
    {
        foreach (var canvas in actor.GetComponentsInChildren<Canvas>(true))
        {
            if (canvases.ContainsKey(canvas)) continue;
            canvases.Add(canvas, canvas.enabled);
            canvas.enabled = false;
        }
    }

    public void Dispose()
    {
        foreach (var entry in canvases)
            if (entry.Key != null) entry.Key.enabled = entry.Value;
        canvases.Clear();
        guards.Clear();
    }
}
