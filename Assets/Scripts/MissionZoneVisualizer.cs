using UnityEngine;

public class MissionZoneVisualizer : MonoBehaviour
{
    public Transform zoneSphere; // Drag your 'MissionZoneSphere' here

    public void ShowZone(Vector3 centerPosition, float radius)
    {
        if (zoneSphere == null) return;

        zoneSphere.gameObject.SetActive(true);

        // 1. Move to the exact 3D center (including height)
        zoneSphere.position = centerPosition;

        // 2. Scale it to match the radius
        // Unity Sphere is 1 unit diameter by default. 
        // To get Radius R, we need Diameter 2*R.
        float diameter = radius * 2f;
        zoneSphere.localScale = new Vector3(diameter, diameter, diameter);
    }

    public void HideZone()
    {
        if (zoneSphere != null) zoneSphere.gameObject.SetActive(false);
    }
}