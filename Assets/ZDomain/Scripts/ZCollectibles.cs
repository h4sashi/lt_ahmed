using UnityEngine;

public class ZCollectibles : MonoBehaviour
{
    [Header("Cash Value")]
    public int cashAmount = 25;

    [Header("Idle Animation")]
    public float rotationSpeed = 100f;
    public float bobDistance = 2f;
    public float bobSpeed = 2f;

    [Header("Homing Settings")]
    public float homingSpeed = 5f;         // how fast it flies to the player
    public float collectDistance = 0.5f;   // when to actually collect
    public GameObject floatingText;
    private Vector3 startPosition;
    private bool isHoming = false;
    public Transform homingTarget;

    public GameObject cashAura;


    void Start()
    {
        startPosition = transform.position;
        homingTarget = GameObject.FindGameObjectWithTag("PlayerHead").transform;
    }

    void Update()
    {
        if (!isHoming)
        {
            // idle rotate & bob
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
            float y = Mathf.PingPong(Time.time * bobSpeed, bobDistance) - (bobDistance / 2f);
            transform.position = startPosition + Vector3.up * y;
            cashAura.SetActive(false);
        }
        else
        {
            // move towards player
            transform.position = Vector3.MoveTowards(transform.position,
                                                     homingTarget.position,
                                                     homingSpeed * Time.deltaTime);

            cashAura.SetActive(true);

            // if close enough, “collect” it
            if (Vector3.Distance(transform.position, homingTarget.position) < collectDistance)
            {
                Collect();
            }
        }
    }

    /// <summary>
    /// Called by ZDetector when the collectible should start moving to the player.
    /// </summary>
    public void StartHoming(Transform player)
    {
        homingTarget = player;
        isHoming = true;
        // Optional: disable physics/colliders here so it doesn’t get stuck
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = false;
    }

    private void Collect()
    {
        ZCashManager cashManager = FindObjectOfType<ZCashManager>();
        cashManager.AddCash(4);
        var go = Instantiate(floatingText, transform.position, Quaternion.identity);
        go.GetComponent<TextMesh>().text = "+" + 4;

        Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Collect();
        }
    }

}




























// using UnityEngine;

// public class ZCollectibles : MonoBehaviour
// {
//     [Header("Cash Value")]
//     public int cashAmount = 25;

//     [Header("Idle Animation")]
//     public float rotationSpeed = 100f;
//     public float bobDistance = 2f;
//     public float bobSpeed = 2f;

//     private Vector3 startPosition;

//     void Start()
//     {
//         startPosition = transform.position;
//     }

//     void Update()
//     {
//         // idle rotate & bob
//         transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
//         float y = Mathf.PingPong(Time.time * bobSpeed, bobDistance) - (bobDistance / 2f);
//         transform.position = startPosition + Vector3.up * y;
//     }
// }
