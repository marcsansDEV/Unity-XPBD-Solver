using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Demo: a tetrahedron made of 4 particles, 6 distance constraints (one per edge) and 1 volume constraint.
// Note: the rest values come from the inspector, not from the shape. If m_RestDistance and m_RestVolume
// don't match each other (a regular tetrahedron with edge 2 has a volume of about 0.94),
// the constraints can't all be satisfied and they fight.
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

        // Regular tetrahedron with edge m_Size: an equilateral triangle as the base and a vertex above its center.
        l_Vertext[0] = new (0f,0f,0f);
        l_Vertext[1] = new (m_Size, 0, 0);
        l_Vertext[2] = new (m_Size / 2f, (Mathf.Sqrt(3f)/2f) * m_Size, 0);
        l_Vertext[3] = new (m_Size / 2f, (Mathf.Sqrt(3f)/6f) * m_Size, Mathf.Sqrt(2f/3f) * m_Size);


        Particle[] l_Particles = new Particle[l_Vertext.Length];
        m_PVisuals = new();
        
        for (int i = 0; i < l_Vertext.Length; i++)
        {
            Particle l_Particle = new Particle(l_Origin + l_Vertext[i], m_Mass, m_Gravity);
            l_Particles[i] = l_Particle;

            var l_GO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            // One sphere per particle, just to see it. The collider is removed: Unity's physics isn't used here.
            Destroy(l_GO.GetComponent<Collider>());
            
            ParticleVisual l_PVisual = l_GO.AddComponent<ParticleVisual>(); 
            l_PVisual.Initialize(l_Particle);
            l_PVisual.UpdateVisual();
            m_PVisuals.Add(l_PVisual);

            l_GO.name = "Particle " + i.ToString();
        }

        // One distance constraint per edge.
        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[1], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[2], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[0], l_Particles[3], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[1], l_Particles[2], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[1], l_Particles[3], m_RestDistance, m_DistanceCompliance));
        l_Constraints.Add(new DistanceConstraint(l_Particles[2], l_Particles[3], m_RestDistance, m_DistanceCompliance));

        l_Constraints.Add(new TetrahedronVolumeConstraint(l_Particles, m_RestVolume, m_VolumeCompliance));

        m_Handler = new(l_Particles.ToList(), l_Constraints);
    }

    // Steps the simulation and moves the spheres to their particles.
    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
        
        foreach (ParticleVisual pVisual in m_PVisuals)
        {
            pVisual.UpdateVisual();
        }
    }
}
