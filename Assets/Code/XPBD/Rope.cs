using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEditor.Search.Providers;
using UnityEngine;

public class Rope : MonoBehaviour
{
    [Header("Rope")]
    [SerializeField] private float m_Lenght = 5f;
    [SerializeField] private int m_Segments = 5;
    [SerializeField] private bool m_FixedToOrigin = true;
    
    [Header("Collision")]
    [SerializeField] private float m_CollisionRadius = 0.01f;
    [SerializeField] private LayerMask m_CollisionLayerMask;

    [Header("Simulation")]
    [SerializeField] private float m_Compliance = 0f;
    [SerializeField] private int m_Iterations = 10;
    [SerializeField] private Vector3 m_Gravity = new(0f, -9.81f, 0);

    private ConstraintsHandler m_Handler;
    private LineRenderer m_LineRenderer;

    private void Awake()
    {
        m_LineRenderer = GetComponent<LineRenderer>();
        m_LineRenderer.useWorldSpace = true;
        CreateRope();
    }

    private void CreateRope()
    {

        List<Particle> l_Particles = new();
        List<IConstraint> l_Constraints = new();
        
        for (int i = 0; i < m_Segments + 1; i++)
        {
            float l_Distance = Mathf.Min(m_Lenght, i * (m_Lenght / m_Segments));
            Vector3 l_Position = transform.forward * l_Distance;
            Debug.Log(l_Position);
            Particle l_Particle = new Particle(transform.position + l_Position, 1f, m_Gravity);
            l_Particles.Add(l_Particle);

            if (i > 0)
            {
                DistanceConstraint l_DistanceConstraint = new DistanceConstraint(l_Particles[i - 1], l_Particles[i], m_Lenght / m_Segments, m_Compliance);
                l_Constraints.Add(l_DistanceConstraint);
            }
        }

        foreach (Particle particle in l_Particles)
        {
            CollisionConstraint l_CollisionConstraint = new CollisionConstraint(particle, m_CollisionRadius, m_CollisionLayerMask);
            l_Constraints.Add(l_CollisionConstraint);
        }

        if (m_FixedToOrigin)
        {
            l_Particles[0].SetMass(0f);
        }

        m_Handler = new ConstraintsHandler(l_Particles, l_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
    }

    private void Update()
    {
        UpdateRendering();
    }

    private void UpdateRendering()
    {
        if (m_Handler == null || m_LineRenderer == null) 
            return;

        Vector3[] l_Positions = new Vector3[m_Segments + 1];

        for (int i = 0; i < m_Segments + 1; i++)
        {
            l_Positions[i] = m_Handler.Particles[i].Position;
        }

        m_LineRenderer.positionCount = m_Segments + 1;
        m_LineRenderer.SetPositions(l_Positions);
    }
}
