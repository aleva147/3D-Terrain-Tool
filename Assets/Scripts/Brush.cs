using TMPro;
using UnityEngine;

public class Brush : MonoBehaviour
{
    [SerializeField] private int brushRadius = 4;
    [SerializeField] private TextMeshProUGUI brushSizeTxt;

    private bool addTerrain = false;
    private bool eraseTerrain = false;
    private RaycastHit hitPoint;



    void Start()
    {
        brushSizeTxt.text = "BRUSH SIZE: " + brushRadius.ToString();
    }

    void Update()
    {
        // Change brush size.
        if (Input.GetKeyDown(KeyCode.KeypadPlus))
        {
            brushRadius++;
            brushSizeTxt.text = "BRUSH SIZE: " + brushRadius.ToString(); 
            // Debug.Log("New brush size: " + brushRadius);
        }
        if (Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            brushRadius--;
            brushSizeTxt.text = "BRUSH SIZE: " + brushRadius.ToString();
        }


        // Add spherical terrain while the user holds down left click (only if the mouse is on terrain surface).
        if (Input.GetMouseButton(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit) && hit.transform.CompareTag("Terrain"))
            {
                addTerrain = true;
                eraseTerrain = false;
                hitPoint = hit;
            }
        }
        // Remove spherical terrain while the user holds down right click (only if the mouse is on terrain surface).
        if (Input.GetMouseButton(1))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit) && hit.transform.CompareTag("Terrain"))
            {
                eraseTerrain = true;
                addTerrain = false;
                hitPoint = hit;
            }
        }
    }
    void FixedUpdate()
    {
        if (addTerrain)
        {
            hitPoint.transform.GetComponent<MarchingCubes>().ManipulateTerrain(hitPoint.point, brushRadius, false);
            addTerrain = false;
        }
        else if (eraseTerrain)
        {
            eraseTerrain = false;
            hitPoint.transform.GetComponent<MarchingCubes>().ManipulateTerrain(hitPoint.point, brushRadius, true);
        }
    }
}