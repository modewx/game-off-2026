using System;
using UnityEngine;

public enum EffectType
{
    None,
    Fire
}

[Serializable]
public struct EffectData
{
    public string id;
    public EffectType type;
    public float minDuration;
    public float maxDuration;
    public float timeAccumulationPerSecond;
}

// [Serializable]
// public struct EffectData
// {
    
// }

public class Effect : MonoBehaviour
{
    [SerializeField] EffectData effectSettings;

    public void Awake()
    {

    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void OnTriggerEnter(Collider collision)
    {
        if (transform.IsChildOf(collision.transform)) return; // a fire the player carries isn't one they stepped in
        effectSettings.id = this.gameObject.name;
        var effectApplier = collision.gameObject.GetComponentInChildren<EffectApplier>();
        // effect.ApplyEffectStart(new )
        effectApplier?.ApplyEffectStart(effectSettings);
        // Debug.Log($"------- Collided with {collision.gameObject.name}");
    }

    void OnTriggerExit(Collider collision)
    {
        if (transform.IsChildOf(collision.transform)) return;
        effectSettings.id = this.gameObject.name;
        var effectApplier = collision.gameObject.GetComponentInChildren<EffectApplier>();
        // effect.ApplyEffectStart(new )
        effectApplier?.ApplyEffectExit(effectSettings);

    }
}
