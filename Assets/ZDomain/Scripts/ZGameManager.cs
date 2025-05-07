using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Gley.Jumpy;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ZGameManager : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        // PlayerPrefs.DeleteAll();
        Time.timeScale = 1;
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void Back()
    {
        SceneManager.LoadScene("Game_Menu");
    }

    public void Play()
    {
        SceneManager.LoadScene("ZDomain");
    }
}
