using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    private Camera mainCamera;

    void Start()
    {
        // 获取主相机
        mainCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (mainCamera != null)
        {
            // 朝向相机（保持物体朝向不旋转）
            transform.LookAt(mainCamera.transform);

            // 可选：如果你只想让物体绕Y轴朝向摄像机（比如2D UI面板）
            // Vector3 lookDirection = mainCamera.transform.position - transform.position;
            // lookDirection.y = 0;
            // transform.rotation = Quaternion.LookRotation(lookDirection);
        }
    }
}
