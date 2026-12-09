using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public GameObject skipBtn;
    public Toggle toggleDND;
    public GameObject tutorialCanvas;
    public GameObject missionObjective;
    public GameObject abilityUI, zoomUI;

    public GameObject[] tutorialPanels;
    public int tutorialIndex = 0;

    private const string tutorialKey = "TUTORIAL_KEY";

    public bool isTutorialEnded = false;

    // Start is called before the first frame update
    void Start()
    {
        if (isTutorialEnded || tutorialPanels == null || tutorialIndex < 0 || tutorialIndex >= tutorialPanels.Length) return;
        tutorialPanels[tutorialIndex].gameObject.SetActive(true);
        Debug.Log("Tutorial Index =" + tutorialIndex);

    }

    // Update is called once per frame


    public void Next()
    {
        if (isTutorialEnded || tutorialPanels == null || tutorialIndex < 0 || tutorialIndex >= tutorialPanels.Length) return;
        tutorialPanels[tutorialIndex].gameObject.SetActive(false);
        tutorialIndex++;
        Debug.Log("Tutorial Index =" + tutorialIndex);
        if (tutorialIndex == 6)
        {
            tutorialCanvas.SetActive(false);
            GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerScript>().enabled = true;
            missionObjective.SetActive(true);

            isTutorialEnded = true;
            GameManager gameManager = FindObjectOfType<GameManager>();
            gameManager.topContainer.SetActive(true);
            return;
        }
        else if (tutorialIndex == 4)
        {
            abilityUI.SetActive(true);

        }
        else if (tutorialIndex == 5)
        {
            zoomUI.SetActive(true);

        }
        tutorialPanels[tutorialIndex].gameObject.SetActive(true);


    }

    private void TutorialCount() { }

    public void ToggledDND()
    {

    }

}
