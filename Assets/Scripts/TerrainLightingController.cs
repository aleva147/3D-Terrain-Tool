using UnityEngine;

public class TerrainLightingController : MonoBehaviour
{
    [SerializeField] private Material terrainMaterial;
    [SerializeField] private Color lightColor = Color.white;
    [SerializeField] private Vector3 lightDirection = new Vector3(0, -1, 0);

    void Update()
    {
        // Pass parameters to shader.
        terrainMaterial.SetColor("_LightColor", lightColor);
        terrainMaterial.SetVector("_LightDirection", lightDirection);
    }
}
