using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ZCashManager : MonoBehaviour
{
    public TextMeshProUGUI textMeshProUGUI;
    public int cashAmount = 0;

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
        textMeshProUGUI.text = cashAmount.ToString() + "ZT";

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