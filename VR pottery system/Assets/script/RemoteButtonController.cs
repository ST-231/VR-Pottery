using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events; // 用于触发自定义事件

public class RemoteButtonController : MonoBehaviour
{
    [Header("目标按钮设置")]
    public Button targetButton; // 将要通过Inspector拖入需要触发的按钮

    [Header("触发方式")]
    public bool triggerOnStart = false; // 游戏启动时自动触发
    public KeyCode debugKey = KeyCode.None; // 用键盘按键测试触发（可选）

    [Header("事件延迟")]
    public float delaySeconds = 0f; // 延迟触发时间

    void Start()
    {
        // 游戏启动时触发（可选）
        if (triggerOnStart)
        {
            TriggerButtonWithDelay();
        }
    }

    void Update()
    {
        // 用键盘按键测试触发（可选）
        if (Input.GetKeyDown(debugKey))
        {
            TriggerButtonWithDelay();
        }
    }

    // === 核心方法：触发按钮 ===
    public void TriggerButtonWithDelay()
    {
        if (targetButton != null)
        {
            if (delaySeconds > 0)
            {
                Invoke("ExecuteButtonClick", delaySeconds);
            }
            else
            {
                ExecuteButtonClick();
            }
        }
        else
        {
            Debug.LogError("未指定目标按钮！", this);
        }
    }

    private void ExecuteButtonClick()
    {
        // 触发按钮的点击事件
        targetButton.onClick.Invoke();

        // 可选：播放按钮动画
        if (targetButton.TryGetComponent<Animator>(out var anim))
        {
            anim.Play("Press");
        }

        Debug.Log($"已远程触发按钮: {targetButton.name}");
    }

    // === 其他触发方式示例 ===
    // 通过碰撞体触发（需挂载Collider）
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Activator"))
        {
            TriggerButtonWithDelay();
        }
    }
}