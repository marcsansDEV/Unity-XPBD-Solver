using System.Reflection.Metadata;
using UnityEditor;
using UnityEngine;

public class ParticleVisual : MonoBehaviour
{
    Particle m_Particle;

    public void Initialize(Particle particle)
    {
        m_Particle = particle;
    }

    public void UpdateVisual()
    {
        transform.position = m_Particle.Position;
    }

    private void OnDrawGizmos()
    {
        Handles.Label(transform.position, gameObject.name);
    }
}
