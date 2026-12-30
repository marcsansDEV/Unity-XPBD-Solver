using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Moves a GameObject to the position of a particle, so we can see it in the scene.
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
    // Shows the particle's name in the Scene view.
    private void OnDrawGizmos()
    {
        Handles.Label(transform.position, gameObject.name);
    }
#endif
}
