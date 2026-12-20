using System;
using UnityEngine;

[Serializable]
public class DistanceConstraint : IConstraint
{
    private Particle m_ParticleA;
    private Particle m_ParticleB;
    private float m_RestDistance;
    private float m_Compliance = 0f;
    private float m_LagrangeMultiplier;
 
    public Particle ParticleA => m_ParticleA;
    public Particle ParticleB => m_ParticleB;
    
    public DistanceConstraint(Particle particleA, Particle particleB, float restDistance, float compliance)
    {
        if (particleA == null || particleB == null)
            throw new ArgumentNullException("Particles cannot be null.");
        if (compliance < 0f)
            throw new ArgumentOutOfRangeException(nameof(compliance), "Compliance cannot be negative.");

        m_ParticleA = particleA;
        m_ParticleB = particleB;
        m_RestDistance = restDistance;
        m_Compliance = compliance;
    }

    public float CalculateConstraint()
    {
        return GetParticleDistance() - m_RestDistance;
    }

    private float GetParticleDistance() 
    {
        return (ParticleA.Position - ParticleB.Position).magnitude;
    }

    public void BeginStep()
    {
        m_LagrangeMultiplier = 0f;
    }

    public void Solve(float dt)
    {
        float l_WA = ParticleA.InverseMass;
        float l_WB = ParticleB.InverseMass;
        
        if (l_WA == 0 && l_WB == 0)
        {
            return;
        }

        Vector3 l_PosA = ParticleA.Position;
        Vector3 l_PosB = ParticleB.Position;

        float l_Constraint = CalculateConstraint();


        if (l_Constraint < 0.01f && l_Constraint > -0.01f) // TODO: Create a configurable variable for this
        {
            return;
        }

        Vector3 l_Normal = (l_PosA == l_PosB) ? new Vector3(1, 0, 0) : (l_PosB - l_PosA).normalized; // TODO: Change default normal from vector (1,0,0) to a phisically calculated vector 

        Vector3 l_GradA = -l_Normal;
        Vector3 l_GradB = l_Normal;

        float l_DeltaLagrange = CalculateDeltaLagrange(l_Constraint, l_WA, l_WB, dt);

        Vector3 l_DeltaPosA = l_WA * l_GradA * l_DeltaLagrange;
        Vector3 l_DeltaPosB = l_WB * l_GradB * l_DeltaLagrange;

        ParticleA.SetPosition(l_PosA + l_DeltaPosA);
        ParticleB.SetPosition(l_PosB + l_DeltaPosB);

        m_LagrangeMultiplier += l_DeltaLagrange;
    }


    private float CalculateDeltaLagrange(float constraint, float wA, float wB, float dt)
    {
        float l_AdaptedCompliance = m_Compliance / (dt * dt);

        float l_Denominator = wA + wB + l_AdaptedCompliance;

        if (l_Denominator == 0f)
            return 0f;

        float l_DeltaLagrange = 
            (-constraint - l_AdaptedCompliance * m_LagrangeMultiplier) /
               l_Denominator;

        return l_DeltaLagrange;
    }

    public void SolveVelocity() {}
}
