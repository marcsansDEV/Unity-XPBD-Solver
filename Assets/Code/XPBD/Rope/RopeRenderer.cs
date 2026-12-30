using UnityEngine;

// Draws the rope with a LineRenderer. It only reads the positions from RopeSimulator,
// so the simulation doesn't depend on how the rope is drawn.
[RequireComponent(typeof(RopeSimulator))]
[RequireComponent(typeof(LineRenderer))]
public class RopeRenderer : MonoBehaviour
{
    private RopeSimulator m_RopeSimulator;
    private LineRenderer m_LineRenderer;
    
    private void Awake()
    {
        m_RopeSimulator = GetComponent<RopeSimulator>();
        
        m_LineRenderer = GetComponent<LineRenderer>();
        m_LineRenderer.useWorldSpace = true;
    }
    
    // LateUpdate runs after every Update, so the simulator has already stepped this frame.
    private void LateUpdate()
    {
        if (m_RopeSimulator == null || m_LineRenderer == null)
            return;

        Vector3[] l_RopePositions = m_RopeSimulator.GetRopePositions();
        
        if (l_RopePositions == null)
            return;
        
        m_LineRenderer.positionCount = l_RopePositions.Length;
        m_LineRenderer.SetPositions(l_RopePositions);
    }
}
