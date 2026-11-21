using UnityEngine;
using UnityEngine.InputSystem;

public class FastForwardInput : MonoBehaviour
{
    [SerializeField] float fastScale = 4f;

    public void OnFastForward(InputValue value)
    {
        // Debug.Log("-------- FastFORWARD");
        AdvancingClock.Instance.SetTimeScale(value.isPressed ? fastScale : 1f);
    }
}