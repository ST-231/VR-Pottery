using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;
using System.Collections.Generic; // 用于List

public class PotteryMeshGenerator : MonoBehaviour
{
    // --- 可调节参数 ---
    [Header("陶罐尺寸")]
    [Range(0.1f, 1.0f)] public float innerRadius = 0.4f;
    [Range(0.2f, 1.5f)] public float outerRadius = 0.5f;
    [Range(0.5f, 2.0f)] public float height = 1.0f;

    [Header("网格密度")]
    [Range(8, 64)] public int segments = 64;       // 相当于Potteryprototype的details
    [Range(2, 20)] public int heightSegments = 20; // 相当于Potteryprototype的layer

    [Header("捏塑设置")]
    [Range(0.01f, 0.5f)] public float sculptRadius = 0.15f; // 捏塑影响半径
    [Range(0.001f, 0.005f)] public float sculptStrength = 0.002f; // 捏塑强度
    [Range(0.1f, 10.0f)] public float sculptHeightInfluenceRange = 5.0f; // 捏塑影响高度范围的倍数 (相对于Height)

    [Header("捏塑限制")]
    public float minOverallRadiusLimit = 0.1f; // 陶罐最小半径限制
    public float maxOverallRadiusLimit = 1.0f; // 陶罐最大半径限制
    public float minOverallHeightLimit = 0.1f; // 陶罐最小高度限制 (底部不能被完全推平)
    public float maxOverallHeightLimit = 2.0f; // 陶罐最大高度限制


    [Header("VR手柄输入 (XR Interaction Toolkit Action References)")]
    public InputActionReference leftHandSelectAction;
    public InputActionReference rightHandSelectAction;

    public XRRayInteractor leftRayInteractor;
    public XRRayInteractor rightRayInteractor;

    // --- 内部变量 ---
    private MeshFilter meshFilter;
    private Mesh mesh;
    private MeshCollider meshCollider;
    private MeshRenderer meshRenderer;

    // 存储初始网格的顶点索引和它们对应的物理位置
    // 这对于处理接缝和法线可能有用，如果后续需要更复杂的自定义法线
    private Vector3[] initialVertices;
    private int _sideCount; // 每层顶点的数量，用于索引计算

    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null) meshFilter = gameObject.AddComponent<MeshFilter>();

        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null)
        {
            Debug.Log("PotteryMeshGenerator: No MeshRenderer found, adding one.");
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Debug.Log("PotteryMeshGenerator: Created new URP Lit material for Fallback.");
        }
        else
        {
            if (meshRenderer.sharedMaterial == null || meshRenderer.sharedMaterial.shader.name != "Universal Render Pipeline/Lit")
            {
                Debug.Log("PotteryMeshGenerator: Existing material's shader is not URP Lit or is null. Setting to URP Lit.");
                meshRenderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }
        }

        meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null) meshCollider = gameObject.AddComponent<MeshCollider>();

        mesh = new Mesh();
        meshFilter.mesh = mesh;
        GeneratePotteryMesh(); // 初始生成陶罐

        if (leftHandSelectAction != null) leftHandSelectAction.action.Enable();
        if (rightHandSelectAction != null) rightHandSelectAction.action.Enable();

        // 脚本默认由 GameManager 控制启用/禁用
        // this.enabled = false; // 移除这行，由 GameManager 控制
    }

    void OnEnable()
    {
        if (leftHandSelectAction != null) leftHandSelectAction.action.Enable();
        if (rightHandSelectAction != null) rightHandSelectAction.action.Enable();
    }

    void OnDisable()
    {
        if (leftHandSelectAction != null) leftHandSelectAction.action.Disable();
        if (rightHandSelectAction != null) rightHandSelectAction.action.Disable();
    }

    void Update()
    {
        RaycastHit hit;

        if (leftRayInteractor != null && leftHandSelectAction.action.IsPressed())
        {
            if (leftRayInteractor.TryGetCurrent3DRaycastHit(out hit))
            {
                if (hit.collider.gameObject == this.gameObject)
                {
                    Sculpt(hit.point, true); // true表示推
                }
            }
        }

        if (rightRayInteractor != null && rightHandSelectAction.action.IsPressed())
        {
            if (rightRayInteractor.TryGetCurrent3DRaycastHit(out hit))
            {
                if (hit.collider.gameObject == this.gameObject)
                {
                    Sculpt(hit.point, false); // false表示拉
                }
            }
        }
    }

    // --- 陶罐网格生成 (仿照Potteryprototype思路修改) ---
    [ContextMenu("GeneratePottery")] // 方便在Inspector中测试生成
    void GeneratePotteryMesh()
    {
        mesh.Clear();

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        float angleStep = 360f / segments * Mathf.Deg2Rad;
        float heightStep = height / heightSegments;

        _sideCount = segments * 2; // 每层有 (segments) * (内+外) 共 2 个顶点对

        // 生成所有层级的顶点和UV
        for (int h = 0; h <= heightSegments; h++) // 包括顶层和底层
        {
            float currentHeight = h * heightStep;
            for (int i = 0; i < segments; i++) // 注意这里是 < segments，不包括最后一圈重复顶点
            {
                float angle = i * angleStep;

                // 外层顶点
                float xOuter = outerRadius * Mathf.Cos(angle);
                float zOuter = outerRadius * Mathf.Sin(angle);
                vertices.Add(new Vector3(xOuter, currentHeight, zOuter));
                uvs.Add(new Vector2((float)i / segments, (float)h / heightSegments)); // 外侧UV

                // 内层顶点
                float xInner = innerRadius * Mathf.Cos(angle);
                float zInner = innerRadius * Mathf.Sin(angle);
                vertices.Add(new Vector3(xInner, currentHeight, zInner));
                uvs.Add(new Vector2((float)i / segments, (float)h / heightSegments)); // 内侧UV
            }
        }

        // 生成侧面三角形 (外侧和内侧)
        for (int h = 0; h < heightSegments; h++)
        {
            for (int i = 0; i < segments; i++)
            {
                int currentBaseIndex = (h * segments * 2) + (i * 2);
                int nextBaseIndex = (h * segments * 2) + ((i + 1) % segments * 2); // 使用取模连接接缝

                int topCurrentBaseIndex = ((h + 1) * segments * 2) + (i * 2);
                int topNextBaseIndex = ((h + 1) * segments * 2) + ((i + 1) % segments * 2); // 使用取模连接接缝

                // 外侧面 (逆时针)
                triangles.Add(currentBaseIndex);         // V0 (当前层，当前扇区，外)
                triangles.Add(topCurrentBaseIndex);      // V1 (上层，当前扇区，外)
                triangles.Add(topNextBaseIndex);         // V3 (上层，下一扇区，外)

                triangles.Add(currentBaseIndex);         // V0
                triangles.Add(topNextBaseIndex);         // V3
                triangles.Add(nextBaseIndex);            // V2 (当前层，下一扇区，外)


                // 内侧面 (逆时针，从内部看)
                triangles.Add(currentBaseIndex + 1);     // V0' (当前层，当前扇区，内)
                triangles.Add(topNextBaseIndex + 1);     // V3' (上层，下一扇区，内)
                triangles.Add(topCurrentBaseIndex + 1);  // V1' (上层，当前扇区，内)

                triangles.Add(currentBaseIndex + 1);     // V0'
                triangles.Add(nextBaseIndex + 1);        // V2' (当前层，下一扇区，内)
                triangles.Add(topNextBaseIndex + 1);     // V3'
            }
        }

        // 封顶 (顶部和底部)
        Capping(vertices, triangles, uvs, segments, heightSegments, innerRadius, outerRadius, height);


        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        meshCollider.sharedMesh = mesh;

        initialVertices = mesh.vertices; // 存储初始顶点，用于某些限制计算的参考
    }

    // 封顶函数，仿照Potteryprototype的Capping
    void Capping(List<Vector3> vertices, List<int> triangles, List<Vector2> uvs, int segments, int heightSegments, float innerRadius, float outerRadius, float totalHeight)
    {
        float angleStep = 360f / segments * Mathf.Deg2Rad;

        // --- 顶部封顶 ---
        // 顶部圆环的起始顶点索引
        int topRingStartIndex = (heightSegments * segments * 2);
        int baseCapVertexIndex = vertices.Count; // 记录封顶顶点起始索引

        // 添加顶部中心点 (如果需要，但对于圆环通常不需要)
        // vertices.Add(new Vector3(0, totalHeight, 0));
        // uvs.Add(new Vector2(0.5f, 0.5f)); // 中心UV

        // 顶部外侧面和内侧面
        for (int i = 0; i < segments; i++)
        {
            // 顶部环上的当前顶点
            int currentOuter = topRingStartIndex + (i * 2);
            int currentInner = topRingStartIndex + (i * 2) + 1;

            // 顶部环上的下一个顶点 (取模连接)
            int nextOuter = topRingStartIndex + ((i + 1) % segments * 2);
            int nextInner = topRingStartIndex + ((i + 1) % segments * 2) + 1;

            // 顶部：从上往下看，内侧是顺时针，外侧是逆时针。为了法线向上，需要确定顶点顺序。
            // 外圈到内圈的扇形 (顶部表面)
            triangles.Add(currentOuter);
            triangles.Add(currentInner);
            triangles.Add(nextInner);

            triangles.Add(currentOuter);
            triangles.Add(nextInner);
            triangles.Add(nextOuter);
        }

        // --- 底部封顶 (可选，如果你想底部可见) ---
        // 底部圆环的起始顶点索引 (通常是0)
        int bottomRingStartIndex = 0;

        for (int i = 0; i < segments; i++)
        {
            // 底部环上的当前顶点
            int currentOuter = bottomRingStartIndex + (i * 2);
            int currentInner = bottomRingStartIndex + (i * 2) + 1;

            // 底部环上的下一个顶点 (取模连接)
            int nextOuter = bottomRingStartIndex + ((i + 1) % segments * 2);
            int nextInner = bottomRingStartIndex + ((i + 1) % segments * 2) + 1;

            // 底部：从下往上看，内侧是逆时针，外侧是顺时针。为了法线向下，需要确定顶点顺序。
            // 外圈到内圈的扇形 (底部表面)
            triangles.Add(currentOuter);
            triangles.Add(nextOuter);
            triangles.Add(nextInner);

            triangles.Add(currentOuter);
            triangles.Add(nextInner);
            triangles.Add(currentInner);
        }
    }


    // --- 新的捏塑逻辑：仿照Potteryprototype思路修改 ---
    void Sculpt(Vector3 hitPoint, bool isPush)
    {
        Vector3[] currentVertices = mesh.vertices;
        Vector3[] currentNormals = mesh.normals; // RecalculateNormals 会更新这些

        Vector3 localHitPoint = transform.InverseTransformPoint(hitPoint);

        // 影响高度范围，基于陶罐总高度
        float maxInfluenceHeightDiff = height * sculptHeightInfluenceRange;

        // 底部影响限制：
        // 定义一个底部的“死区”或“弹性区”
        float bottomDeadZoneHeight = minOverallHeightLimit + 0.1f; // 底部向上0.1单位认为是底部死区

        for (int i = 0; i < currentVertices.Length; i++)
        {
            Vector3 vertexLocalPos = currentVertices[i];
            Vector3 vertexWorldPos = transform.TransformPoint(vertexLocalPos);

            // 检查顶点是否在影响的高度范围内
            float heightDiff = Mathf.Abs(vertexWorldPos.y - hitPoint.y);
            if (heightDiff > maxInfluenceHeightDiff)
            {
                continue; // 不在影响高度范围内，跳过
            }

            // -------------------------------------------------------------
            // 新增：针对底部的衰减或限制
            // 让底部附近的形变效果减弱
            float bottomInfluenceReduction = 1.0f;
            if (vertexLocalPos.y < bottomDeadZoneHeight) // 如果顶点在底部死区内
            {
                // 越接近底部，形变强度越小
                bottomInfluenceReduction = Mathf.InverseLerp(minOverallHeightLimit, bottomDeadZoneHeight, vertexLocalPos.y);
                // 或者更激进的衰减
                // bottomInfluenceReduction = Mathf.Pow(bottomInfluenceReduction, 2); 
            }
            // -------------------------------------------------------------


            float distanceToHitPoint = Vector3.Distance(vertexWorldPos, hitPoint);

            if (distanceToHitPoint < sculptRadius)
            {
                float normalizedDistance = distanceToHitPoint / sculptRadius;
                float falloff = Mathf.Cos((normalizedDistance * Mathf.PI) / 2);

                Vector3 sculptDirectionLocal = new Vector3(vertexLocalPos.x, 0, vertexLocalPos.z).normalized;
                if (!isPush)
                {
                    sculptDirectionLocal = -sculptDirectionLocal;
                }

                // 综合考虑底部影响衰减
                Vector3 deformation = sculptDirectionLocal * sculptStrength * falloff * bottomInfluenceReduction; // <-- 应用底部衰减


                Vector3 newVertexLocal = vertexLocalPos + deformation;

                // ... (现有半径和高度限制代码) ...

                currentVertices[i] = newVertexLocal;
            }
        }

        mesh.vertices = currentVertices;
        mesh.RecalculateNormals(); // 每次形变后重新计算法线，保证平滑
        mesh.RecalculateBounds();
        meshCollider.sharedMesh = mesh;
    }
}