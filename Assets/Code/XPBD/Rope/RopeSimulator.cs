using System.Collections.Generic;
using UnityEngine;

public class RopeSimulator : MonoBehaviour
{

    [Header("Configuration")]
    [SerializeField] private float m_Length = 5f;
    [SerializeField] private int m_Segments = 5;
    [SerializeField] private bool m_FixedToStart = true;
    [SerializeField] private bool m_FixedToEnd = true;

    [Header("Collision")]
    [SerializeField] private float m_CollisionRadius = 0.01f;
    [SerializeField] private LayerMask m_CollisionLayerMask;

    [Header("Simulation")]
    [SerializeField] private float m_Compliance = 0f;
    [SerializeField] private int m_Iterations = 10;
    [SerializeField] private Vector3 m_Gravity = new(0f, -9.81f, 0);

    [Header("References")]
    [SerializeField] private Transform m_StartPoint;
    [SerializeField] private Transform m_EndPoint;
    
    private ConstraintsHandler m_Handler;
    private List<Vector3> m_RopePositions;
    

    private void Awake()
    {
        CreateRope();
        m_RopePositions = new();
    }

    private void CreateRope()
    {
        List<Particle> l_Particles = new();
        List<IConstraint> l_Constraints = new();

        
        for (int i = 0; i < m_Segments + 1; i++)
        {
            float l_Distance = Mathf.Min(m_Length, i * (m_Length / m_Segments));
            Vector3 l_Position = transform.forward * l_Distance;
            Debug.Log(l_Position);
            Particle l_Particle = new Particle(transform.position + l_Position, 1f, m_Gravity);
            l_Particles.Add(l_Particle);

            if (i > 0)
            {
                DistanceConstraint l_DistanceConstraint = new DistanceConstraint(l_Particles[i - 1], l_Particles[i], m_Length / m_Segments, m_Compliance);
                l_Constraints.Add(l_DistanceConstraint);
            }
        }

        foreach (Particle particle in l_Particles)
        {
            CollisionConstraint l_CollisionConstraint = new CollisionConstraint(particle, m_CollisionRadius, m_CollisionLayerMask);
            l_Constraints.Add(l_CollisionConstraint);
        }

        if (m_FixedToStart)
        {
            l_Particles[0].SetMass(0f);
        }

        m_Handler = new ConstraintsHandler(l_Particles, l_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
    }

    public Vector3[] GetRopePositions()
    {
        if (m_Handler == null || m_Handler.Particles == null)
            return null;

        m_RopePositions.Clear();

        for (int i = 0; i < m_Handler.Particles.Count; i++)
        {
            m_RopePositions[i] = m_Handler.Particles[i].Position;
        }

        return m_RopePositions.ToArray();
    }


    private void OnDrawGizmos()
    {
        
    }
}
