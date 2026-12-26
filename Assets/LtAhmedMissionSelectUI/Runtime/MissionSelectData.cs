using System;
using UnityEngine;
namespace LtAhmed.MissionSelectUI {
 public enum MissionAccess { Unknown, Locked, Available, Completed }
 [Serializable] public sealed class MissionSelectData {
  public string id, title, objective;
  [Tooltip("One line about the reward, or what unlocks the mission.")] public string reward;
  public int levelNumber;
  public Sprite thumbnail;
  public MissionAccess access;
 }
}
