using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.Events;

public class DialogueManager : MonoBehaviour
{
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;
    private Queue<string> sentences;

    public float typingSpeed = 50f;

    public UnityEvent dialogueOnEnd;


    // Start is called before the first frame update
    void Start()
    {
        sentences = new Queue<string>();
    }

    public void StartDialogue(Dialogue dialogue)
    {
        if (!GameManager.CanProgressInScene(gameObject.scene, true)) return;
        nameText.text = dialogue.name;

        sentences.Clear();

        foreach (string sentence in dialogue.sentences)
        {
            sentences.Enqueue(sentence.ToUpper());
        }

        DisplayNextSentence();
    }

    public void DisplayNextSentence()
    {
        if (!GameManager.CanProgressInScene(gameObject.scene, true)) return;
        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        string sentence = sentences.Dequeue();
        StopAllCoroutines();
        StartCoroutine(TypeSentence(sentence));
    }

    IEnumerator TypeSentence(string sentence)
    {
        dialogueText.text ="";
        float interval = 1f / typingSpeed;
        foreach (char letter in sentence.ToCharArray())
        {
            dialogueText.text += letter;
            yield return new WaitForSeconds(interval);
        }
    }

    private void EndDialogue()
    {
        Debug.Log("End of convo");
        dialogueOnEnd?.Invoke();
    }
}
