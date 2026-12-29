using UnityEngine;

namespace LtAhmed.Missions
{
    // What the player knows or keeps between missions. Not a reward and not part of the economy.
    public static class StoryFacts
    {
        public const string PrivateCopy = "private-copy";
        static string Key(string fact) => "ColdState.Story." + fact;
        public static bool Knows(string fact) => PlayerPrefs.GetInt(Key(fact), 0) == 1;
        public static void Record(string fact) { if (Knows(fact)) return; PlayerPrefs.SetInt(Key(fact), 1); PlayerPrefs.Save(); }
        public static void Forget(string fact) { PlayerPrefs.DeleteKey(Key(fact)); PlayerPrefs.Save(); }
    }
}
