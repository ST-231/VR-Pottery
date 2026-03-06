using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PotteryPainter : MonoBehaviour
{
    [Header("绘制设置")]
    public int textureResolution = 2048;
    public Color brushColor = Color.blue;
    [Range(0.001f, 0.01f)] public float brushSize = 0.005f;
    [Range(0.1f, 1.0f)] public float seamThreshold = 0.8f; // UV接缝检测阈值

    [Header("调试选项")]
    public bool debugMode = false;

    [Header("VR手柄输入 (XR Interaction Toolkit Action References)")]
    public InputActionReference leftHandPaintAction;
    public InputActionReference rightHandPaintAction;

    public XRRayInteractor leftRayInteractor;
    public XRRayInteractor rightRayInteractor;

    private RenderTexture paintTexture;
    private Renderer potteryRenderer;
    private Material potteryMaterial;
    private Material paintMaterial;

    // 改进的绘制追踪
    private Vector3 lastLeftHitPoint = Vector3.zero;
    private Vector3 lastRightHitPoint = Vector3.zero;
    private Vector2 lastLeftUV = Vector2.zero;
    private Vector2 lastRightUV = Vector2.zero;
    private bool leftWasPainting = false;
    private bool rightWasPainting = false;

    // 防止重复绘制的缓存
    private HashSet<Vector2Int> paintedPixelsThisFrame = new HashSet<Vector2Int>();

    void Start()
    {
        potteryRenderer = GetComponent<Renderer>();
        if (potteryRenderer == null)
        {
            Debug.LogError("PotteryPainter requires a Renderer component!");
            enabled = false;
            return;
        }

        potteryMaterial = potteryRenderer.material;
        if (potteryMaterial == null)
        {
            potteryMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            potteryRenderer.material = potteryMaterial;
        }

        CreatePaintMaterial();
        InitializePaintTexture();
    }

    void CreatePaintMaterial()
    {
        Shader paintShader = Shader.Find("Unlit/Color");
        if (paintShader == null)
        {
            paintShader = Shader.Find("Sprites/Default");
        }
        paintMaterial = new Material(paintShader);
    }

    void InitializePaintTexture()
    {
        paintTexture = new RenderTexture(textureResolution, textureResolution, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
        paintTexture.useMipMap = true;
        paintTexture.autoGenerateMips = false;
        paintTexture.enableRandomWrite = true;
        paintTexture.Create();

        potteryMaterial.mainTexture = paintTexture;

        RenderTexture.active = paintTexture;
        GL.Clear(true, true, Color.white);
        RenderTexture.active = null;
        paintTexture.GenerateMips();
    }

    void OnEnable()
    {
        if (leftHandPaintAction != null) leftHandPaintAction.action.Enable();
        if (rightHandPaintAction != null) rightHandPaintAction.action.Enable();
    }

    void OnDisable()
    {
        if (leftHandPaintAction != null) leftHandPaintAction.action.Disable();
        if (rightHandPaintAction != null) rightHandPaintAction.action.Disable();
    }

    void Update()
    {
        // 清除上一帧的绘制缓存
        paintedPixelsThisFrame.Clear();

        HandleHandPainting(true);  // 左手
        HandleHandPainting(false); // 右手
    }

    void HandleHandPainting(bool isLeftHand)
    {
        XRRayInteractor rayInteractor = isLeftHand ? leftRayInteractor : rightRayInteractor;
        InputActionReference paintAction = isLeftHand ? leftHandPaintAction : rightHandPaintAction;

        if (rayInteractor == null || paintAction == null) return;

        bool isPainting = paintAction.action.IsPressed();
        bool wasPainting = isLeftHand ? leftWasPainting : rightWasPainting;

        RaycastHit hit;
        if (isPainting && rayInteractor.TryGetCurrent3DRaycastHit(out hit))
        {
            if (hit.collider.gameObject == this.gameObject)
            {
                Vector2 currentUV = hit.textureCoord;
                Vector3 currentHitPoint = hit.point;

                if (debugMode)
                {
                    Debug.Log($"Hand: {(isLeftHand ? "Left" : "Right")}, UV: {currentUV}, WorldPos: {currentHitPoint}");
                }

                if (wasPainting)
                {
                    // 连续绘制 - 使用改进的方法
                    Vector2 lastUV = isLeftHand ? lastLeftUV : lastRightUV;
                    Vector3 lastHitPoint = isLeftHand ? lastLeftHitPoint : lastRightHitPoint;

                    PaintBetweenPoints(lastUV, currentUV, lastHitPoint, currentHitPoint);
                }
                else
                {
                    // 开始绘制
                    PaintAtUVSafe(currentUV, brushColor, brushSize);
                }

                // 更新追踪变量
                if (isLeftHand)
                {
                    lastLeftUV = currentUV;
                    lastLeftHitPoint = currentHitPoint;
                }
                else
                {
                    lastRightUV = currentUV;
                    lastRightHitPoint = currentHitPoint;
                }
            }
        }

        // 更新绘制状态
        if (isLeftHand)
            leftWasPainting = isPainting;
        else
            rightWasPainting = isPainting;
    }

    void PaintBetweenPoints(Vector2 fromUV, Vector2 toUV, Vector3 fromWorldPos, Vector3 toWorldPos)
    {
        // 方法1：检查世界坐标距离，如果太远则跳过（可能是接缝跳跃）
        float worldDistance = Vector3.Distance(fromWorldPos, toWorldPos);
        float uvDistance = Vector2.Distance(fromUV, toUV);

        // 如果世界距离很小但UV距离很大，说明跨越了接缝
        if (worldDistance < 0.05f && uvDistance > 0.5f)
        {
            if (debugMode)
            {
                Debug.Log($"Detected seam crossing: WorldDist={worldDistance}, UVDist={uvDistance}");
            }

            // 只绘制当前点，不连线
            PaintAtUVSafe(toUV, brushColor, brushSize);
            return;
        }

        // 方法2：正常情况下的连线绘制
        if (uvDistance > 0.8f)
        {
            // UV距离过大，可能是接缝问题，尝试修复
            PaintSeamAwareLine(fromUV, toUV);
        }
        else
        {
            // 正常连线
            PaintLineBetweenUV(fromUV, toUV);
        }
    }

    void PaintSeamAwareLine(Vector2 fromUV, Vector2 toUV)
    {
        // 检测X轴接缝跨越
        if (Mathf.Abs(fromUV.x - toUV.x) > seamThreshold)
        {
            // 分两段绘制，避免跨越接缝
            Vector2 midUV1, midUV2;

            if (fromUV.x > toUV.x)
            {
                // 从右到左跨越
                midUV1 = new Vector2(1.0f, Mathf.Lerp(fromUV.y, toUV.y, (1.0f - fromUV.x) / (1.0f - fromUV.x + toUV.x)));
                midUV2 = new Vector2(0.0f, Mathf.Lerp(fromUV.y, toUV.y, (1.0f - fromUV.x) / (1.0f - fromUV.x + toUV.x)));

                PaintLineBetweenUV(fromUV, midUV1);
                PaintLineBetweenUV(midUV2, toUV);
            }
            else
            {
                // 从左到右跨越
                midUV1 = new Vector2(1.0f, Mathf.Lerp(fromUV.y, toUV.y, (1.0f - fromUV.x) / (toUV.x - fromUV.x + 1.0f - fromUV.x)));
                midUV2 = new Vector2(0.0f, Mathf.Lerp(fromUV.y, toUV.y, (1.0f - fromUV.x) / (toUV.x - fromUV.x + 1.0f - fromUV.x)));

                PaintLineBetweenUV(fromUV, midUV1);
                PaintLineBetweenUV(midUV2, toUV);
            }
        }
        else
        {
            // 没有跨越接缝，正常绘制
            PaintLineBetweenUV(fromUV, toUV);
        }
    }

    void PaintLineBetweenUV(Vector2 fromUV, Vector2 toUV)
    {
        float distance = Vector2.Distance(fromUV, toUV);
        int steps = Mathf.Max(1, (int)(distance * textureResolution));

        // 限制最大步数以防止性能问题
        steps = Mathf.Min(steps, 100);

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            Vector2 interpolatedUV = Vector2.Lerp(fromUV, toUV, t);
            PaintAtUVSafe(interpolatedUV, brushColor, brushSize);
        }
    }

    void PaintAtUVSafe(Vector2 uv, Color color, float size)
    {
        // 确保UV在有效范围内
        uv.x = Mathf.Clamp01(uv.x);
        uv.y = Mathf.Clamp01(uv.y);

        // 转换为像素坐标
        int px = (int)(uv.x * textureResolution);
        int py = (int)((1.0f - uv.y) * textureResolution);

        // 防止重复绘制同一像素
        Vector2Int pixelCoord = new Vector2Int(px, py);
        if (paintedPixelsThisFrame.Contains(pixelCoord))
        {
            return;
        }
        paintedPixelsThisFrame.Add(pixelCoord);

        PaintAtPixel(px, py, color, size);
    }

    void PaintAtPixel(int px, int py, Color color, float size)
    {
        RenderTexture currentActive = RenderTexture.active;
        RenderTexture.active = paintTexture;

        paintMaterial.color = color;

        // 确保坐标在纹理范围内
        px = Mathf.Clamp(px, 0, textureResolution - 1);
        py = Mathf.Clamp(py, 0, textureResolution - 1);

        int brushSizePixels = Mathf.Max(1, (int)(size * textureResolution));

        Rect brushRect = new Rect(
            px - brushSizePixels / 2f,
            py - brushSizePixels / 2f,
            brushSizePixels,
            brushSizePixels
        );

        GL.PushMatrix();
        GL.LoadPixelMatrix(0, textureResolution, textureResolution, 0);

        Graphics.DrawTexture(brushRect, Texture2D.whiteTexture, paintMaterial);

        GL.PopMatrix();

        RenderTexture.active = currentActive;
        paintTexture.GenerateMips();
    }

    void OnDestroy()
    {
        if (paintTexture != null)
        {
            paintTexture.Release();
        }
        if (paintMaterial != null)
        {
            DestroyImmediate(paintMaterial);
        }
    }
}