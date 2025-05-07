using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ShopManager : MonoBehaviour
{
    public TokenService tokenService;
    private TextMeshProUGUI tokenText;

    public static ShopManager Instance;

    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        if (scene.name != "ZDOMAIN" || scene.name == "ZDOMAINMENU")
        {
            if (scene.name == "ZDOMAINMENU")
            {
                tokenText = GameObject.Find("TokenText").GetComponent<TextMeshProUGUI>();

            }
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        GetBalance();
    }

    public void GetBalance()
    {
        tokenService.GetBalance("dorcas", OnBalanceReceived);
    }

    public void TrySpend()
    {
        tokenService.Spend("username123", 10, OnSpendComplete);
    }

    void OnBalanceReceived(int balance)
    {
        Debug.Log("dorcas's Balance:" + balance);
        tokenText.text = balance + " ZT";
    }

    void OnSpendComplete(bool success, int remaining)
    {
        if (success)
            Debug.Log($"Spend successful. Remaining tokens: {remaining}");
        else
            Debug.Log("Spend failed.");
    }
}
