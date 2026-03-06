using UnityEngine;

public class TriggerOnceIfMissing : MonoBehaviour
{
    [Header("拖入要检测是否在区域内的目标物体")]
    public GameObject targetObject;

    [Header("拖入要激活的物体")]
    public GameObject objectToActivate;

    private bool hasActivated = false;
    private bool targetInside = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == targetObject)
        {
            targetInside = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == targetObject)
        {
            targetInside = false;

            if (!hasActivated)
            {
                ActivateObjectIfMissing();
            }
        }
    }

    private void Start()
    {
        // 初始判断：如果目标物体一开始就不在范围内
        Collider[] colliders = Physics.OverlapBox(transform.position, transform.localScale / 2f, transform.rotation);
        targetInside = false;
        foreach (var col in colliders)
        {
            if (col.gameObject == targetObject)
            {
                targetInside = true;
                break;
            }
        }

        if (!targetInside && !hasActivated)
        {
            ActivateObjectIfMissing();
        }
    }

    private void ActivateObjectIfMissing()
    {
        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);
            hasActivated = true;
        }
    }
}
