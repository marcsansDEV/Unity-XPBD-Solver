using System;
using UnityEngine;

// Keeps a particle outside the colliders of the scene.
// Unity only finds the contact (point and normal) with SphereCast / OverlapSphere / ComputePenetration.
// The response is done by the solver, like any other constraint.
// It's an inequality: C = distance to the surface - radius >= 0. It can push the particle out, never pull it in.
[Serializable]
public class CollisionConstraint : IConstraint
{
    // Shared buffer so the overlap check doesn't allocate memory every step.
    private static readonly Collider[] s_OverlapBuffer = new Collider[8];
    // Hidden sphere collider, only used as the "shape" of the particle for ComputePenetration.
    private static SphereCollider s_Probe;

    private Particle m_Particle;
    private float m_Radius;
    private LayerMask m_CollisionMask;

    // Contact found in BeginStep: a point on the surface and its normal (pointing out of the collider).
    // Solve treats it as a plane.
    private Vector3 m_ContactPoint;
    private Vector3 m_Normal;

    private float m_LagrangeMultiplier;
    private bool m_HasContact;

    public CollisionConstraint(Particle particle, float radius, LayerMask collisionMask)
    {
        m_Particle = particle;
        m_Radius = radius;
        m_CollisionMask = collisionMask;
    }

    // Finds the contact once per step, before the solver. Two cases:
    // 1. The particle crossed a surface during this step: a sweep from its previous to its predicted position finds it.
    // 2. The particle was already inside a collider: SphereCast doesn't detect what starts inside, so we check overlaps.
    public void BeginStep()
    {
        m_LagrangeMultiplier = 0f;
        m_HasContact = false;

        Vector3 l_CurrentPosition = m_Particle.Position;
        Vector3 l_PreviousPosition = m_Particle.PreviousPosition;

        if (TrySweep(l_PreviousPosition, l_CurrentPosition))
        {
            return;
        }

        TryResolveOverlap(l_CurrentPosition);
    }

    public void Solve(float dt)
    {
        if (!m_HasContact)
        {
            return;
        }

        Vector3 l_Position = m_Particle.Position;

        // Distance from the particle to the contact plane, minus its radius. Negative = penetrating.
        float l_Constraint = Vector3.Dot(l_Position - m_ContactPoint, m_Normal) - m_Radius;

        // Outside the surface: the constraint is already satisfied.
        if (l_Constraint >= 0f)
        {
            return;
        }

        float l_InverseMass = m_Particle.InverseMass;

        // Static particles don't get pushed.
        if (l_InverseMass <= 0f)
        {
            return;
        }

        // Same idea as the XPBD update, with compliance 0 (contacts are rigid).
        float l_DeltaLagrange = -l_Constraint / l_InverseMass;

        // Lambda can't go below 0: that would mean the surface pulls the particle in.
        // We clamp the accumulated lambda and only apply the change that is really allowed.
        float l_NewLagrangeMultiplier = Mathf.Max(0f, m_LagrangeMultiplier + l_DeltaLagrange);

        float l_RealDeltaLagrange = l_NewLagrangeMultiplier - m_LagrangeMultiplier;

        Vector3 l_DeltaPosition = l_InverseMass * m_Normal * l_RealDeltaLagrange;

        m_Particle.SetPosition(l_Position + l_DeltaPosition);

        m_LagrangeMultiplier = l_NewLagrangeMultiplier;
    }

    // Removes the velocity going into the surface (no bounce). The velocity along the surface stays,
    // because there is no friction yet.
    public void SolveVelocity()
    {
        if (!m_HasContact)
        {
            return;
        }

        Vector3 l_Velocity = m_Particle.Velocity;

        float l_NormalVelocity = Vector3.Dot(l_Velocity, m_Normal);

        if (l_NormalVelocity < 0f)
        {
            l_Velocity -= l_NormalVelocity * m_Normal;

            m_Particle.SetVelocity(l_Velocity);
        }
    }

    // Casts a sphere from where the particle was to where it wants to go this step.
    private bool TrySweep(Vector3 previousPosition, Vector3 currentPosition)
    {
        Vector3 l_Movement = currentPosition - previousPosition;
        float l_Distance = l_Movement.magnitude;

        if (l_Distance <= Mathf.Epsilon)
        {
            return false;
        }

        Vector3 l_Direction = l_Movement / l_Distance;

        bool l_HitDetected = Physics.SphereCast(previousPosition, m_Radius, l_Direction, out RaycastHit l_Hit, l_Distance, m_CollisionMask, QueryTriggerInteraction.Ignore);

        if (!l_HitDetected)
        {
            return false;
        }

        m_ContactPoint = l_Hit.point;
        m_Normal = l_Hit.normal;
        m_HasContact = true;

        return true;
    }

    // The particle is already inside one or more colliders: we use the deepest penetration as the contact.
    private bool TryResolveOverlap(Vector3 position)
    {
        int l_OverlapCount = Physics.OverlapSphereNonAlloc(position, m_Radius, s_OverlapBuffer, m_CollisionMask, QueryTriggerInteraction.Ignore);

        if (l_OverlapCount == 0)
        {
            return false;
        }

        SphereCollider l_Probe = GetProbe();
        l_Probe.radius = m_Radius;

        float l_MaxDepth = 0f;
        Vector3 l_BestDirection = Vector3.zero;

        for (int i = 0; i < l_OverlapCount; i++)
        {
            Collider l_Other = s_OverlapBuffer[i];
            Transform l_OtherTransform = l_Other.transform;

            bool l_IsPenetrating = Physics.ComputePenetration(l_Probe, position, Quaternion.identity, l_Other, l_OtherTransform.position, l_OtherTransform.rotation, out Vector3 l_Direction, out float l_Depth);

            if (l_IsPenetrating && l_Depth > l_MaxDepth)
            {
                l_MaxDepth = l_Depth;
                l_BestDirection = l_Direction;
            }
        }

        if (l_MaxDepth <= 0f)
        {
            return false;
        }

        m_Normal = l_BestDirection;
        // Point on the surface, so Solve can use it as a plane, the same way as a sweep hit.
        m_ContactPoint = position - l_BestDirection * (m_Radius - l_MaxDepth);
        m_HasContact = true;

        return true;
    }

    // Created once, hidden, and shared by every collision constraint.
    private static SphereCollider GetProbe()
    {
        if (s_Probe != null)
        {
            return s_Probe;
        }

        GameObject l_ProbeObject = new GameObject("XPBD_CollisionProbe");
        l_ProbeObject.hideFlags = HideFlags.HideAndDontSave;

        s_Probe = l_ProbeObject.AddComponent<SphereCollider>();
        s_Probe.isTrigger = true;
        s_Probe.center = Vector3.zero;

        return s_Probe;
    }
}