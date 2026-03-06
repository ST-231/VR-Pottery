using System.Collections;
using UnityEngine;
using LiquidVolumeFX;

public class 装满水检测 : MonoBehaviour
{
    public GameObject liquidObject;          // 桶里的液体对象
    public string riverTag = "River";        // River 的 Tag（建议设置为 "River"）
    public float fillDelay = 3f;             // 接触多久后装满

    private LiquidVolume lv;
    private float contactTime = 0f;

    void Start()
    {
        if (liquidObject != null)
        {
            lv = liquidObject.GetComponent<LiquidVolume>();
            if (lv != null)
            {
                lv.level = 0f; // ✅ 初始设置为 0
                Debug.Log("液体初始化为 0");
            }
            else
            {
                Debug.LogWarning("LiquidVolume 组件没找到！");
            }
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (lv == null) return;

        if (other.CompareTag(riverTag))
        {
            contactTime += Time.deltaTime;

            if (contactTime >= fillDelay)
            {
                lv.level = 1f;
                Debug.Log("液体已装满！");
                contactTime = 0f; // 可选重置
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(riverTag))
        {
            contactTime = 0f;
        }
    }
}
