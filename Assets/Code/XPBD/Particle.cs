using System.Reflection.Metadata;
using UnityEditor;
using UnityEngine;

public class Particle : MonoBehaviour
{
    [SerializeField]
    private float m_DebugTime = 1f;
    private float m_Time;

    private Vector3 m_InitialPosition;
    private Vector3 m_Position;
    public Vector3 Position => m_Position;


    [SerializeField]
    private Vector3 m_Velocity = new Vector3(0, 0, 0);

    [SerializeField] [Min(0.01f)]
    private float m_Mass = 1f;
    
    [SerializeField]
    private bool m_Static = false;
    public float InverseMass => m_Static || m_Mass == 0f? 0f : 1f / m_Mass;

    [SerializeField]
    private Vector3 m_Gravity = new Vector3(0, -9.81f, 0); 

    void Awake()
    {
        m_Position = transform.position; // We initiate it with its visual representation, for now.
    }

    public void Initialize(float mass, bool isStatic, Vector3 gravity)
    {
        m_Mass = mass;
        m_Static = isStatic;
        m_Gravity = gravity;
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
    public void SetPosition(Vector3 pos)
    {
        m_Position = pos;
    }

    public void UpdateVelocity(float deltaTime)
    {
        m_Velocity = (m_Position - m_InitialPosition) / deltaTime;
    }

    public void UpdateGravity()
    {
        m_InitialPosition = m_Position;
        
        if (InverseMass == 0) return;
        
        m_Velocity = m_Velocity + m_Gravity * Time.fixedDeltaTime;
        m_Position = m_InitialPosition + m_Velocity * Time.fixedDeltaTime;
    }

    public void UpdateVisual()
    {
        transform.position = m_Position;
    }


    private void OnDrawGizmos()
    {
        Handles.Label(transform.position, gameObject.name);
    }
}
