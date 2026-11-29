using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class SpritesCastShadows : MonoBehaviour
{
    public ShadowCastingMode castShadows = ShadowCastingMode.On;
    public bool receiveShadows = true;

    public void OnEnable() => Apply();

    public void Oalidate() => Apply();

    private void Apply()
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.shadowCastingMode = castShadows;
            sr.receiveShadows = receiveShadows;
        }
    }
}
