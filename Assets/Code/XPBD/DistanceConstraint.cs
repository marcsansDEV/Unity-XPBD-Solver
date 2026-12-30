using System;
using UnityEngine;

// Keeps two particles at a rest distance: C = |A - B| - restDistance.
// With compliance 0 it's a rigid link. With compliance > 0 it can stretch, like a spring.
[Serializable]
public class DistanceConstraint : IConstraint
{
    private Particle m_ParticleA;
    private Particle m_ParticleB;
    private float m_RestDistance;
    // Compliance (alpha) = 1 / stiffness. How much the constraint gives in to a force.
    private float m_Compliance = 0f;
    // Lagrange multiplier (lambda): the total correction this constraint has applied during the current step.
    // XPBD needs it so the compliance works the same no matter how many iterations we do.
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

    // C: how far the particles are from their rest distance (positive = stretched, negative = compressed).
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
        
        // Both particles static: nothing can move.
        if (l_WA == 0 && l_WB == 0)
        {
            return;
        }

        Vector3 l_PosA = ParticleA.Position;
        Vector3 l_PosB = ParticleB.Position;

        float l_Constraint = CalculateConstraint();

        // Gradient of C: the direction that changes the distance fastest, which is along the line A -> B.
        // A and B get opposite directions, so they move towards or away from each other.
        Vector3 l_Normal = (l_PosA == l_PosB) ? new Vector3(1, 0, 0) : (l_PosB - l_PosA).normalized; // TODO: Change default normal from vector (1,0,0) to a physically calculated vector 

        Vector3 l_GradA = -l_Normal;
        Vector3 l_GradB = l_Normal;

        float l_DeltaLagrange = CalculateDeltaLagrange(l_Constraint, l_WA, l_WB, dt);

        // Correction of each particle: delta x = w * gradient * delta lambda.
        // The lighter particle (bigger inverse mass) moves more. A static one (w = 0) doesn't move.
        Vector3 l_DeltaPosA = l_WA * l_GradA * l_DeltaLagrange;
        Vector3 l_DeltaPosB = l_WB * l_GradB * l_DeltaLagrange;

        ParticleA.SetPosition(l_PosA + l_DeltaPosA);
        ParticleB.SetPosition(l_PosB + l_DeltaPosB);

        m_LagrangeMultiplier += l_DeltaLagrange;
    }


    // The XPBD update:
    //   delta lambda = (-C - alphaTilde * lambda) / (wA + wB + alphaTilde),   with alphaTilde = alpha / dt^2
    // With compliance 0 it becomes plain PBD: move the particles just enough to make C = 0.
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

    // Distance constraints only work on positions.
    public void SolveVelocity() {}
}
