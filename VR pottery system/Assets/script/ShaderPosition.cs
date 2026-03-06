using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShaderPosition : MonoBehaviour
{
    public float radius = 1f;
    private void Start()
    {
        
    }
    private void Update()
    {
        Shader.SetGlobalVector("_Position",transform.position);
        Shader.SetGlobalFloat("_Radius", radius);
    }
}
