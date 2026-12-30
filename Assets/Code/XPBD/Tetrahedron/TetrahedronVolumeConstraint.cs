using System;
using UnityEngine;

// Keeps the volume of a tetrahedron (4 particles) at a rest value: C = V - restVolume.
// V = 1/6 * (B - A) . ((C - A) x (D - A)). The volume is signed: if the tetrahedron turns
// inside out it becomes negative, and the constraint pushes it back.
[Serializable]
public class TetrahedronVolumeConstraint : IConstraint
{
    private float m_RestVolume;
    private float m_LagrangeMultiplier;
    private float m_Compliance;

    private Particle m_ParticleA;
    private Particle m_ParticleB;
    private Particle m_ParticleC;
    private Particle m_ParticleD;

    public TetrahedronVolumeConstraint(Particle[] particles, float restVolume, float compliance)
    {
        if (particles == null)
            throw new ArgumentNullException(nameof(particles));

        if (particles.Length != 4)
            throw new ArgumentException("A tetrahedron volume constraint requires exactly four particles.", nameof(particles));

        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] == null)
                throw new ArgumentException("Particles cannot be null.", nameof(particles));
        }

        if (compliance < 0f)
            throw new ArgumentOutOfRangeException(nameof(compliance), "Compliance cannot be negative.");

        m_ParticleA = particles[0];
        m_ParticleB = particles[1];
        m_ParticleC = particles[2];
        m_ParticleD = particles[3];

        m_RestVolume = restVolume;
        m_Compliance = compliance;
    }

    public void BeginStep()
    {
        m_LagrangeMultiplier = 0f;
    }

    public void Solve(float dt)
    {
        if (dt <= 0f)
            throw new ArgumentOutOfRangeException(nameof(dt), "Delta time must be greater than zero.");

        Vector3 l_PosA = m_ParticleA.Position;
        Vector3 l_PosB = m_ParticleB.Position;
        Vector3 l_PosC = m_ParticleC.Position;
        Vector3 l_PosD = m_ParticleD.Position;

        // Gradient of the volume for each particle. Each one points away from the opposite face,
        // and its size is that face's area / 3: moving a vertex away from its opposite face changes the volume fastest.
        // A's gradient is minus the sum of the others, because moving all 4 together doesn't change the volume.
        Vector3 l_GradientA = -(1f / 6f) * (
            Vector3.Cross(l_PosB - l_PosA, l_PosC - l_PosA) +
            Vector3.Cross(l_PosC - l_PosA, l_PosD - l_PosA) +
            Vector3.Cross(l_PosD - l_PosA, l_PosB - l_PosA)
        );

        Vector3 l_GradientB = (1f / 6f) *
            Vector3.Cross(l_PosC - l_PosA, l_PosD - l_PosA);

        Vector3 l_GradientC = (1f / 6f) *
            Vector3.Cross(l_PosD - l_PosA, l_PosB - l_PosA);

        Vector3 l_GradientD = (1f / 6f) *
            Vector3.Cross(l_PosB - l_PosA, l_PosC - l_PosA);

        float l_Constraint =
            CalculateVolume(l_PosA, l_PosB, l_PosC, l_PosD) - m_RestVolume;

        float l_WA = m_ParticleA.InverseMass;
        float l_WB = m_ParticleB.InverseMass;
        float l_WC = m_ParticleC.InverseMass;
        float l_WD = m_ParticleD.InverseMass;

        // Denominator of the XPBD update: sum of w * |gradient|^2 for the 4 particles.
        float l_WeightedGradientSum =
            l_WA * l_GradientA.sqrMagnitude +
            l_WB * l_GradientB.sqrMagnitude +
            l_WC * l_GradientC.sqrMagnitude +
            l_WD * l_GradientD.sqrMagnitude;

        float l_DeltaLagrange = CalculateDeltaLagrange(
            l_Constraint,
            l_WeightedGradientSum,
            dt
        );

        // Correction of each particle: delta x = w * gradient * delta lambda.
        Vector3 l_DeltaPosA = l_WA * l_GradientA * l_DeltaLagrange;
        Vector3 l_DeltaPosB = l_WB * l_GradientB * l_DeltaLagrange;
        Vector3 l_DeltaPosC = l_WC * l_GradientC * l_DeltaLagrange;
        Vector3 l_DeltaPosD = l_WD * l_GradientD * l_DeltaLagrange;

        m_ParticleA.SetPosition(l_PosA + l_DeltaPosA);
        m_ParticleB.SetPosition(l_PosB + l_DeltaPosB);
        m_ParticleC.SetPosition(l_PosC + l_DeltaPosC);
        m_ParticleD.SetPosition(l_PosD + l_DeltaPosD);

        m_LagrangeMultiplier += l_DeltaLagrange;
    }

    // Volume constraints only work on positions.
    public void SolveVelocity() {}

    // Same XPBD formula as the distance constraint, with this constraint's gradient sum:
    //   delta lambda = (-C - alphaTilde * lambda) / (sum of w * |gradient|^2 + alphaTilde),   with alphaTilde = alpha / dt^2
    private float CalculateDeltaLagrange(float constraint, float weightedGradientSum, float dt)
    {
        float l_AdaptedCompliance = m_Compliance / (dt * dt);

        float l_Denominator = weightedGradientSum + l_AdaptedCompliance;

        if (l_Denominator <= 0f)
            return 0f;

        float l_DeltaLagrange = 
            (-constraint - l_AdaptedCompliance * m_LagrangeMultiplier) /
            l_Denominator;

        return l_DeltaLagrange;
    }

    private float CalculateVolume(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float l_Volume = 
            (1f / 6f) * Vector3.Dot(
            b - a,
            Vector3.Cross(c - a, d - a)
        );

        return l_Volume;
    }
}