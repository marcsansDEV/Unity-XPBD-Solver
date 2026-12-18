using System.Collections.Generic;
using System.Linq;
using Unity.AppUI.Core;
using UnityEditor;
using UnityEngine;

public class TetrahedronShape : MonoBehaviour
{
    [Header("Constraints handler")]
    [SerializeField] private int m_Iterations = 1;
    [Header("Particles Configuration")]
    [SerializeField] private float m_Mass = 1f;
    [SerializeField] private Vector3 m_Gravity = new();
    
    [Header("Distance")]
    [SerializeField] private float m_Size = 2f;
    [SerializeField] private float m_DistanceCompliance = 0f;
    [SerializeField] private float m_RestDistance = 2f;

    [Header("Volume")]
    [SerializeField] float m_RestVolume = 10f;
    [SerializeField] float m_VolumeCompliance = 0f;
    
    private ConstraintsHandler m_Handler;
    private List<ParticleVisual> m_PVisuals;

    private void Awake()
    {
        InitializeShape();
    }

    private void InitializeShape()
    {
        List<IConstraint> l_Constraints = new();
        
        Vector3 l_Origin = transform.position;

        Vector3[] l_Vertext = new Vector3[4];

        l_Vertext[0] = new (0f,0f,0f);
        l_Vertext[1] = new (m_Size, 0, 0);
        l_Vertext[2] = new (m_Size / 2f, (Mathf.Sqrt(3f)/2f) * m_Size, 0);
        l_Vertext[3] = new (m_Size / 2f, (Mathf.Sqrt(3f)/6f) * m_Size, Mathf.Sqrt(2f/3f) * m_Size);

        Particle[] l_Particles = new Particle[4];
        m_PVisuals = new();
        
        for (int i = 0; i < 4; i++)
        {
            Particle l_Particle = new Particle(l_Origin + l_Vertext[i], m_Mass, m_Gravity);
            l_Particles[i] = l_Particle;

            var l_GO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(l_GO.GetComponent<Collider>());
            
            ParticleVisual l_PVisual = l_GO.AddComponent<ParticleVisual>(); 
            l_PVisual.Initialize(l_Particle);
            l_PVisual.UpdateVisual();
            m_PVisuals.Add(l_PVisual);

            l_GO.name = "Particle " + i.ToString();
        }

        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[1], m_RestDistance+2, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[2], m_RestDistance+5, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[3], m_RestDistance+1, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[1], l_Particles[2], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[1], l_Particles[3], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[2], l_Particles[3], m_RestDistance, m_DistanceCompliance));

        l_Constraints.Add(new TetrahedronVolumeConstraint(l_Particles, m_RestVolume, m_VolumeCompliance));


        l_Particles[0].SetPosition(l_Particles[0].Position + Vector3.up * 3f);
        m_Handler = new(l_Particles.ToList(), l_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
        
        foreach (ParticleVisual pVisual in m_PVisuals)
        {
            pVisual.UpdateVisual();
        }
    }
}
