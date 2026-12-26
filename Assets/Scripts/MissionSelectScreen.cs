using System.Collections.Generic;
using LtAhmed.Progression;
using LtAhmed.MissionSelectUI;
using UnityEngine;

// Binds the existing horizontal carousel to stable catalog identities and saved state.
public sealed class MissionSelectScreen : MonoBehaviour
{
    public const string Resource = "LtAhmedMissionSelect";
    public MissionSelectController Controller => GetComponent<MissionSelectController>();
    NewMenuManager menu;
    CampaignProgression subscribed;

    void Awake()
    {
        Controller.BackRequested += Back;
        Controller.DeployRequested += Deploy;
    }

    public void Show(NewMenuManager owner)
    {
        menu = owner;
        gameObject.SetActive(true);
        if (subscribed != null) subscribed.Changed -= Refresh;
        subscribed = CampaignProgressionManager.Current;
        subscribed.Changed += Refresh;
        Controller.ResetNavigation();
        Controller.reducedMotion = owner.ReducedMotion;
        Refresh();
    }

    void Update()
    {
        if (menu != null && subscribed != CampaignProgressionManager.Current) Show(menu);
    }

    void Refresh()
    {
        var view = Controller;
        view.SetBalance(CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : PlayerPrefs.GetInt("PlayerCurrency", 3000));
        view.SetOnline(true); // Campaign launches work offline.
        var cards = new List<MissionSelectData>();
        var service = CampaignProgressionManager.Current;
        if (CampaignProgressionManager.Catalog != null)
        foreach (var mission in service.ReleaseMissions)
        {
            var state = service.GetMissionState(mission.missionId);
            bool available = service.CanLaunch(mission.missionId);
            cards.Add(new MissionSelectData {
                id = mission.missionId, levelNumber = mission.campaignOrder,
                title = mission.displayName, objective = mission.description,
                reward = !available ? "Finish mission " + (cards.Count > 0 ? cards[cards.Count - 1].levelNumber : 1) + " first" : state == MissionState.Completed ? "Replay, 15 XP" : "First clear, " + mission.campaignOrder * 50 + " XP",
                thumbnail = mission.Thumbnail,
                access = available ? state == MissionState.Completed ? MissionAccess.Completed : MissionAccess.Available : MissionAccess.Locked
            });
        }
        view.SetMissions(cards, service.GetContinueMission()?.missionId);
        if (!service.Ready) view.NavigationFailed("Your saved progress could not be read. Close the game and open it again.");
    }

    public void Hide() => gameObject.SetActive(false);
    void Back() => menu.OnAction("Back");
    void Deploy(string id)
    {
        var mission = CampaignProgressionManager.Catalog?.Find(id);
        if (menu == null || menu.IsDeparting || menu.IsTransitioning || menu.CurrentPage != "Missions" || mission == null || !CampaignProgressionManager.Current.CanLaunch(id))
        {
            Controller.NavigationFailed("This mission is locked.");
            return;
        }
        menu.DeploySelectedMission(mission.SceneName);
    }
    void OnDisable()
    {
        if (subscribed != null) subscribed.Changed -= Refresh;
        subscribed = null;
    }
    void OnDestroy()
    {
        if (subscribed != null) subscribed.Changed -= Refresh;
        Controller.BackRequested -= Back;
        Controller.DeployRequested -= Deploy;
    }
}
