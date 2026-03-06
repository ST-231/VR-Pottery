using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

public class ObjectInteractionController : MonoBehaviour
{
    public XRGrabInteractable grabInteractable; // XRGrabInteractable 组件
    public Rigidbody rb; // Rigidbody 组件
    public GameObject uiPanel; // 完整的 UI 面板
    public Text progressText; // 显示进度的 UI 文本
    public string pickaxeTag = "Pickaxe"; // 镐子的标签

    private int hitCount = 0; // 计数器
    private int maxHits = 3; // 最大计数

    void Start()
    {
        // 初始禁用 XRGrabInteractable 组件
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }

        // 将 Rigidbody 设置为运动学模式
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        // 显示 UI 面板并初始化进度文本
        if (uiPanel != null)
        {
            uiPanel.SetActive(true);
        }
        UpdateProgressText();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // 检测碰撞的对象是否是镐子
        if (collision.gameObject.CompareTag(pickaxeTag))
        {
            hitCount++;
            UpdateProgressText();

            if (hitCount >= maxHits)
            {
                EnableGrabbing();
            }
        }
    }

    void UpdateProgressText()
    {
        if (progressText != null)
        {
            progressText.text = $"{hitCount}/{maxHits}";
        }
    }

    void EnableGrabbing()
    {
        // 激活 XRGrabInteractable 组件
        if (grabInteractable != null)
        {
            grabInteractable.enabled = true;
        }

        // 将 Rigidbody 设置为非运动学模式
        if (rb != null)
        {
            rb.isKinematic = false;
        }

        // 隐藏整个 UI 面板
        if (uiPanel != null)
        {
            uiPanel.SetActive(false);
        }
    }
}
