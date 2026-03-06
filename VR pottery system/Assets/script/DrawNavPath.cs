using UnityEngine;
using UnityEngine.AI;

public class NavPathDrawer : MonoBehaviour
{
    [Header("导航目标")]
    public Transform startPoint;      // 拖入起点
    public Transform destination;     // 拖入终点
    public float stopDistance = 1.0f; // 到达后隐藏路径
    public float lineHeight = 0.2f;   // 路径线离地高度

    private LineRenderer line;
    private NavMeshPath path;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        if (line == null)
        {
            Debug.LogError("NavPathDrawer: 缺少 LineRenderer 组件！");
        }

        path = new NavMeshPath();
    }

    void Update()
    {
        if (startPoint == null || destination == null || line == null)
        {
            return;
        }

        float distance = Vector3.Distance(startPoint.position, destination.position);
        if (distance < stopDistance)
        {
            line.positionCount = 0;
            return;
        }

        if (NavMesh.CalculatePath(startPoint.position, destination.position, NavMesh.AllAreas, path))
        {
            if (path.corners.Length > 1)
            {
                Vector3[] elevatedPoints = new Vector3[path.corners.Length];
                for (int i = 0; i < path.corners.Length; i++)
                {
                    elevatedPoints[i] = path.corners[i] + Vector3.up * lineHeight;
                }

                line.positionCount = elevatedPoints.Length;
                line.SetPositions(elevatedPoints);
            }
            else
            {
                line.positionCount = 0;
            }
        }
        else
        {
            line.positionCount = 0;
        }
    }
}
