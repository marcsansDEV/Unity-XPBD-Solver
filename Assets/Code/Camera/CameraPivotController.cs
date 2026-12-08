using UnityEngine;
using System;
public class CameraPivotController : MonoBehaviour
{
    private Transform m_Target;
    private Camera m_Camera;

    [Range(0f, 1f)] [SerializeField] 
    private float m_LerpAlpha = 0.2f;

    [SerializeField]
    private Vector2 m_PivotOffsetXZ;
    
    private void Awake()
    {
        m_Target = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (m_Target == null)
        {
            Debug.LogError("Player not found in the scene. Please ensure the player has the 'Player' tag.");
            return;
        }

        m_Camera = GetComponentInChildren<Camera>();

        if (m_Camera == null)
        {
            Debug.LogError($"Camera not found in children. Please ensure a camera is attached to this object: {this.gameObject.name}");
            return;
        }

    }
    void Start()
    {
        
    }

    void Update()
    {
        transform.position = Vector3.Lerp(transform.position, m_Target.position + (Vector3)m_PivotOffsetXZ, m_LerpAlpha);
    }
}
