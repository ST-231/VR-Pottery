using UnityEngine;
using UnityEngine.UI; // 用于UI组件
using UnityEngine.XR.Interaction.Toolkit; // 用于XR交互
using UnityEngine.InputSystem; // 用于输入动作
using System.Collections.Generic; // 确保包含这个命名空间

public class GameManager : MonoBehaviour
{
    // --- 游戏阶段枚举 ---
    public enum GameState
    {
        MainMenu, // 开始菜单
        Sculpting, // 塑形阶段
        Painting, // 绘制阶段
        Finished // 完成阶段
    }

    public GameState currentState = GameState.MainMenu;

    // --- UI 面板引用 ---
    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject sculptingPanel;
    public GameObject paintingPanel;

    // --- 按钮引用 ---
    [Header("UI Buttons")]
    public Button createPotteryButton;
    public Button confirmSculptButton;
    public Button bakePotteryButton;
    public Button colorButtonRed; // 示例颜色按钮
    public Button colorButtonBlue;
    public Button colorButtonYellow;
    public Button colorButtonGray;
    public Button colorButtonWhite;

    // --- 滑动条引用 ---
    [Header("UI Sliders")]
    public Slider sculptRadiusSlider;
    public Slider sculptStrengthSlider;
    public Slider brushSizeSlider;
    public Slider paintingRotationSpeedSlider;

    // --- 陶罐相关引用 ---
    [Header("生成设置")]
    public Transform spawnPoint; // 在Inspector中拖入一个空物体作为生成点

    [Header("Pottery References")]
    public GameObject potteryPrefab;
    private GameObject currentPottery;
    private PotteryMeshGenerator potteryMeshGenerator;
    private PotteryPainter potteryPainter;
    private PotteryRotator potteryRotator;

    // --- XR 手柄输入，用于激活/禁用交互 ---
    public InputActionReference leftHandSelectAction;
    public InputActionReference rightHandSelectAction;
    public InputActionReference leftHandPaintAction;
    public InputActionReference rightHandPaintAction;

    // 添加对左右手柄根 GameObject 的引用，以便查找其子对象上的 Ray Interactor
    [Header("XR Controller GameObjects")]
    public GameObject leftHandControllerGameObject;
    public GameObject rightHandControllerGameObject;

    // --- 内部引用 (用于运行时查找) ---
    private XRRayInteractor _leftRayInteractorInstance;
    private XRRayInteractor _rightRayInteractorInstance;


    void Start()
    {
        // 绑定按钮事件
        createPotteryButton.onClick.AddListener(CreatePottery);
        confirmSculptButton.onClick.AddListener(ConfirmSculpt);
        bakePotteryButton.onClick.AddListener(BakePottery);

        // 定义颜色字符串
        string lightBlueHex = "#ADD8E6"; // 浅蓝色
        string darkRedHex = "#8B0000";   // 深红色
        string customYellowHex = "#FFFF00"; // 纯黄色
        string customGrayHex = "#808080"; // 灰色
        string customWhiteHex = "#00FF00"; // 白色

        // 创建 Color 对象
        Color lightBlue;
        ColorUtility.TryParseHtmlString(lightBlueHex, out lightBlue);

        Color darkRed;
        ColorUtility.TryParseHtmlString(darkRedHex, out darkRed);

        Color customYellow;
        ColorUtility.TryParseHtmlString(customYellowHex, out customYellow);

        Color customGray;
        ColorUtility.TryParseHtmlString(customGrayHex, out customGray);

        Color customWhite;
        ColorUtility.TryParseHtmlString(customWhiteHex, out customWhite);

        // 绑定按钮事件，使用转换后的 Color 对象
        colorButtonRed.onClick.AddListener(() => ChangeBrushColor(darkRed));
        colorButtonBlue.onClick.AddListener(() => ChangeBrushColor(lightBlue));
        colorButtonYellow.onClick.AddListener(() => ChangeBrushColor(customYellow));
        colorButtonGray.onClick.AddListener(() => ChangeBrushColor(customGray));
        colorButtonWhite.onClick.AddListener(() => ChangeBrushColor(customWhite));

        // 滑动条值改变事件
        sculptRadiusSlider.onValueChanged.AddListener(SetSculptRadius);
        sculptStrengthSlider.onValueChanged.AddListener(SetSculptStrength);
        brushSizeSlider.onValueChanged.AddListener(SetBrushSize);

        // 在 Start 阶段就查找 XR Ray Interactor 组件实例
        // 确保 XR Rig 已经存在于场景中
        if (leftHandControllerGameObject != null)
        {
            // 在 leftHandControllerGameObject 及其子对象中查找 XRRayInteractor 组件
            _leftRayInteractorInstance = leftHandControllerGameObject.GetComponentInChildren<XRRayInteractor>();
            if (_leftRayInteractorInstance == null)
            {
                Debug.LogError("GameManager: Left XRRayInteractor not found on LeftHandControllerGameObject or its children. Please check your XR Rig setup.");
            }
        }
        else
        {
            Debug.LogError("GameManager: Left Hand Controller GameObject is not assigned! Please assign it in the Inspector.");
        }

        if (rightHandControllerGameObject != null)
        {
            _rightRayInteractorInstance = rightHandControllerGameObject.GetComponentInChildren<XRRayInteractor>();
            if (_rightRayInteractorInstance == null)
            {
                Debug.LogError("GameManager: Right XRRayInteractor not found on RightHandControllerGameObject or its children. Please check your XR Rig setup.");
            }
        }
        else
        {
            Debug.LogError("GameManager: Right Hand Controller GameObject is not assigned! Please assign it in the Inspector.");
        }

        // 绑定绘制阶段旋转速度滑动条事件
        if (paintingRotationSpeedSlider != null)
        {
            paintingRotationSpeedSlider.onValueChanged.AddListener(SetRotationSpeed);
        }
        else
        {
            Debug.LogError("Painting Rotation Speed Slider is not assigned in GameManager!");
        }

        // 初始化游戏状态
        SetGameState(GameState.MainMenu);
    }

    void OnEnable()
    {
        // 启用所有输入动作
        if (leftHandSelectAction != null) leftHandSelectAction.action.Enable();
        if (rightHandSelectAction != null) rightHandSelectAction.action.Enable();
        if (leftHandPaintAction != null) leftHandPaintAction.action.Enable();
        if (rightHandPaintAction != null) rightHandPaintAction.action.Enable();
    }

    void OnDisable()
    {
        // 禁用所有输入动作
        if (leftHandSelectAction != null) leftHandSelectAction.action.Disable();
        if (rightHandSelectAction != null) rightHandSelectAction.action.Disable();
        if (leftHandPaintAction != null) leftHandPaintAction.action.Disable();
        if (rightHandPaintAction != null) rightHandPaintAction.action.Disable();
    }


    // --- 游戏状态切换方法 ---
    void SetGameState(GameState newState)
    {
        currentState = newState;

        // 隐藏所有面板
        mainMenuPanel.SetActive(false);
        sculptingPanel.SetActive(false);
        paintingPanel.SetActive(false);

        // 禁用陶罐上的所有交互脚本 (初始状态)
        if (currentPottery != null)
        {
            if (potteryMeshGenerator != null) potteryMeshGenerator.enabled = false;
            if (potteryPainter != null) potteryPainter.enabled = false;
            if (potteryRotator != null) potteryRotator.enabled = false;
        }

        // 无论哪个阶段，都保持射线 Interactor 启用
        if (_leftRayInteractorInstance != null) _leftRayInteractorInstance.enabled = true;
        if (_rightRayInteractorInstance != null) _rightRayInteractorInstance.enabled = true;

        // 核心修改：控制绘制阶段旋转速度滑动条的激活状态
        if (paintingRotationSpeedSlider != null)
        {
            paintingRotationSpeedSlider.gameObject.SetActive(false); // 默认先隐藏
        }

        // 根据新状态显示面板和启用/禁用脚本
        switch (currentState)
        {
            case GameState.MainMenu:
                mainMenuPanel.SetActive(true);
                break;

            case GameState.Sculpting:
                sculptingPanel.SetActive(true);
                if (currentPottery != null)
                {
                    if (potteryMeshGenerator != null)
                    {
                        potteryMeshGenerator.enabled = true;
                    }
                    if (potteryRotator != null) // 确保 potteryRotator 已赋值
                    {
                        potteryRotator.enabled = true; // 塑形阶段也允许旋转
                    }
                }
                // 初始化塑形滑动条值
                if (potteryMeshGenerator != null)
                {
                    sculptRadiusSlider.value = potteryMeshGenerator.sculptRadius;
                    sculptStrengthSlider.value = potteryMeshGenerator.sculptStrength;
                }
                // 如果塑形阶段也需要显示旋转速度滑动条，在这里激活它，并给它一个UI元素
                // 例如：if (sculptingRotationSpeedSlider != null) sculptingRotationSpeedSlider.gameObject.SetActive(true);
                break;

            case GameState.Painting:
                paintingPanel.SetActive(true);
                // 绘制阶段启用旋转速度滑动条
                if (paintingRotationSpeedSlider != null)
                {
                    paintingRotationSpeedSlider.gameObject.SetActive(true);
                    // 初始化滑动条值
                    if (potteryRotator != null)
                    {
                        paintingRotationSpeedSlider.value = potteryRotator.rotationSpeed;
                    }
                }
                if (currentPottery != null)
                {
                    if (potteryPainter != null)
                    {
                        potteryPainter.enabled = true;
                    }
                    if (potteryRotator != null)
                    {
                        potteryRotator.enabled = true; // 绘制阶段自动旋转
                    }
                    if (potteryMeshGenerator != null)
                    {
                        potteryMeshGenerator.enabled = false; // 禁用塑形
                    }
                }
                // 初始化画笔大小滑动条值
                if (potteryPainter != null)
                {
                    brushSizeSlider.value = potteryPainter.brushSize;
                }
                break;

            case GameState.Finished:
                Debug.Log("陶艺制作完成！");
                if (currentPottery != null)
                {
                    if (potteryRotator != null) potteryRotator.enabled = false; // 停止旋转
                    if (potteryPainter != null) potteryPainter.enabled = false; // 停止绘制
                }
                break;
        }
    }

    // --- UI 按钮点击事件处理 (现有) ---
    // ...

    // --- 滑动条值改变处理 (现有) ---
    // ...

    // 新增：旋转速度滑动条事件处理方法
    void SetRotationSpeed(float value)
    {
        if (potteryRotator != null)
        {
            potteryRotator.rotationSpeed = value;
            Debug.Log($"旋转速度设置为: {value}");
        }
    }

    // --- UI 按钮点击事件处理 ---
    void CreatePottery()
    {
        Debug.Log("创建陶罐...");
        if (currentPottery != null)
        {
            Destroy(currentPottery); // 销毁旧的
        }

        // ===================================================================
        // --- 新增：动态生成位置控制 ---
        // 1. 获取预设生成点（如果未设置则使用默认值）
        Vector3 spawnPosition = (spawnPoint != null) ?
                                spawnPoint.position :
                                new Vector3(0, 0.5f, 0); // 默认Y轴抬高0.5米防穿模

        // 2. 获取预设旋转（如果未设置则使用零旋转）
        Quaternion spawnRotation = (spawnPoint != null) ?
                                  spawnPoint.rotation :
                                  Quaternion.Euler(0, 180f, 0); // 默认绕Y轴旋转180度面向玩家

        // 3. 实例化陶罐预制件
        currentPottery = Instantiate(potteryPrefab, spawnPosition, spawnRotation);
        // ===================================================================

        Debug.Log($"陶罐已生成于坐标：{spawnPosition}, 旋转：{spawnRotation.eulerAngles}");
        Debug.Log($"GameManager: currentPottery instantiated: {currentPottery != null}");
        potteryMeshGenerator = currentPottery.GetComponent<PotteryMeshGenerator>();
        potteryPainter = currentPottery.GetComponent<PotteryPainter>();
        potteryRotator = currentPottery.GetComponent<PotteryRotator>(); // 获取旋转脚本

        Debug.Log($"GameManager: potteryMeshGenerator is null? {potteryMeshGenerator == null}");
        Debug.Log($"GameManager: potteryPainter is null? {potteryPainter == null}");
        Debug.Log($"GameManager: potteryRotator is null? {potteryRotator == null}");

        // 确保获取到所有组件
        if (potteryMeshGenerator == null || potteryPainter == null || potteryRotator == null)
        {
            Debug.LogError("陶罐预制件缺少必要的脚本组件！");
            return;
        }

        // =========================================================================
        // 核心修改：在运行时将 XR Ray Interactor 实例传递给陶罐脚本
        // 并且确保陶罐脚本的 enabled 状态在 SetGameState 之前就调整完毕
        if (_leftRayInteractorInstance != null && _rightRayInteractorInstance != null)
        {
            potteryMeshGenerator.leftRayInteractor = _leftRayInteractorInstance;
            potteryMeshGenerator.rightRayInteractor = _rightRayInteractorInstance;
            potteryPainter.leftRayInteractor = _leftRayInteractorInstance;
            potteryPainter.rightRayInteractor = _rightRayInteractorInstance;

            // 确保传递引用后，它们的 enable 状态是正确的
            // 在 Start() 中它们会自己禁用，所以这里不在这里强制 enabled = true
            // 而是让 SetGameState 来统一处理，但确保引用已经设置
        }
        else
        {
            Debug.LogError("GameManager: XR Ray Interactor instances are null, cannot assign to pottery scripts! Check XR Rig setup.");
        }
        // =========================================================================

        // 立即进入塑形阶段
        // 在 SetGameState 中，它会负责将 potteryMeshGenerator.enabled 设置为 true
        SetGameState(GameState.Sculpting);
    }

    void ConfirmSculpt()
    {
        Debug.Log("塑形完成，进入绘制阶段。");
        SetGameState(GameState.Painting);
    }

    void BakePottery()
    {
        Debug.Log("绘制完成，陶罐烘焙！");
        SetGameState(GameState.Finished);
    }

    void ChangeBrushColor(Color color)
    {
        if (potteryPainter != null)
        {
            potteryPainter.brushColor = color;
            Debug.Log($"画笔颜色切换到: {color} (Alpha: {color.a})"); // <-- 添加 Alpha 值调试输出
        }
    }

    // --- 滑动条值改变处理 ---
    void SetSculptRadius(float value)
    {
        if (potteryMeshGenerator != null)
        {
            potteryMeshGenerator.sculptRadius = value;
            Debug.Log($"塑形半径设置为: {value}");
        }
    }

    void SetSculptStrength(float value)
    {
        if (potteryMeshGenerator != null)
        {
            potteryMeshGenerator.sculptStrength = value;
            Debug.Log($"塑形强度设置为: {value}");
        }
    }

    void SetBrushSize(float value)
    {
        if (potteryPainter != null)
        {
            potteryPainter.brushSize = value;
            Debug.Log($"画笔大小设置为: {value}");
        }
    }
}