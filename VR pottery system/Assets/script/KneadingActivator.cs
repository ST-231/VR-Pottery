using UnityEngine;

/// <summary>
/// 此脚本用于监控水体的局部缩放 Z 值，当水体满水状态（Z 值等于 initialWaterZ）时激活揉搓脚本。
/// 一旦激活后，揉搓脚本将一直有效，后续即使水体下降也不会禁用揉搓脚本。
/// </summary>
public class KneadingActivator : MonoBehaviour
{
    [Header("关联对象")]
    [Tooltip("碗中表示水的子物体，初始局部缩放 Z 应为 initialWaterZ（例如 0.15）")]
    public GameObject waterObject;

    [Tooltip("揉搓控制脚本（SandKneadingController），默认请在 Inspector 中禁用它")]
    public SandKneadingController kneadingController;

    [Header("参数设置")]
    [Tooltip("水体初始满水时的 Z 值（例如 0.15）")]
    public float initialWaterZ = 0.15f;

    void Start()
    {
        // 确保引用不为空
        if (waterObject == null)
        {
            Debug.LogError("waterObject 未设置，请在 Inspector 中设置引用！");
        }

        if (kneadingController == null)
        {
            Debug.LogError("kneadingController 未设置，请在 Inspector 中设置引用！");
        }

        // 先确保揉搓脚本处于禁用状态
        if (kneadingController != null)
        {
            kneadingController.enabled = false;
            Debug.Log("处于禁用状态。");
        }
    }

    void Update()
    {
        // 如果揉搓脚本已经启用，则无需再检测，直接返回
        if (kneadingController != null && kneadingController.enabled)
            return;

        // 检查 waterObject 的局部缩放 Z 值
        if (waterObject != null)
        {
            float currentWaterZ = waterObject.transform.localScale.z;
            // 使用 Mathf.Approximately 判断是否接近初始值
            if (Mathf.Approximately(currentWaterZ, initialWaterZ))
            {
                // 激活揉搓脚本
                if (kneadingController != null)
                {
                    kneadingController.enabled = true;
                    Debug.Log("水体满水，已激活揉搓脚本。");
                }
            }
        }
    }
}
