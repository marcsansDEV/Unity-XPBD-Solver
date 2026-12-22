using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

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

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Handles.Label(transform.position, gameObject.name);
    }
#endif
}
