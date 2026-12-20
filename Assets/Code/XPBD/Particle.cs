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

        if (m_IsStatic) return;

        m_Velocity = m_Velocity + m_Gravity * dt;
        m_Position = m_PreviousPosition + m_Velocity * dt;
    }

    public void UpdateVelocity(float dt)
    {
        if (m_IsStatic) return;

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
}
