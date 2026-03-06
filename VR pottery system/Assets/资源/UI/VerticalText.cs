using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class VerticalText : BaseMeshEffect
{
    public float spacing = 1f; // 字符间距（倍数）

    public override void ModifyMesh(VertexHelper helper)
    {
        if (!IsActive())
            return;

        List<UIVertex> vertices = new List<UIVertex>();
        helper.GetUIVertexStream(vertices);

        Text text = GetComponent<Text>();
        string content = text.text;
        float fontSize = text.fontSize;
        float lineSpacing = fontSize * spacing;

        int charCount = vertices.Count / 6; // 每个字符6个顶点

        for (int i = 0; i < charCount; i++)
        {
            for (int j = 0; j < 6; j++)
            {
                int index = i * 6 + j;
                UIVertex vert = vertices[index];

                float offsetX = -((i / text.cachedTextGenerator.lineCount) * lineSpacing);
                float offsetY = -(i % text.cachedTextGenerator.lineCount) * lineSpacing;

                Vector3 pos = vert.position;
                vert.position = new Vector3(offsetX, offsetY, pos.z);
                vertices[index] = vert;
            }
        }

        helper.Clear();
        helper.AddUIVertexTriangleStream(vertices);
    }
}
