using System;
using UnityEngine;

[Serializable]
public class CollisionConstraint : IConstraint
{
    private static readonly Collider[] s_OverlapBuffer = new Collider[8];
    private static SphereCollider s_Probe;

    private Particle m_Particle;
    private float m_Radius;
    private LayerMask m_CollisionMask;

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

        float l_Constraint = Vector3.Dot(l_Position - m_ContactPoint, m_Normal) - m_Radius;

        if (l_Constraint >= 0f)
        {
            return;
        }

        float l_InverseMass = m_Particle.InverseMass;

        if (l_InverseMass <= 0f)
        {
            return;
        }

        float l_DeltaLagrange = -l_Constraint / l_InverseMass;

        float l_NewLagrangeMultiplier = Mathf.Max(0f, m_LagrangeMultiplier + l_DeltaLagrange);

        float l_RealDeltaLagrange = l_NewLagrangeMultiplier - m_LagrangeMultiplier;

        Vector3 l_DeltaPosition = l_InverseMass * m_Normal * l_RealDeltaLagrange;

        m_Particle.SetPosition(l_Position + l_DeltaPosition);

        m_LagrangeMultiplier = l_NewLagrangeMultiplier;
    }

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
        m_ContactPoint = position - l_BestDirection * (m_Radius - l_MaxDepth);
        m_HasContact = true;

        return true;
    }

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