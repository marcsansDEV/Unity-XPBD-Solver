using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class TetrahedronShape : MonoBehaviour
{
    [SerializeField] private float m_Size = 2f;
    [SerializeField] private int m_Iterations = 1;
    [SerializeField] private float m_Compliance = 0f;
    [SerializeField] private float m_RestDistance = 2f;
    [Header("Particles Configuration")]
    [SerializeField] private float m_Mass = 1f;
    [SerializeField] private bool m_Static = false;
    [SerializeField] private Vector3 m_Gravity = new();
    private ConstraintsHandler m_Handler;

    private void Awake()
    {
        InitializeShape();
    }

    private void InitializeShape()
    {
        List<DistanceConstraint> l_Constraints = new();
        
        Vector3 l_Origin = transform.position;

        Vector3[] l_Vertext = new Vector3[4];

        l_Vertext[0] = new (0f,0f,0f);
        l_Vertext[1] = new (m_Size, 0, 0);
        l_Vertext[2] = new (m_Size / 2f, (Mathf.Sqrt(3f)/2f) * m_Size, 0);
        l_Vertext[3] = new (m_Size / 2f, (Mathf.Sqrt(3f)/6f) * m_Size, Mathf.Sqrt(2f/3f) * m_Size);

        Particle[] l_Particles = new Particle[4];

        for (int i = 0; i < 4; i++)
        {
            var l_GO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            l_GO.transform.position = l_Origin + l_Vertext[i];
            l_GO.name = "Particle " + i.ToString();

            l_Particles[i] = l_GO.AddComponent<Particle>();

            l_Particles[i].Initialize(m_Mass, m_Static, m_Gravity);
        }

        l_Constraints.Add(new(l_Particles[0], l_Particles[1], m_RestDistance, m_Compliance));
        l_Constraints.Add(new(l_Particles[0], l_Particles[2], m_RestDistance, m_Compliance));
        l_Constraints.Add(new(l_Particles[0], l_Particles[3], m_RestDistance, m_Compliance));
        l_Constraints.Add(new(l_Particles[1], l_Particles[2], m_RestDistance, m_Compliance));
        l_Constraints.Add(new(l_Particles[1], l_Particles[3], m_RestDistance, m_Compliance));
        l_Constraints.Add(new(l_Particles[2], l_Particles[3], m_RestDistance, m_Compliance));

        m_Handler = new(l_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
    }
}
