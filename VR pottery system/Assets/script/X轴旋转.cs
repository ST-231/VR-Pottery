using UnityEngine;

public class X轴稳定旋转 : MonoBehaviour
{
    public float rotateSpeed = 90f;
    private float angleX = 0f;

    void Update()
    {
        angleX += rotateSpeed * Time.deltaTime;

        transform.localEulerAngles = new Vector3(angleX, 179.902f, -0.473f);
    }
}
