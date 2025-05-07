using UnityEngine;

public class SolanaService : MonoBehaviour
{
    [Header("Solana Settings")]
    [Tooltip("RPC_ENDPOINT")]
    public string rpcEndpoint = "https://api.devnet.solana.com";

    [Tooltip("MERCHANT_PUBLIC_KEY")]
    public string merchantPublicKey = "FScsYChomLrKYsMrpsi1RZJXtnqQKnVqywFJZAxCyc2G";

    // TODO: Use these when building/signing transactions…
}
