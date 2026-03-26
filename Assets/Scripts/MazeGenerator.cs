using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

public class MazeGenerator : MonoBehaviour
{
    [Header("Dimensiones del laberinto")]
    public int width = 8;               // Número de celdas en X
    public int height = 8;              // Número de celdas en Z
    public float cellSize = 2.5f;       // Tamaño de cada celda en unidades Unity

    [Header("Prefabs")]
    public GameObject wallPrefab;       // Cubo para paredes (escala dinámica)
    public GameObject floorPrefab;      // Plano para el suelo de cada celda
    public GameObject entranceMarker;   // Opcional: marcador visual de entrada
    public GameObject exitMarker;       // Opcional: marcador visual de salida

    [Header("NavMesh")]
    public NavMeshSurface navMeshSurface;  // NavMeshSurface SOLO para el laberinto

    [Header("Debug")]
    public bool showDebugGizmos = true;

    // Datos internos del laberinto
    private bool[,] visited;
    // horizontalWalls[x,z]: pared entre celda(x,z) y celda(x,z+1) [muro Norte de (x,z)]
    private bool[,] horizontalWalls;
    // verticalWalls[x,z]: pared entre celda(x,z) y celda(x+1,z) [muro Este de (x,z)]
    private bool[,] verticalWalls;

    private List<GameObject> spawnedObjects = new List<GameObject>();

    // Coordenada de entrada y salida (en celdas)
    private Vector2Int entranceCell;
    private Vector2Int exitCell;

    // Para que EnemyPatrol pueda usar los waypoints del laberinto
    [HideInInspector] public List<Vector3> mazeWaypoints = new List<Vector3>();

    // ─────────────────────────────────────────────────────────
    //  API PÚBLICA
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Genera el laberinto y bake el NavMesh dinámicamente.
    /// Llamado desde SpawnTrigger cuando el jugador pasa la zona de paredes.
    /// </summary>
    public void GenerateMaze()
    {
        ClearMaze();
        InitializeWalls();
        CarvePassages(0, 0);
        OpenEntranceAndExit();
        SpawnGeometry();
        StartCoroutine(BakeNavMeshDelayed());
    }

    // ─────────────────────────────────────────────────────────
    //  INICIALIZACIÓN
    // ─────────────────────────────────────────────────────────

    private void InitializeWalls()
    {
        visited = new bool[width, height];
        // +1 porque contamos los muros en los bordes exteriores
        horizontalWalls = new bool[width, height + 1];
        verticalWalls = new bool[width + 1, height];

        // Todos los muros presentes inicialmente
        for (int x = 0; x < width; x++)
            for (int z = 0; z <= height; z++)
                horizontalWalls[x, z] = true;

        for (int x = 0; x <= width; x++)
            for (int z = 0; z < height; z++)
                verticalWalls[x, z] = true;
    }

    // ─────────────────────────────────────────────────────────
    //  ALGORITMO: RECURSIVE BACKTRACKER
    // ─────────────────────────────────────────────────────────

    // Direcciones: 0=Norte(+Z), 1=Este(+X), 2=Sur(-Z), 3=Oeste(-X)
    private static readonly int[] DX = { 0, 1, 0, -1 };
    private static readonly int[] DZ = { 1, 0, -1, 0 };

    private void CarvePassages(int cx, int cz)
    {
        visited[cx, cz] = true;

        // Mezclar direcciones aleatoriamente (Fisher-Yates)
        int[] dirs = { 0, 1, 2, 3 };
        for (int i = 3; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (dirs[i], dirs[j]) = (dirs[j], dirs[i]);
        }

        foreach (int dir in dirs)
        {
            int nx = cx + DX[dir];
            int nz = cz + DZ[dir];

            if (nx < 0 || nx >= width || nz < 0 || nz >= height) continue;
            if (visited[nx, nz]) continue;

            // Eliminar el muro entre (cx,cz) y (nx,nz)
            RemoveWall(cx, cz, dir);
            CarvePassages(nx, nz);
        }
    }

    private void RemoveWall(int x, int z, int direction)
    {
        switch (direction)
        {
            case 0: horizontalWalls[x, z + 1] = false; break;  // Norte
            case 1: verticalWalls[x + 1, z] = false; break;  // Este
            case 2: horizontalWalls[x, z] = false; break;  // Sur
            case 3: verticalWalls[x, z] = false; break;  // Oeste
        }
    }

    // ─────────────────────────────────────────────────────────
    //  ENTRADA Y SALIDA
    // ─────────────────────────────────────────────────────────

    private void OpenEntranceAndExit()
    {
        // Entrada: pared sur de la celda inferior central
        entranceCell = new Vector2Int(width / 2, 0);
        horizontalWalls[entranceCell.x, 0] = false;  // Quitar muro sur

        // Salida: pared norte de la celda superior central
        exitCell = new Vector2Int(width / 2, height - 1);
        horizontalWalls[exitCell.x, height] = false;  // Quitar muro norte
    }

    // ─────────────────────────────────────────────────────────
    //  GENERACIÓN DE GEOMETRÍA
    // ─────────────────────────────────────────────────────────

    private void SpawnGeometry()
    {
        float wallH = 2.5f;          // Altura de las paredes
        float wallT = 0.2f;          // Grosor de las paredes
        Vector3 origin = transform.position;
        mazeWaypoints.Clear();

        // ── Suelo de cada celda ──
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 center = origin + new Vector3(
                    x * cellSize + cellSize * 0.5f,
                    0f,
                    z * cellSize + cellSize * 0.5f
                );

                GameObject floor = Instantiate(floorPrefab, center, Quaternion.identity, transform);
                floor.transform.localScale = new Vector3(cellSize, 0.1f, cellSize);
                spawnedObjects.Add(floor);

                // Guardar centros de celdas como waypoints de patrulla
                mazeWaypoints.Add(center);
            }
        }

        // ── Muros horizontales (separan filas Z) ──
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z <= height; z++)
            {
                if (!horizontalWalls[x, z]) continue;

                Vector3 pos = origin + new Vector3(
                    x * cellSize + cellSize * 0.5f,
                    wallH * 0.5f,
                    z * cellSize
                );
                GameObject wall = Instantiate(wallPrefab, pos, Quaternion.identity, transform);
                wall.transform.localScale = new Vector3(cellSize, wallH, wallT);
                spawnedObjects.Add(wall);
            }
        }

        // ── Muros verticales (separan columnas X) ──
        for (int x = 0; x <= width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                if (!verticalWalls[x, z]) continue;

                Vector3 pos = origin + new Vector3(
                    x * cellSize,
                    wallH * 0.5f,
                    z * cellSize + cellSize * 0.5f
                );
                GameObject wall = Instantiate(wallPrefab, pos, Quaternion.identity, transform);
                wall.transform.localScale = new Vector3(wallT, wallH, cellSize);
                spawnedObjects.Add(wall);
            }
        }

        // ── Marcadores de entrada / salida ──
        if (entranceMarker != null)
        {
            Vector3 entPos = origin + new Vector3(
                entranceCell.x * cellSize + cellSize * 0.5f, 0.05f, -cellSize * 0.5f);
            spawnedObjects.Add(Instantiate(entranceMarker, entPos, Quaternion.identity, transform));
        }
        if (exitMarker != null)
        {
            Vector3 exPos = origin + new Vector3(
                exitCell.x * cellSize + cellSize * 0.5f, 0.05f, height * cellSize + cellSize * 0.5f);
            spawnedObjects.Add(Instantiate(exitMarker, exPos, Quaternion.identity, transform));
        }
    }

    // ─────────────────────────────────────────────────────────
    //  NAVMESH DINÁMICO
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Espera un frame para que Unity procese los colliders
    /// recién instanciados antes de bakear el NavMesh.
    /// </summary>
    private IEnumerator BakeNavMeshDelayed()
    {
        // Esperar a que la geometría esté lista en el motor de física
        yield return new WaitForFixedUpdate();
        yield return new WaitForEndOfFrame();

        if (navMeshSurface != null)
        {
            navMeshSurface.BuildNavMesh();
            Debug.Log($"[MazeGenerator] NavMesh bakeado dinámicamente. " +
                      $"Laberinto {width}x{height} con {spawnedObjects.Count} objetos.");
        }
        else
        {
            Debug.LogError("[MazeGenerator] NavMeshSurface no asignado en el Inspector.");
        }
    }



    private void ClearMaze()
    {
        foreach (GameObject obj in spawnedObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedObjects.Clear();
        mazeWaypoints.Clear();
    }



    private void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        // Dibujar bounding box del laberinto
        Gizmos.color = new Color(0, 1, 0.5f, 0.2f);
        Vector3 center = transform.position + new Vector3(
            width * cellSize * 0.5f, 1f, height * cellSize * 0.5f);
        Gizmos.DrawWireCube(center, new Vector3(width * cellSize, 3f, height * cellSize));

        // Marcar entrada y salida
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(transform.position + new Vector3(
            (width / 2) * cellSize + cellSize * 0.5f, 1f, 0f), 0.5f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.position + new Vector3(
            (width / 2) * cellSize + cellSize * 0.5f, 1f, height * cellSize), 0.5f);
    }
}
