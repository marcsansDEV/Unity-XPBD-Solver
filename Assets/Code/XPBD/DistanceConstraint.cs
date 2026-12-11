using System;
using UnityEngine;

[Serializable]
public class DistanceConstraint
{
    private Particle m_ParticleA;
    private Particle m_ParticleB;
    private float m_RestDistance;
    private float m_Compliance = 0f;
    private float m_LagrangeMultiplier;

    public DistanceConstraint(Particle particleA, Particle particleB, float compliance = 0f)
    {
        m_ParticleA = particleA;
        m_ParticleB = particleB;
        m_RestDistance = GetParticleDistance();
        m_Compliance = compliance;

    }

    public DistanceConstraint(Particle particleA, Particle particleB, float restDistance, float compliance = 0f)
    {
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
        return (m_ParticleA.Position - m_ParticleB.Position).magnitude;
    }

    public void Solve(int iterations, float deltaTime)
    {
        m_LagrangeMultiplier = 0f;
        
        float l_WA = m_ParticleA.InverseMass;
        float l_WB = m_ParticleB.InverseMass;
        
        if (l_WA == 0 && l_WB == 0)
        {
            Debug.LogError("Tried to solve a constraint on two static particles.");
            return;
        
        }
        
        for (int i = 1; i <= iterations; i++)
        {
            Vector3 l_PosA = m_ParticleA.Position;
            Vector3 l_PosB = m_ParticleB.Position;

            float l_Constraint = CalculateConstraint();

            if (l_Constraint < 0.01f && l_Constraint > -0.01f)
            {
                break;
            }

            Debug.Log("iterating");
            Vector3 l_Normal = (l_PosA == l_PosB) ? new Vector3(1, 0, 0) : (l_PosB - l_PosA).normalized;

            Vector3 l_GradA = -l_Normal;
            Vector3 l_GradB = l_Normal;

            float l_DeltaLagrange = GetXPBDLagrange(l_Constraint, l_WA, l_WB, deltaTime);

            Vector3 l_DeltaPosA = l_WA * l_GradA * l_DeltaLagrange;
            Vector3 l_DeltaPosB = l_WB * l_GradB * l_DeltaLagrange;

            Debug.Log(l_DeltaPosB + l_PosB);

            m_ParticleA.SetPosition(l_PosA + l_DeltaPosA);
            m_ParticleB.SetPosition(l_PosB + l_DeltaPosB);

            m_LagrangeMultiplier += l_DeltaLagrange;
        }
    }


    private float GetXPBDLagrange(float constraint, float wA, float wB, float deltaTime)
    {
        var l_AdaptedCompliance = m_Compliance / (deltaTime * deltaTime);
        return (-constraint - (l_AdaptedCompliance * m_LagrangeMultiplier))
               / (wA + wB + l_AdaptedCompliance);
    }
}
