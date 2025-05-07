using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ZCashManager : MonoBehaviour
{
    public TextMeshProUGUI textMeshProUGUI;
    public int cashAmount = 0;

    //Make This ZCashManager a Singleton
    public static ZCashManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        // if scene is not ZDomain, destroy this object
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ZDomain")
        {
            Destroy(gameObject);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        // Load cash amount from PlayerPrefs
        if (PlayerPrefs.HasKey("CashAmount"))
        {
            cashAmount = PlayerPrefs.GetInt("CashAmount");
        }
        UpdateCashText();
    }


    // Update is called once per frame

    public void AddCash(int amount)
    {
        cashAmount += amount;
        UpdateCashText();
    }
    public void RemoveCash(int amount)
    {
        cashAmount -= amount;
        UpdateCashText();
    }
    public void UpdateCashText()
    {
        textMeshProUGUI.text = cashAmount.ToString()+"ZCT";
        //Save cash amount to PlayerPrefs
        PlayerPrefs.SetInt("CashAmount", cashAmount);
        PlayerPrefs.Save();
    }
    public void ResetCash()
    {
        cashAmount = 0;
        UpdateCashText();
    }
    public int GetCash()
    {
        return cashAmount;
    }

}
