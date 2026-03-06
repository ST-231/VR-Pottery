using System.Collections;
using UnityEngine;
using LiquidVolumeFX;

public class BowlWaterDetector1 : MonoBehaviour
{
    [Header("水桶探测参数")]
    public float detectionRadius = 1f;
    public float heightOffset = 0.2f;
    public float minPourDuration = 1.5f;
    public float maxWaterZ = 0.15f; // 每次倒水增加的水位比例
    public float minVisibleWaterZ = 0.7f; // 水位≥0.7时才会显示水

    private bool isWaterAdded = false;
    private Transform waterObject;
    private float cumulativePouredAmount = 0f;

    private void Start()
    {
        // 查找水体对象
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.CompareTag("水"))
            {
                waterObject = child;
                waterObject.gameObject.SetActive(false); // 初始隐藏水
                break;
            }
        }

        if (waterObject == null)
        {
            Debug.LogWarning("未找到碗中水体对象（tag为 '水'）！");
        }
    }

    private void Update()
    {
        if (!isWaterAdded)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * heightOffset, detectionRadius);
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("水桶"))
                {
                    StartCoroutine(MonitorPouring(hit.gameObject));
                    break;
                }
            }
        }
    }

    private IEnumerator MonitorPouring(GameObject bucket)
    {
        isWaterAdded = true;

        LiquidVolume lv = bucket.GetComponent<LiquidVolume>();
        if (lv == null)
        {
            Debug.LogWarning("未找到 LiquidVolume 脚本！");
            yield break;
        }

        float bucketLastLevel = lv.level;
        float timer = 0f;
        bool hasPoured = false;

        while (timer < minPourDuration)
        {
            yield return new WaitForSeconds(0.2f);
            timer += 0.2f;

            Vector3 bucketPos = bucket.transform.position;
            Vector3 bowlPos = transform.position;

            bool isAbove = bucketPos.y > bowlPos.y + heightOffset &&
                           Vector3.Distance(new Vector3(bucketPos.x, 0, bucketPos.z),
                                            new Vector3(bowlPos.x, 0, bowlPos.z)) < detectionRadius;

            float currentLevel = lv.level;

            if (isAbove && bucketLastLevel > currentLevel)
            {
                hasPoured = true;
                float delta = bucketLastLevel - currentLevel;
                cumulativePouredAmount += delta;
                bucketLastLevel = currentLevel;

                float targetZ = Mathf.Min(cumulativePouredAmount * maxWaterZ, maxWaterZ);

                // 更新水位
                Vector3 newScale = waterObject.localScale;
                newScale.z = targetZ;
                waterObject.localScale = newScale;

                // 控制水的显示/隐藏
                waterObject.gameObject.SetActive(targetZ >= minVisibleWaterZ);

                Debug.Log($"水位更新: Z={targetZ:F2}, 是否显示={waterObject.gameObject.activeSelf}");
            }
            else
            {
                isWaterAdded = false;
                yield break;
            }
        }

        if (hasPoured)
        {
            Debug.Log("倒水完成！");
        }

        isWaterAdded = false;
    }
}