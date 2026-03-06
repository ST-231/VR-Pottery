// PotteryRotator.cs
using UnityEngine;

public class PotteryRotator : MonoBehaviour
{
    public float rotationSpeed = 30.0f; // 每秒旋转度数，确保这是 public

    void FixedUpdate()
    {
        transform.Rotate(Vector3.up, rotationSpeed * Time.fixedDeltaTime);
    }
}