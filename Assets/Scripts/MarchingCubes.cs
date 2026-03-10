using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MarchingCubes : MonoBehaviour
{
    // Dimensions of space inside of which we can create terrain, expressed in the number of cubes:
    public int terrainSize = 50;

    // Perlin noise configuration:
    [SerializeField] private bool visualizeNoise;
    private float noiseSampleStep;
    private float maxGeneratedHeight;     // Limit the maximum height of the hills in the randomly generated terrain to avoid drastic transitions in the terrain.

    // Cubes data:
    private float[,,] voxelValues;        // Defines for every voxel whether that voxel is below (voxelVal < thresholdVal) or above (voxelVal > thresholdVal) the terrain surface (mesh surface).
    private float thresholdValue = 0.5f;  // Value used to determine if a voxel is above or below the mesh surface.

    // Interpolation:
    [SerializeField] private bool interpolation = true;    // Whether or not to use interpolation for smoother terrain.
    [SerializeField] private bool smootherTerrain = true;  // Produce better interpolation results by using a larger range of possible voxel values.

    // Mesh data:
    private List<Vector3> vertices = new List<Vector3>();  // Every vertex that will be rendered (vertices are placed only on certain cube edges). 
    private List<int> triangles = new List<int>();         // Every triangle that will be rendered.
    private MeshFilter meshFilter;                         // Used to render mesh.
    private MeshCollider meshCollider;                     // Collider is needed to detect user actions (left or right clicking on the terrain surface).

    // Allow user to create a new terrain:
    [SerializeField] private Button newTerrainButton;

    // Allow user to flatten terrain to desired height:
    [SerializeField] private InputField heightInput;
    [SerializeField] private Button flattenButton;

    // Allow user to change the terrain size:
    [SerializeField] private InputField voxelCntInput;
    [SerializeField] private Button voxelCntButton;



    void Start()
    {
        // Setup UI components.
        flattenButton.onClick.AddListener(FlattenToHeight);
        voxelCntButton.onClick.AddListener(ChangeTerrainSize);
        newTerrainButton.onClick.AddListener(CreateNewTerrain);

        // Get mesh components.
        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();
        transform.tag = "Terrain";

        CreateNewTerrain();
    }
    


    private void CreateNewTerrain()
    {
        GenerateVoxelValues();
        CreateTerrainData();
        CreateTerrainMesh();
    }

    // Assign scalar values to all voxels by sampling Perlin noise:
    private void GenerateVoxelValues()
    {
        // 2  ____  ____  
        //   |    ||    |
        // 1 |____||____|    E.g. 2x2x2 terrain => 3 voxels on each axis. There is always one more voxel than there are cubes.
        //   |    ||    |    That's why we use terrainSize + 1 for the size of the every dimension in the voxelValues array.
        //   |____||____|
        // 0      1      2
        voxelValues = new float[terrainSize + 1, terrainSize + 1, terrainSize + 1];

        // Mathf.PerlinNoise function expects two values representing coordinates from which the noise value is sampled.
        // The closer the sampled values are for neighboring cubes, the smoother the transition is between terrain hills.
        noiseSampleStep = Random.Range(0.05f, 0.1f);

        // Pick a random value for the maximum terrain height of the generated terrain to achieve better randomization.
        maxGeneratedHeight = terrainSize <= 50 ? Random.Range(terrainSize / 6, terrainSize / 2.5f) 
                                               : Random.Range(terrainSize / 12, terrainSize / 8);

        for (int x = 0; x < terrainSize + 1; x++)
        {
            for (int y = 0; y < terrainSize + 1; y++)
            {
                for (int z = 0; z < terrainSize + 1; z++)
                {
                    // Sample noise value.
                    float noiseValue = Mathf.PerlinNoise(x * noiseSampleStep, z * noiseSampleStep);  // Returns a value between [0,1]. Sometimes a value slightly outside of this range.
                    if (noiseValue < 0) noiseValue = -noiseValue;                                    // In case the Perlin noise function returned a slightly negative value, make it positive.

                    // Limit the maximum possible height of generated terrain to a percentage of the space height.
                    float voxelVal = y - noiseValue * maxGeneratedHeight;  // E.g. maxGenH = 25, the transition between negative and positive voxel values in a column can happen no higher than the 25th cube (it will usually be even lower because noiseVal will rarely be equal to 1).

                    // Every voxel with value < thresholdVal is an underground voxel, and every voxel with value > thresholdVal is an above ground voxel, no matter how big/small its value is.
                    // By limiting the set of possible values only to [0,1] range, and using 0.5f as the threshold value, interpolation that is later performed for smoothing will give rougher results.
                    if (!smootherTerrain)
                    {
                        if (voxelVal < 0) voxelVal = 0;
                        else if (voxelVal > 1) voxelVal = 1;
                    }

                    voxelValues[x, y, z] = voxelVal;
                }
            }
        }
    }

    // For each cube, determine its voxel combination and generate its triangles.
    private void CreateTerrainData()
    {
        vertices.Clear();
        triangles.Clear();

        for (int x = 0; x < terrainSize; x++)
        {
            for (int y = 0; y < terrainSize; y++)
            {
                for (int z = 0; z < terrainSize; z++)
                {
                    int voxelCombination = 0;

                    for (int i = 0; i < 8; i++)
                    {
                        Vector3Int corner = new Vector3Int(x, y, z) + CubeData.CORNERS[i];
                        if (voxelValues[corner.x, corner.y, corner.z] > thresholdValue)
                        {
                            voxelCombination |= 1 << i;
                        }
                    }

                    PolygoniseCube(new Vector3Int(x, y, z), voxelCombination);
                }
            }
        }
    }

    // Generate triangles for a cube based on its voxels combination. 
    private void PolygoniseCube(Vector3Int position, int combID)
    {
        // Combinations containing zero triangles.
        if (combID == 0 || combID == 255) return;

        int edgeID = 0;

        // There can be at most five triangles within a cube.
        for (int t = 0; t < 5; t++)
        {
            if (CubeData.TRIANGLES_COMBINATIONS[combID, edgeID] == -1) return;  // No more triangles for this cube combination.

            // Each triangle contains three vertices.
            for (int v = 0; v < 3; v++)
            {
                int curEdge = CubeData.TRIANGLES_COMBINATIONS[combID, edgeID];

                Vector3 v1 = position + CubeData.CORNERS[CubeData.EDGES[curEdge, 0]];
                Vector3 v2 = position + CubeData.CORNERS[CubeData.EDGES[curEdge, 1]];

                Vector3 vertex;

                // Without interpolation:
                if (!interpolation)
                {
                    vertex = (v1 + v2) / 2;
                }
                // With interpolation:
                else
                {
                    float v1Height = voxelValues[(int)v1.x, (int)v1.y, (int)v1.z];
                    float v2Height = voxelValues[(int)v2.x, (int)v2.y, (int)v2.z];

                    float heightDiff = v2Height - v1Height;
                    heightDiff = heightDiff == 0 ? thresholdValue : (thresholdValue - v1Height) / heightDiff;  // If the difference is 0, then the surface passes through the middle of the cube.

                    vertex = v1 + ((v2 - v1) * heightDiff);
                }

                vertices.Add(vertex);
                triangles.Add(vertices.Count - 1);

                edgeID++;
            }
        }
    }

    // Render triangles based on the generated data.
    private void CreateTerrainMesh()
    {
        Mesh mesh = new Mesh();

        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();

        // Find the lowest and the tallest vertex in the generated terrain.
        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;
        foreach (Vector3 v in vertices)
        {
            if (v.y < minHeight) minHeight = v.y;
            if (v.y > maxHeight) maxHeight = v.y;
        }

        // Assign adequate color to each vertex based on its height compared to the lowest and tallest existing vertex in the terrain.
        Color[] vertexColors = new Color[vertices.Count];

        for (int i = 0; i < vertices.Count; i++)
        {
            float yPos = vertices[i].y;
            float mappedHeight = (yPos - minHeight) / (maxHeight - minHeight);  // Map height to range [0,1].

            float hue = Mathf.Lerp(0f, 0.75f, mappedHeight); // mappedHeight = 0 => hue = 0 (red), mappedHeight = 0.5 => hue = 0.375, mappedHeight = 1 => hue = 0.75 (purple).
            Color color = Color.HSVToRGB(hue, 1f, 1f);

            vertexColors[i] = color;
        }

        mesh.colors = vertexColors;
        meshFilter.mesh = mesh;
        meshCollider.sharedMesh = mesh;
    }



    // Create or remove a spherical shape at the given position on the terrain. Param removeTerrain specifies which of the two operations should be performed.
    public void ManipulateTerrain(Vector3 pos, int brushRadius, bool removeTerrain)
    {
        Vector3Int hitVoxel;

        // Get the closest voxel to the provided position (floor to give priority to voxels below the surface instead of those below the surface when removing terrain).
        if (removeTerrain)
            hitVoxel = new Vector3Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), Mathf.FloorToInt(pos.z));
        // Get the closest voxel to the provided position (ceil to give priority to voxels above the surface instead of those below the surface when adding terrain).
        else
            hitVoxel = new Vector3Int(Mathf.CeilToInt(pos.x), Mathf.CeilToInt(pos.y), Mathf.CeilToInt(pos.z));

        // Modify all voxels in the provided radius around the hitVoxel.
        for (int y = -brushRadius; y <= brushRadius; y++)
        {
            for (int z = -brushRadius; z <= brushRadius; z++)
            {
                for (int x = -brushRadius; x <= brushRadius; x++)
                {
                    int vx = hitVoxel.x + x;
                    int vy = hitVoxel.y + y;
                    int vz = hitVoxel.z + z;

                    // Don't try to manipulate voxel at the end of the terrain space (and outside it).
                    if (vy >= terrainSize || vy <= 0 || vx >= terrainSize || vx <= 0 || vz >= terrainSize || vz <= 0)
                        continue;

                    Vector3 curVoxel = new Vector3(vx, vy, vz);
                    float distance = Vector3.Distance(curVoxel, hitVoxel);

                    if (distance > brushRadius)
                        continue;

                    float falloff = 1 - (distance / brushRadius);
                    // falloff *= 0.5f;  // Gives smoother spherical shape, but the manipulation is performed slower.

                    float newVoxelValue;

                    // This produces very smooth additions to our terrain, but slowly. It only makes sense to use this implementation if the terrain is manipulated by holding the mouse button pressed, instead of just clicking. 
                    if (smootherTerrain) newVoxelValue = removeTerrain ? voxelValues[vx, vy, vz] + falloff : voxelValues[vx, vy, vz] - falloff;
                    // This produces a little rougher additions to our terrain.
                    else newVoxelValue = Mathf.Clamp01(removeTerrain ? voxelValues[vx, vy, vz] + falloff : voxelValues[vx, vy, vz] - falloff);

                    voxelValues[vx, vy, vz] = newVoxelValue;
                }
            }
        }
        
        // Update terrain.
        CreateTerrainData();
        CreateTerrainMesh();
    }



    // Update all voxels that are above the desired height to have values larger than the thresholdValue, so that they are considered to be above the terrain surface.
    // NOTE: This function needs to be fixed. It's causing a bug where terrain is added/removed insanely fast after flattening. This is not just due to less mesh, because shrinking terrain size does not cause the same effect. 
    public void FlattenToHeight()
    {
        int maxRow = int.Parse(heightInput.text);
        if (maxRow < 1) return;

        for (int y = maxRow; y < terrainSize + 1; y++)
        {
            for (int x = 0; x < terrainSize + 1; x++)
            {
                for (int z = 0; z < terrainSize + 1; z++)
                {
                    voxelValues[x, y, z] = 1f;
                }
            }
        }

        CreateTerrainData();
        CreateTerrainMesh();
    }



    // Change the amount of cubes that exist in our space (make the are where terrain can be built larger).
    public void ChangeTerrainSize()
    {
        // Get the desired terrain size from the user.
        int newSize = int.Parse(voxelCntInput.text);
        if (newSize < 1) return;

        // Generate values for new voxels (if the terrain was expanded) and keep the same values for already existing voxels. 
        float[,,] newVoxelValues = new float[newSize + 1, newSize + 1, newSize + 1];
        for (int x = 0; x < newSize + 1; x++)
        {
            for (int y = 0; y < newSize + 1; y++)
            {
                for (int z = 0; z < newSize + 1; z++)
                {
                    // If this is not a new voxel, use the existing voxel value.
                    if (x <= terrainSize && y <= terrainSize && z <= terrainSize)
                    {
                        newVoxelValues[x, y, z] = voxelValues[x, y, z];
                    }
                    // Otherwise, generate a voxel value the same way it is done in the GenerateVoxelValues method.
                    else
                    {
                        float noiseValue = Mathf.PerlinNoise(x * noiseSampleStep, z * noiseSampleStep);
                        if (noiseValue < 0) noiseValue = -noiseValue;

                        float voxelValue = y - noiseValue * maxGeneratedHeight;

                        if (!smootherTerrain)
                        {
                            if (voxelValue < 0) voxelValue = 0;
                            else if (voxelValue > 1) voxelValue = 1;
                        }

                        newVoxelValues[x, y, z] = voxelValue;
                    }
                }
            }
        }

        // Recreate mesh.
        terrainSize = newSize;
        voxelValues = newVoxelValues;
        CreateTerrainData();
        CreateTerrainMesh();

        // Update the camera position so that the whole terrain is in view.
        Camera.main.transform.position = new Vector3(terrainSize / 2, terrainSize - terrainSize / 5, -terrainSize / 2);
        Camera.main.transform.rotation = Quaternion.Euler(40, 0, 0);
        // Update camera rotation point to be the center of the new terrain space.
        Camera.main.GetComponent<TerrainRotator>().pointToRotateAround = new Vector3(terrainSize / 2, 0, terrainSize / 2);
    }



    // // Create a 3D matrix of spheres, just to demonstrate where voxels are located in space.
    // void OnDrawGizmosSelected()
    // {
    //     if (!visualizeNoise || !Application.isPlaying) return;

    //     for (int x = 0; x < terrainSize + 1; x++)
    //     {
    //         for (int y = 0; y < terrainSize + 1; y++)
    //         {
    //             for (int z = 0; z < terrainSize + 1; z++)
    //             {
    //                 Gizmos.color = new Color(heights[x, y, z], heights[x, y, z], heights[x, y, z], 1);
    //                 Gizmos.DrawSphere(new Vector3(x, y, z), 0.2f);
    //             }
    //         }
    //     }
    // }
}
