using UnityEngine;

public class ConstraintTest : MonoBehaviour
{

    [SerializeField] private Particle m_ParticleA;
    [SerializeField] private Particle m_ParticleB;
    [SerializeField] private float m_Distance = 2f;
    [SerializeField] private int m_Iterations = 1;
    [SerializeField] private float m_Compliance;
    private DistanceConstraint m_DistanceConstraint;

    private void Awake()
    {
        m_DistanceConstraint = new DistanceConstraint(m_ParticleA, m_ParticleB, m_Distance, m_Compliance);
    }

    private void Update()
    {
        Debug.DrawLine(m_ParticleA.Position, m_ParticleB.Position, Color.green);
    }

    private void FixedUpdate()
    {
        m_ParticleA.UpdateGravity();
        m_ParticleB.UpdateGravity();

        m_DistanceConstraint.Solve(m_Iterations, Time.fixedDeltaTime);

        m_ParticleA.UpdateVelocity(Time.fixedDeltaTime);
        m_ParticleB.UpdateVelocity(Time.fixedDeltaTime);
        m_ParticleA.UpdateVisual();
        m_ParticleB.UpdateVisual();
    }
}
