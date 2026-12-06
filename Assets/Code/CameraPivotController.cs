using UnityEngine;
using System;
public class CameraController : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float m_LerpAlpha = 0.2f; 

    private Transform m_Target;

    private void Awake()
    {
        m_Target = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (m_Target == null)
        {
            Debug.LogError("Player not found in the scene. Please ensure the player has the 'Player' tag.");
        }
    }
    void Start()
    {
        
    }

    void Update()
    {
        transform.position = Vector3.Lerp(transform.position, m_Target.position, m_LerpAlpha);
    }
}
