using UnityEngine;

public enum OccludingType
{
    Occludable = 0,
    AlwaysVisible = 1
}

public class TaggedObject : MonoBehaviour
{
    [SerializeField]
    public OccludingType occludingType;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}
