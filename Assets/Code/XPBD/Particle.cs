using System;
using UnityEngine;

public class Particle
{
    private Vector3 m_Position;
    private Vector3 m_PreviousPosition;
    private Vector3 m_Velocity;
    private float m_Mass;
    private float m_InverseMass;
    private Vector3 m_Gravity;
    private bool m_IsStatic;

    // Kinematic target: where something outside the simulation wants this static particle to be.
    private Vector3 m_KinematicTarget;
    private bool m_HasKinematicTarget;
    
    public Vector3 Position => m_Position;
    public Vector3 PreviousPosition=> m_PreviousPosition;
    public Vector3 Velocity => m_Velocity;
    public float InverseMass => m_InverseMass;
    public bool IsStatic => m_IsStatic;
    
    public Particle(Vector3 position, float mass, Vector3 gravity)
    {
        m_Position = position;
        m_Gravity = gravity;
        SetMass(mass);
    }

    public void Integrate(float dt)
    {
        m_PreviousPosition = m_Position;

        if (m_IsStatic)
        {
            // Static particles ignore gravity and constraints. If they have a target, they jump to it
            // here, at the start of the step, so the constraints of this same step already see it.
            if (m_HasKinematicTarget)
            {
                m_Position = m_KinematicTarget;
            }

            return;
        }

        m_Velocity = m_Velocity + m_Gravity * dt;
        m_Position = m_PreviousPosition + m_Velocity * dt;
    }

    // Also runs for static particles: a moving anchor has a real velocity (0 if it doesn't move).
    public void UpdateVelocity(float dt)
    {
        m_Velocity = (m_Position - m_PreviousPosition) / dt;
    }

    public void SetPosition(Vector3 position)
    {
        m_Position = position;
    }

    public void SetMass(float mass)
    {
        m_Mass = Mathf.Max(0, mass);

        if (m_Mass > 0f)
        {
            m_InverseMass = 1f / mass;
            m_IsStatic = false;
        }
        else
        {
            m_InverseMass = 0f;
            m_IsStatic = true;
        }
    }

    public void SetVelocity(Vector3 velocity)
    {
        m_Velocity = velocity;
    }

    // Only has an effect on static particles. Applied on the next Integrate.
    public void SetKinematicTarget(Vector3 target)
    {
        m_KinematicTarget = target;
        m_HasKinematicTarget = true;
    }
}
