using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class ClockFace : MonoBehaviour, IMaterialModifier
{
    public Material Source => GetComponent<Image>().material;
    public Material Rendered { get; private set; }

    void OnEnable() => GetComponent<Image>().SetMaterialDirty();

    void OnDisable()
    {
        if (Rendered != null)
        {
            if (Application.isPlaying) Destroy(Rendered);
            else DestroyImmediate(Rendered);
        }
        Rendered = null;
        GetComponent<Image>().SetMaterialDirty();
    }

    public Material GetModifiedMaterial(Material baseMaterial)
    {
        if (!isActiveAndEnabled || baseMaterial == null) return baseMaterial;
        if (Rendered == null || Rendered.shader != baseMaterial.shader)
            Rendered = new Material(baseMaterial) { hideFlags = HideFlags.HideAndDontSave };
        return Rendered;
    }
}
