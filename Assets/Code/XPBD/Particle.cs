using System.Runtime.InteropServices;
using UnityEngine;

public class Particle : MonoBehaviour
{
    [SerializeField]
    private float m_DebugTime = 1f;
    private float m_Time;

    [SerializeField] 
    private Vector3 m_Position;
    public Vector3 Position => m_Position;

    [SerializeField]
    private Vector3 m_Velocity = new Vector3(0, 0, 0);

    [SerializeField]
    private float m_Mass = 1f;
    [SerializeField]
    private bool m_Static = false;
    public float InverseMass => m_Static? 0f : 1f / m_Mass;

    [SerializeField]
    private Vector3 m_Gravity = new Vector3(0, -9.81f, 0); 

    void Start()
    {
        m_Position = transform.position; // We initiate it with its visual representation, for now.
    }

    private void Update()
    {
        if (m_Time == -1f)
        {
            return;
        }

        if (m_Time >= m_DebugTime)
        {
            Debug.Log("Position = " + m_Position);
            m_Time = -1f;
        }
        else
        {
            m_Time += Time.deltaTime;
        }
    }
    void FixedUpdate()
    {
        m_Velocity = m_Velocity + m_Gravity * Time.fixedDeltaTime;
        m_Position = m_Position + m_Velocity * Time.fixedDeltaTime;
        transform.position = m_Position;
    }

    public void SetPosition(Vector3 pos)
    {
        m_Position = pos;

    }
}
