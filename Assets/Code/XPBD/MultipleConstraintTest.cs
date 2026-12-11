using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MultipleConstraintTest : MonoBehaviour
{
    [SerializeField] private List<DistanceConstraint> m_Constraints = new();
    private List<Particle> m_Particles = new();
    [SerializeField] private int m_Iterations;

    private ConstraintsHandler m_Handler;


    private void Awake()
    {
        m_Handler = new(m_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
    }
}
