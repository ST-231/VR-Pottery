using UnityEngine;

/// <summary>
/// 此脚本用于控制揉搓沙子状态的切换：
/// 1. 当手（tag 为 "hand"）与检测区域碰撞时，累计接触时间
/// 2. 每累计 1 秒（此处演示用 3 秒，可根据需要调整），减少水体局部缩放 Z 值 0.01（累计计算）
/// 3. 当水体 Z ≤ semiFinishedThreshold 时，关闭“沙子”，激活“半成品”
/// 4. 当水体 Z 降至 0 时，关闭“半成品”，激活“泥团”
/// </summary>
public class SandKneadingController : MonoBehaviour
{
    [Header("状态物体引用")]
    [Tooltip("碗中表示水的子物体，初始局部缩放Z应为 0.15")]
    public GameObject waterObject;

    [Tooltip("揉搓前显示的沙子（Tag为“沙子”）")]
    public GameObject sandObject;

    [Tooltip("揉搓一定时间后激活的半成品（Tag为“半成品”）")]
    public GameObject semiFinishedObject;

    [Tooltip("水体完全消失后激活的泥团（Tag为“泥团”）")]
    public GameObject mudObject;

    [Header("参数设置")]
    [Tooltip("每揉搓 1 秒后减少的水量（对应水体局部缩放Z减少的数值）")]
    public float waterReductionPerKnead = 0.01f;

    [Tooltip("水体初始Z轴值（例如 0.15）")]
    public float initialWaterZ = 0.15f;

    [Tooltip("切换到半成品的水体阈值（例如 0.07）")]
    public float semiFinishedThreshold = 0.07f;

    // 用于累计手部（tag为“hand”）与检测区域的接触时间
    private float contactTimer = 0f;

    // 添加一个 Start() 方法以确保组件显示时包含启用/禁用复选框
    private void Start()
    {
        Debug.Log("SandKneadingController 启动");
    }

    // 可选的 Update() 方法，如果后续需要更新逻辑，可以在这里处理
    private void Update()
    {
        // 此处可留空
    }

    /// <summary>
    /// 当具有 "hand" 标签的物体进入或停留在检测区域时调用
    /// 检测区域需要有 Collider 并勾选 IsTrigger
    /// </summary>
    /// <param name="other">进入检测区域的 Collider</param>
    private void OnTriggerStay(Collider other)
    {
        // 手动检查enabled状态，避免禁用后依然执行
        if (!this.enabled)
            return;

        if (!other.CompareTag("hand"))
            return;

        Debug.Log("检测到手部进入触发区域");

        contactTimer += Time.deltaTime;

        if (contactTimer >= 3f)
        {
            int kneadCount = Mathf.FloorToInt(contactTimer);
            contactTimer -= kneadCount;
            for (int i = 0; i < kneadCount; i++)
            {
                DecreaseWaterLevel(waterReductionPerKnead);
            }
        }
    }


    /// <summary>
    /// 当手部离开检测区域时，重置计时
    /// </summary>
    /// <param name="other">离开的 Collider</param>
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("hand"))
        {
            contactTimer = 0f;
        }
    }

    /// <summary>
    /// 根据传入的减少量更新水体局部缩放 Z 值，并切换状态：
    /// - 当水体 Z 值 ≤ semiFinishedThreshold 时，关闭沙子、激活半成品
    /// - 当水体 Z 值降至 0 时，关闭半成品、激活泥团
    /// </summary>
    /// <param name="amount">每次减少的水量</param>
    private void DecreaseWaterLevel(float amount)
    {
        if (waterObject == null)
        {
            Debug.LogWarning("waterObject 未设置！");
            return;
        }

        // 获取当前水体局部缩放
        Vector3 scale = waterObject.transform.localScale;
        // 计算新的 Z 值，保证不低于 0
        scale.z = Mathf.Max(scale.z - amount, 0f);
        waterObject.transform.localScale = scale;
        Debug.Log("水体更新：新 Z = " + scale.z.ToString("F3"));

        // 当水体的 Z 值降到或低于半成品阈值时，关闭沙子激活半成品
        if (scale.z <= semiFinishedThreshold)
        {
            if (sandObject != null && sandObject.activeSelf)
            {
                sandObject.SetActive(false);
                Debug.Log("沙子状态已关闭");
            }
            if (semiFinishedObject != null && !semiFinishedObject.activeSelf)
            {
                semiFinishedObject.SetActive(true);
                Debug.Log("半成品状态已激活");
            }
        }

        // 当水体 Z 值降为 0 时，关闭半成品激活泥团
        if (Mathf.Approximately(scale.z, 0f) || scale.z <= 0f)
        {
            if (semiFinishedObject != null && semiFinishedObject.activeSelf)
            {
                semiFinishedObject.SetActive(false);
                Debug.Log("半成品状态已关闭");
            }
            if (mudObject != null && !mudObject.activeSelf)
            {
                mudObject.SetActive(true);
                Debug.Log("泥团状态已激活");
            }
        }
    }
}
