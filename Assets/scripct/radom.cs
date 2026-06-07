using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class random : MonoBehaviour
{
    [Header("프리팹 설정")]
    public GameObject floorPrefab;
    public GameObject wallPrefab;

    [Header("미로 크기")]
    public int width = 25;
    public int height = 25;

    [Header("플레이어 설정")]
    public GameObject player;

    [Header("UI 설정")]
    public TextMeshProUGUI goalText;
    public GameObject runUI;
    public GameObject winUI;
    public TextMeshProUGUI timerText;

    private int[,] maze;
    private float calculatedBlockSize = 2.0f;
    private float calculatedWallYOffset = 0.0f;

    private Vector3 startPosition;
    private Vector3 exitPosition;
    private bool isGoalReached = false;
    private float elapsedTime = 0f;
    private bool timerRunning = false;

    void Start()
    {
        if (width % 2 == 0) width++;
        if (height % 2 == 0) height++;

        if (goalText != null) goalText.gameObject.SetActive(false);
        if (runUI != null) runUI.SetActive(true);
        if (winUI != null) winUI.SetActive(false);

        Invoke("HideRunUI", 2f);
        Invoke("StartTimer", 2f);

        CalculatePrefabDimensions();
        GenerateMazeData();
        SpawnMaze();
        PositionPlayerAtStart();
    }

    void HideRunUI()
    {
        if (runUI != null) runUI.SetActive(false);
    }

    void StartTimer()
    {
        timerRunning = true;
    }

    void Update()
    {
        // 타이머
        if (timerRunning && !isGoalReached)
        {
            elapsedTime += Time.deltaTime;
            int minutes = Mathf.FloorToInt(elapsedTime / 60f);
            int seconds = Mathf.FloorToInt(elapsedTime % 60f);
            if (timerText != null)
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        // 출구 도달 체크
        if (!isGoalReached && player != null)
        {
            float dist = Vector3.Distance(player.transform.position, exitPosition);
            if (dist < calculatedBlockSize * 1.5f)
            {
                isGoalReached = true;
                timerRunning = false;
                if (runUI != null) runUI.SetActive(false);
                if (winUI != null)
                {
                    winUI.SetActive(true);
                    // 클리어 시간 표시
                    TextMeshProUGUI winTextComponent = winUI.GetComponent<TextMeshProUGUI>();
                    if (winTextComponent != null)
                    {
                        int m = Mathf.FloorToInt(elapsedTime / 60f);
                        int s = Mathf.FloorToInt(elapsedTime % 60f);
                        winTextComponent.text = $"YOU WIN!\n{m:00}:{s:00}";
                    }
                }
                Time.timeScale = 0f;
                Debug.Log("★ 탈출 성공! ★");
            }
        }
    }

    void CalculatePrefabDimensions()
    {
        if (wallPrefab != null)
        {
            Collider wallCollider = wallPrefab.GetComponent<Collider>();
            MeshFilter meshFilter = wallPrefab.GetComponentInChildren<MeshFilter>();
            Vector3 size = Vector3.one * 2f;

            if (wallCollider != null) size = wallCollider.bounds.size;
            else if (meshFilter != null && meshFilter.sharedMesh != null) size = meshFilter.sharedMesh.bounds.size;

            calculatedBlockSize = size.x;
            calculatedWallYOffset = size.y / 2f;
        }
    }

    void GenerateMazeData()
    {
        maze = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++) maze[x, y] = 1;

        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(1, 1);
        maze[start.x, start.y] = 0;
        stack.Push(start);

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            List<Vector2Int> neighbors = new List<Vector2Int>();

            foreach (var dir in dirs)
            {
                Vector2Int next = current + dir * 2;
                if (next.x > 0 && next.x < width - 1 && next.y > 0 && next.y < height - 1)
                    if (maze[next.x, next.y] == 1) neighbors.Add(dir);
            }

            if (neighbors.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, neighbors.Count);
                Vector2Int chosenDir = neighbors[randomIndex];
                maze[current.x + chosenDir.x, current.y + chosenDir.y] = 0;
                maze[current.x + chosenDir.x * 2, current.y + chosenDir.y * 2] = 0;
                stack.Push(current + chosenDir * 2);
            }
            else stack.Pop();
        }

        maze[1, 0] = 0;
        maze[width - 2, height - 1] = 0;

        startPosition = new Vector3(1 * calculatedBlockSize, 0.5f, 0 * calculatedBlockSize);
        exitPosition = new Vector3((width - 2) * calculatedBlockSize, 0.5f, (height - 1) * calculatedBlockSize);
    }

    void SpawnMaze()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 position = new Vector3(x * calculatedBlockSize, 0, y * calculatedBlockSize);

                if (floorPrefab != null)
                {
                    GameObject floor = Instantiate(floorPrefab, position, Quaternion.identity);
                    floor.transform.SetParent(this.transform);
                    FixCeilingAndScale(floor, false);
                }

                if (maze[x, y] == 1 && wallPrefab != null)
                {
                    Vector3 wallPosition = new Vector3(position.x, calculatedWallYOffset, position.z);
                    GameObject wall = Instantiate(wallPrefab, wallPosition, Quaternion.identity);
                    wall.transform.SetParent(this.transform);
                    FixCeilingAndScale(wall, true);
                }
            }
        }

        GameObject exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "Exit";
        exit.transform.position = exitPosition;
        exit.transform.localScale = new Vector3(0.5f, 1f, 0.5f);

        Material exitMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        exitMat.EnableKeyword("_EMISSION");
        exitMat.SetColor("_EmissionColor", Color.green * 3f);
        exit.GetComponent<Renderer>().material = exitMat;
    }

    void PositionPlayerAtStart()
    {
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = startPosition;
            if (cc != null) cc.enabled = true;
        }
    }

    void FixCeilingAndScale(GameObject target, bool isWall)
    {
        Transform[] allChildren = target.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in allChildren)
        {
            string name = child.name.ToLower();
            if (name.Contains("ceiling") || name.Contains("top") || name.Contains("roof"))
                Destroy(child.gameObject);
        }
        if (isWall) target.transform.localScale = new Vector3(1f, 1f, 1f);
    }
}