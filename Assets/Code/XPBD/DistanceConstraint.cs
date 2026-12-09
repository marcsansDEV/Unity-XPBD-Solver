using System;
using UnityEngine;

[Serializable]
public class DistanceConstraint
{
    private Particle m_ParticleA;
    private Particle m_ParticleB;
    private float m_RestDistance;

    public DistanceConstraint(Particle particleA, Particle particleB)
    {
        m_ParticleA = particleA;
        m_ParticleB = particleB;
        m_RestDistance = GetParticleDistance();
    }

    public DistanceConstraint(Particle particleA, Particle particleB, float restDistance)
    {
        m_ParticleA = particleA;
        m_ParticleB = particleB;
        m_RestDistance = restDistance;
    }

    public float CalculateConstraint()
    {
        return GetParticleDistance() - m_RestDistance;
    }

    private float GetParticleDistance() 
    {
        return (m_ParticleA.Position - m_ParticleB.Position).magnitude;
    }

    public void Solve()
    {
        Vector3 l_PosA = m_ParticleA.Position;
        Vector3 l_PosB = m_ParticleB.Position;
        float l_WA = m_ParticleA.InverseMass; 
        float l_WB = m_ParticleB.InverseMass;

        float l_Constraint = CalculateConstraint();

        if (Mathf.Approximately(l_Constraint, 0))
        {
            return;
        }
        
        if (l_WA == 0 && l_WB == 0)
        {
            Debug.LogError("Tried to solve a constraint on two static particles.");
            return;
        }

        Vector3 l_Normal = (l_PosA == l_PosB) ? new Vector3(1, 0, 0) : (l_PosB - l_PosA).normalized;

        Vector3 l_GradA = -l_Normal;
        Vector3 l_GradB = l_Normal;

        float l_Lagrange = -(l_Constraint / (l_WA + l_WB));

        Vector3 l_DeltaPosA = l_WA * l_GradA * l_Lagrange;
        Vector3 l_DeltaPosB = l_WB * l_GradB * l_Lagrange;

        m_ParticleA.SetPosition(l_PosA + l_DeltaPosA);
        m_ParticleB.SetPosition(l_PosB + l_DeltaPosB);
    }
}
