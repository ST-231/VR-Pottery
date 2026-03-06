using System.Collections;
using UnityEngine;

public class StoneBowlTrigger : MonoBehaviour
{
    // 用于存储检测到的石头和碗对象的引用
    private GameObject stoneObject = null;
    private GameObject bowlObject = null;

    // 防止重复触发的标记
    private bool triggered = false;

    // 当有碰撞体进入Trigger区域时调用
    private void OnTriggerEnter(Collider other)
    {
        // 检测到 tag 为 "石头" 的物体时保存引用
        if (other.CompareTag("石头"))
        {
            stoneObject = other.gameObject;
        }
        // 检测到 tag 为 "碗" 的物体时保存引用
        else if (other.CompareTag("碗"))
        {
            bowlObject = other.gameObject;
        }

        // 当同时检测到两个物体，且尚未触发时，启动延时协程
        if (stoneObject != null && bowlObject != null && !triggered)
        {
            triggered = true;
            StartCoroutine(DelayedActions());
        }
    }

    // 可选：当物体离开 Trigger 区域时（根据实际需求决定是否重置检测状态）
    private void OnTriggerExit(Collider other)
    {
        // 如果需要重置状态，可以在这里处理
        // 例如：如果石头或者碗离开，则将对应引用设为 null
        // 但如果你希望只触发一次，则可以不做处理
    }

    // 延时 5 秒后执行相应操作的协程
    private IEnumerator DelayedActions()
    {
        // 等待 5 秒
        yield return new WaitForSeconds(5f);

        // 如果石头对象仍然存在，则销毁它
        if (stoneObject != null)
        {
            Destroy(stoneObject);
        }

        // 在碗对象的子对象中查找 tag 为 "沙子" 的物体，并激活它
        if (bowlObject != null)
        {
            // 使用 true 参数获取所有子对象（包括未激活的）
            Transform[] children = bowlObject.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.gameObject.CompareTag("沙子"))
                {
                    // 激活找到的沙子物体
                    child.gameObject.SetActive(true);
                    break;  // 如果只需要激活一个，找到后即可退出循环
                }
            }
        }
    }
}
