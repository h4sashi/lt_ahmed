using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class ZDomainManager : MonoBehaviour
{
    // Start is called before the first frame update

    public void ZMainMenu()
    {
        SceneManager.LoadScene("ZDOMAINMENU");
    }

    public void ZRestart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }


}
