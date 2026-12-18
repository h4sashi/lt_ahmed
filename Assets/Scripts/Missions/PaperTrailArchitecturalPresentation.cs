using UnityEngine;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Scene opt-in. Changes renderer state only; physics, navigation and gameplay authority stay active.
    [DefaultExecutionOrder(60)]
    public sealed class PaperTrailArchitecturalPresentation : MonoBehaviour
    {
        public PlayableDirector opening;
        public PlayableDirector closing;
        public MissionCinematicController arrival;
        public Renderer[] enclosedVisuals = System.Array.Empty<Renderer>();
        public Renderer[] gameplayIndicators = System.Array.Empty<Renderer>();
        public bool[] gameplayIndicatorDefaults = System.Array.Empty<bool>();
        public bool IsEnclosed { get; private set; }
        bool[] indicatorState;
        void OnEnable()
        {
            indicatorState=new bool[gameplayIndicators.Length];
            for(int i=0;i<indicatorState.Length;i++)if(gameplayIndicators[i]!=null)indicatorState[i]=gameplayIndicatorDefaults.Length==gameplayIndicators.Length?gameplayIndicatorDefaults[i]:gameplayIndicators[i].enabled;
            if(opening!=null){opening.played+=OpeningPlayed;opening.stopped+=OpeningStopped;}
            if(closing!=null){closing.played+=ClosingPlayed;closing.stopped+=ClosingStopped;}
            SetEnclosed(arrival!=null&&arrival.IsBlockingGameplay);
        }
        void OpeningPlayed(PlayableDirector source){SetEnclosed(true);}
        void OpeningStopped(PlayableDirector source){SetEnclosed(false);}
        void ClosingPlayed(PlayableDirector source){SetEnclosed(true);}
        void ClosingStopped(PlayableDirector source){SetEnclosed(false);}
        // Timeline Signal at the elevated-camera handoff; independent of frame polling and time scale.
        public void RevealGameplay(){SetEnclosed(false);}
        public void SetEnclosed(bool value)
        {
            IsEnclosed=value;
            foreach(var renderer in enclosedVisuals)if(renderer!=null)renderer.enabled=value;
            for(int i=0;i<gameplayIndicators.Length;i++)if(gameplayIndicators[i]!=null)gameplayIndicators[i].enabled=!value&&(indicatorState!=null?indicatorState[i]:(gameplayIndicatorDefaults.Length==gameplayIndicators.Length?gameplayIndicatorDefaults[i]:true));
        }
        void OnDisable()
        {
            if(opening!=null){opening.played-=OpeningPlayed;opening.stopped-=OpeningStopped;}
            if(closing!=null){closing.played-=ClosingPlayed;closing.stopped-=ClosingStopped;}
            SetEnclosed(false);
        }
    }
}
