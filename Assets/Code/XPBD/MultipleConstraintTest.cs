using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MultipleConstraintTest : MonoBehaviour
{
    [SerializeField] private List<IConstraint> m_Constraints = new();
    [SerializeField] private int m_Iterations;

    private ConstraintsHandler m_Handler;


    private void Awake()
    {
        m_Handler = new(new List<Particle>(), m_Constraints);
    }

    private void FixedUpdate()
    {
        m_Handler.UpdateConstraints(m_Iterations, Time.fixedDeltaTime);
    }
}
