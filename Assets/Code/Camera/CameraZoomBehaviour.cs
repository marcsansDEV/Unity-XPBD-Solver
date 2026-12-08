using Unity.Mathematics;
using UnityEngine;

public class CameraZoomBehaviour : MonoBehaviour
{
    private Camera m_Camera;
    private float m_TargetSize;
    private float m_CurrentScrollVelocity;

    [SerializeField] private float m_SmoothTime = .2f;
    [SerializeField] private float m_ScrollSpeed = 2f;

    [Min(0.1f)]
    [SerializeField] private float m_MinSize = 3f;
    [Min(0.1f)]
    [SerializeField] private float m_MaxSize = 15f;

    private void Awake()
    {
        m_Camera = GetComponent<Camera>();
        
        if (m_Camera == null)
        {
            Debug.LogError($"Camera component not found. Ensure {gameObject.name} has it.");
        }

        m_TargetSize = Mathf.Clamp(m_Camera.orthographicSize, m_MinSize, m_MaxSize);
    }

    void Update()
    {
        float l_NormalizedSize = Mathf.InverseLerp(m_MinSize, m_MaxSize, m_Camera.orthographicSize);
        
        float l_AdjustedSpeed = m_ScrollSpeed * Mathf.Lerp(.5f, 1f, l_NormalizedSize);

        m_TargetSize += -Input.mouseScrollDelta.y * l_AdjustedSpeed;

        m_TargetSize = Mathf.Clamp(m_TargetSize, m_MinSize, m_MaxSize);

        float l_Size = Mathf.SmoothDamp(
            m_Camera.orthographicSize,
            m_TargetSize,
            ref m_CurrentScrollVelocity,
            m_SmoothTime
        );

        m_Camera.orthographicSize = l_Size;
    }
}
