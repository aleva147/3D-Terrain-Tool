using UnityEngine;

public class TerrainRotator : MonoBehaviour
{
    private Camera cam;
    [SerializeField] private GameObject terrain;

    // Zoom variables:
    [Header("Zoom variables")]
    [SerializeField] private float zoomSpeed = 20f;
    [SerializeField] private float minDistance = 5f;
    [SerializeField] private float maxDistance = 50f;

    // Rotation variables:
    [Header("Rotation variables")]
    [SerializeField] private float rotationSpeed = 75f;
    public Vector3 pointToRotateAround;



    void Start()
    {
        cam = Camera.main;
        int terrainSize = terrain.GetComponent<MarchingCubes>().terrainSize;

        // Initialize camera position and rotation, as well as the anchor point around which the camera will rotate, based on the terrain size.
        transform.SetPositionAndRotation(new Vector3(terrainSize / 2, terrainSize - terrainSize / 5, -terrainSize / 2), Quaternion.Euler(40, 0, 0));
        pointToRotateAround = new Vector3(terrainSize / 2, 0, terrainSize / 2);
    }

    void Update()
    {
        // Zooming:
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            // Get the world coordinates of the zooming point.
            Vector3 mouseScreenPos = Input.mousePosition;
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, cam.nearClipPlane + 10f));

            // Calculate new camera position
            Vector3 dir = -(mouseWorldPos - cam.transform.position).normalized;
            float distance = Vector3.Distance(cam.transform.position, mouseWorldPos);
            float targetDistance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);
            cam.transform.position = Vector3.Lerp(cam.transform.position, cam.transform.position + dir * (targetDistance - distance), Time.deltaTime * zoomSpeed);
        }

        // Rotating terrain.
        if (Input.GetKey(KeyCode.LeftArrow))
            transform.RotateAround(pointToRotateAround, Vector3.up, rotationSpeed * Time.deltaTime);
        if (Input.GetKey(KeyCode.RightArrow))
            transform.RotateAround(pointToRotateAround, Vector3.up, -rotationSpeed * Time.deltaTime);
        if (Input.GetKey(KeyCode.UpArrow))
            transform.RotateAround(pointToRotateAround, transform.right, rotationSpeed * Time.deltaTime);
        if (Input.GetKey(KeyCode.DownArrow))
            transform.RotateAround(pointToRotateAround, transform.right, -rotationSpeed * Time.deltaTime);
    }
}
