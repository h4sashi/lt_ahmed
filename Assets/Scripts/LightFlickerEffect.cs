using UnityEngine;

[RequireComponent(typeof(Light))]
public sealed class LightFlickerEffect : MonoBehaviour
{
    [Range(0f, .25f)] public float variation = .08f;
    [Min(.1f)] public float speed = 5f;
    Light source;
    float baseline, phase;
    void OnEnable(){source=GetComponent<Light>();baseline=source.intensity;phase=transform.position.x+transform.position.z;}
    void Update(){source.intensity=baseline*(1f+variation*(Mathf.PerlinNoise(phase,Time.time*speed)*2f-1f));}
    void OnDisable(){if(source!=null)source.intensity=baseline;}
}
