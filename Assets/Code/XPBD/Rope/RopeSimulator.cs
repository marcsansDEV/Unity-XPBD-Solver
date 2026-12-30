using System.Collections.Generic;
using UnityEngine;

public enum RopeLayout
{
    // Rope creates from Start Point towards its forward, with the indicated Length
    Straight,

    // Rope creates hanging between Start Point and End Point, taking on account the indicated Length and bending towards gravity's direction.
    BetweenPoints
}

public class RopeSimulator : MonoBehaviour
{
    private const float k_LenghtTolerance = 0.001f;
    private const int k_BisectionIterations = 24;
    private const int k_CurveSamples = 64;
    private const float k_RopeMass = 10f;


    [Header("Configuration")]
    [SerializeField] private RopeLayout m_Layout = RopeLayout.Straight;
    [SerializeField] private float m_Length = 5f;
    [SerializeField] private int m_Segments = 5;
    [SerializeField] private bool m_FixedToStart = true;
    [SerializeField] private bool m_FixedToEnd = true;

    [Header("Collision")]
    [SerializeField] private float m_CollisionRadius = 0.01f;
    [SerializeField] private LayerMask m_CollisionLayerMask;

    [Header("Simulation")]
    [SerializeField] private float m_Compliance = 0f;
    [SerializeField] private int m_Iterations = 10;
    [SerializeField] private Vector3 m_Gravity = new(0f, -9.81f, 0);

    [Header("Time Step")]
    // Simulation time advanced by each solver step, in seconds (1/120 = 120 steps per second).
    [SerializeField] private float m_TimeStep = 1f / 120f;
    // Safety limit: if a frame takes too long, we stop catching up instead of freezing the game.
    [SerializeField] private int m_MaxStepsPerFrame = 8;

    [Header("References")]
    [SerializeField] private Transform m_StartPoint;
    [SerializeField] private Transform m_EndPoint;

    [Header("Editor Preview")]
    [SerializeField] private float m_GizmoParticleRadius = 0.05f;
    
    private ConstraintsHandler m_Handler;
    private Vector3[] m_RopePositions = new Vector3[0];
    private Vector3[] m_CurveSamples = new Vector3[k_CurveSamples + 1];
    private Vector3[] m_PreviewPositions;
    private float m_TimeAccumulator;

    // Anchor positions used in the last simulated step. Each frame the anchors move from here
    // to the current Transform position, spread over the steps of that frame.
    private Vector3 m_PreviousStartTarget;
    private Vector3 m_PreviousEndTarget;

    // The end only follows End Point if it was created there (BetweenPoints). In Straight mode a fixed end stays where it was created.
    private bool EndFollowsEndPoint => m_Layout == RopeLayout.BetweenPoints && m_EndPoint != null;

    private void Awake()
    {
        CreateRope();
    }
    // The simulation runs with its own fixed time step, independent from Unity's fixedDeltaTime.
    // Every frame we add the real elapsed time and run as many steps of m_TimeStep as fit in it.
    private void Update()
    {
        m_TimeAccumulator += Time.deltaTime;

        // How many steps fit in the accumulated time this frame (capped by the safety limit).
        int l_StepsToRun = Mathf.FloorToInt(m_TimeAccumulator / m_TimeStep);
        l_StepsToRun = Mathf.Min(l_StepsToRun, m_MaxStepsPerFrame);

        if (l_StepsToRun <= 0)
        {
            return;
        }

        Vector3 l_CurrentStartTarget = GetStartPosition();
        Vector3 l_CurrentEndTarget = GetEndAnchorPosition();

        for (int i = 0; i < l_StepsToRun; i++)
        {
            // Progress of this step inside the frame: the last step reaches the current Transform position.
            float l_Progress = (i + 1f) / l_StepsToRun;

            UpdateAnchorTargets(l_CurrentStartTarget, l_CurrentEndTarget, l_Progress);

            m_Handler.UpdateConstraints(m_Iterations, m_TimeStep);

            m_TimeAccumulator -= m_TimeStep;
        }

        m_PreviousStartTarget = l_CurrentStartTarget;
        m_PreviousEndTarget = l_CurrentEndTarget;

        // We hit the limit: drop the time we couldn't simulate so it doesn't pile up frame after frame.
        if (l_StepsToRun >= m_MaxStepsPerFrame)
        {
            m_TimeAccumulator = 0f;
        }
    }

    // Moves the fixed particles towards their Transforms. Without interpolation, an anchor would jump
    // the whole frame's movement in the first step and stay still in the others, which looks jerky.
    private void UpdateAnchorTargets(Vector3 currentStartTarget, Vector3 currentEndTarget, float progress)
    {
        List<Particle> l_Particles = m_Handler.Particles;

        if (m_FixedToStart)
        {
            Vector3 l_StartTarget = Vector3.Lerp(m_PreviousStartTarget, currentStartTarget, progress);
            l_Particles[0].SetKinematicTarget(l_StartTarget);
        }

        if (m_FixedToEnd && EndFollowsEndPoint)
        {
            Vector3 l_EndTarget = Vector3.Lerp(m_PreviousEndTarget, currentEndTarget, progress);
            l_Particles[l_Particles.Count - 1].SetKinematicTarget(l_EndTarget);
        }
    }

    private Vector3 GetEndAnchorPosition()
    {
        if (EndFollowsEndPoint)
        {
            return m_EndPoint.position;
        }

        return m_PreviousEndTarget;
    }

    private void CreateRope()
    {

        int l_ParticleCount = m_Segments + 1;

        Vector3[] l_InitialPositions = new Vector3[l_ParticleCount];

        bool l_IsValid = ComputeInitialPositions(l_InitialPositions);

        if (!l_IsValid)
        {
            Debug.LogWarning($"{name}: the lenght of the rope is less than the distance between Start Point and End Point. The simulation will straight it.", this);
        }
        
        List<IConstraint> l_Constraints = new();
        List<Particle> l_Particles = new();

        float l_RestDistance = m_Length / m_Segments;
        float l_ParticleMass = k_RopeMass / l_ParticleCount;
        float l_SegmentCompliance = m_Compliance / m_Segments;

        for (int i = 0; i < l_ParticleCount; i++)
        {
            Particle l_Particle = new Particle(l_InitialPositions[i], l_ParticleMass, m_Gravity);
            l_Particles.Add(l_Particle);

            if (i > 0)
            {
                DistanceConstraint l_DistanceConstraint = new DistanceConstraint(l_Particles[i - 1], l_Particles[i], l_RestDistance, l_SegmentCompliance);
                l_Constraints.Add(l_DistanceConstraint);
            }
        }

        foreach (Particle l_Particle in l_Particles)
        {
            CollisionConstraint l_CollisionConstraint = new CollisionConstraint(l_Particle, m_CollisionRadius, m_CollisionLayerMask);
            l_Constraints.Add(l_CollisionConstraint);
        }

        if (m_FixedToStart)
        {
            l_Particles[0].SetMass(0f);
        }

        if (m_FixedToEnd)
        {
            l_Particles[l_Particles.Count - 1].SetMass(0f);
        }

        m_Handler = new ConstraintsHandler(l_Particles, l_Constraints);
        m_RopePositions = new Vector3[l_Particles.Count];

        // The anchors start where their particles were created.
        m_PreviousStartTarget = l_Particles[0].Position;
        m_PreviousEndTarget = l_Particles[l_Particles.Count - 1].Position;
    }

    private bool ComputeInitialPositions(Vector3[] result)
    {
        bool l_UseBetweenPoints = m_Layout == RopeLayout.BetweenPoints && m_EndPoint != null;

        if (l_UseBetweenPoints)
        {
            return ComputeHangingPositions(result);
        }

        ComputeStraightPositions(result);

        return true;
    }
    
    private void ComputeStraightPositions(Vector3[] result)
    {
        Vector3 l_Start = GetStartPosition();
        Vector3 l_Direction = GetStraightDirection();

        float l_SegmentsLenght = m_Length / (result.Length - 1);

        for (int i = 0; i < result.Length; i++)
        {
            result[i] = l_Start + (l_Direction * (l_SegmentsLenght * i)); 
        }
    }

    private bool ComputeHangingPositions(Vector3[] result)
    {
        Vector3 l_Start = GetStartPosition();
        Vector3 l_End = m_EndPoint.position;

        Vector3 l_Chord = l_End - l_Start;
        float l_ChordLength = l_Chord.magnitude;

        // Start and End are on the same spot: there isn't a line to use as reference. We create a straight rope.
        if (l_ChordLength <= Mathf.Epsilon)
        {
            ComputeStraightPositions(result);
            return true;
        }

        // Rope doesn't reach (or almost doesn't): we distribute it on a straight line between the points.
        if (m_Length <= l_ChordLength)
        {
            ComputeLinePositions(l_Start, l_End, result);

            bool l_ReachesEnd = m_Length >= l_ChordLength - k_LenghtTolerance;
            return l_ReachesEnd;
        }

        Vector3 l_ChordDir = l_Chord / l_ChordLength;
        Vector3 l_SagDir = GetSagDirection(l_ChordDir);

        if (l_SagDir == Vector3.zero)
        {
            ComputeLinePositions(l_Start, l_End, result);
            return true;
        }

        float l_Sag = FindSagForLenght(l_Start, l_End, l_SagDir);

        SampleCurve(l_Start, l_End, l_SagDir, l_Sag, m_CurveSamples);
        ResampleByArcLength(m_CurveSamples, result);

        return true;
    }
    
    private void ComputeLinePositions(Vector3 start, Vector3 end, Vector3[] result)
    {
        for (int i = 0; i < result.Length; i++)
        {
            float l_T = (float)i / (result.Length - 1);
            result[i] = Vector3.Lerp(start, end, l_T);
        }
    }

    private Vector3 GetStartPosition()
    {
        if (m_StartPoint != null)
        {
            return m_StartPoint.position;
        }

        return transform.position;
    }

    private Vector3 GetStraightDirection()
    {
        if (m_StartPoint != null)
        {
            return m_StartPoint.forward;
        }

        return transform.forward;
    }

    private void SampleCurve(Vector3 start, Vector3 end, Vector3 sagDir, float sag, Vector3[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            float l_T = (float)i / (samples.Length - 1);
            samples[i] = EvaluateCurve(start, end, sagDir, sag, l_T);
        }
    }
    
    private void ResampleByArcLength(Vector3[] samples, Vector3[] result)
    {
        float l_TotalLength = 0f;

        for (int i = 1; i < samples.Length; i++)
        {
            l_TotalLength += Vector3.Distance(samples[i - 1], samples[i]);
        }

        float l_SpacingAlongCurve = l_TotalLength / (result.Length - 1);

        result[0] = samples[0];
        result[result.Length - 1] = samples[samples.Length - 1];

        int l_SampleIndex = 0;  
        float l_LengthAtSampleStart = 0f;

        for (int i = 1; i < result.Length - 1; i++)
        {
            float l_TargetLength = i * l_SpacingAlongCurve;

            float l_SegmentLength = Vector3.Distance(samples[l_SampleIndex], samples[l_SampleIndex + 1]);
            
            while (l_LengthAtSampleStart + l_SegmentLength < l_TargetLength && l_SampleIndex < samples.Length - 2)
            {
                l_LengthAtSampleStart += l_SegmentLength;
                l_SampleIndex++;
                l_SegmentLength = Vector3.Distance(samples[l_SampleIndex], samples[l_SampleIndex + 1]);
            }

            float l_LocalT = 0f;

            if (l_SegmentLength > Mathf.Epsilon)
            {
                l_LocalT = (l_TargetLength - l_LengthAtSampleStart) / l_SegmentLength;
            }

            result[i] = Vector3.Lerp(samples[l_SampleIndex], samples[l_SampleIndex + 1], l_LocalT);
        }
    }

    //Given the curve especifications and a progress (t) from 0 to 1, it returns the corresponding point.
    private Vector3 EvaluateCurve(Vector3 start, Vector3 end, Vector3 sagDir, float sag, float t)
    {
        Vector3 l_PointOnChord = start + (end - start) * t;

        // 4t(1-t) equals 0 on the edges and 1 on the center.

        float l_SagFactor = 4f * t * (1f - t);
        float l_SagOnPointOnChord = sag * l_SagFactor;

        return l_PointOnChord + sagDir * (l_SagOnPointOnChord);
    }
    
    private Vector3 GetSagDirection(Vector3 chordDir)
    {
        if (m_Gravity.sqrMagnitude <= Mathf.Epsilon)
        {
            return Vector3.zero;
        }

        Vector3 l_GravityDir = m_Gravity.normalized;
        float l_AlongChord = Vector3.Dot(l_GravityDir, chordDir);
        Vector3 l_Perpendicular = l_GravityDir - l_AlongChord * chordDir;

        if (l_Perpendicular.sqrMagnitude <= Mathf.Epsilon)
        {
            return Vector3.zero;
        }

        return l_Perpendicular.normalized;
    }
    
    private float FindSagForLenght(Vector3 start, Vector3 end, Vector3 sagDir)
    {
        float l_Low = 0f;

        float l_High = m_Length;

        for (int i = 0; i < k_BisectionIterations; i++)
        {
            float l_Middle = (l_Low + l_High) / 2f;
            float l_CurveLenght = CalculateCurveLenght(start, end, sagDir, l_Middle);

            if (l_CurveLenght < m_Length)
            {
                l_Low = l_Middle;
            }
            else
            {
                l_High = l_Middle;
            }
        }

        return (l_Low + l_High) / 2f;
    }

    private float CalculateCurveLenght(Vector3 start, Vector3 end, Vector3 sagDir, float sag)
    {
        float l_Length = 0f;

        Vector3 l_PreviousPoint = start;

        for (int i = 1; i <= k_CurveSamples; i++)
        {
            float l_T = (float)i / k_CurveSamples;
            Vector3 l_CurrentPoint = EvaluateCurve(start, end, sagDir, sag, l_T);

            l_Length += Vector3.Distance(l_PreviousPoint, l_CurrentPoint);
            l_PreviousPoint = l_CurrentPoint;
        }

        return l_Length;
    }

    public Vector3[] GetRopePositions()
    {
        if (m_Handler == null || m_Handler.Particles == null)
        {
            return m_RopePositions;
        }


        for (int i = 0; i < m_RopePositions.Length; i++)
        {
            m_RopePositions[i] = m_Handler.Particles[i].Position;
        }

        return m_RopePositions;
    }

    private void OnValidate()
    {
        m_Length = Mathf.Max(0.01f, m_Length);
        m_Segments = Mathf.Max(1, m_Segments);
        m_Iterations = Mathf.Max(1, m_Iterations);
        m_TimeStep = Mathf.Max(0.0001f, m_TimeStep);
        m_MaxStepsPerFrame = Mathf.Max(1, m_MaxStepsPerFrame);
        m_CollisionRadius = Mathf.Max(0f, m_CollisionRadius);
        m_Compliance = Mathf.Max(0f, m_Compliance);
        m_GizmoParticleRadius = Mathf.Max(0f, m_GizmoParticleRadius);
    }

    private void OnDrawGizmos()
    {
        if (Application.isPlaying && m_Handler != null)
        {
            DrawSimulationGizmos();
            return;
        }

        DrawPreviewGizmos();
    }

    private void DrawPreviewGizmos()
    {
        int l_ParticleCount = m_Segments + 1;

        if (m_PreviewPositions == null || m_PreviewPositions.Length != l_ParticleCount)
        {
            m_PreviewPositions = new Vector3[l_ParticleCount];
        }

        if (m_CurveSamples == null || m_CurveSamples.Length != k_CurveSamples + 1)
        {
            m_CurveSamples = new Vector3[k_CurveSamples + 1];
        }

        bool l_IsValid = ComputeInitialPositions(m_PreviewPositions);

        Color l_LineColor = l_IsValid ? Color.yellow : Color.red;

        DrawRopeGizmos(m_PreviewPositions, l_LineColor);
    }

    private void DrawSimulationGizmos()
    {
        Vector3[] l_Positions = GetRopePositions();
        DrawRopeGizmos(l_Positions, Color.green);
    }

    private void DrawRopeGizmos(Vector3[] positions, Color color)
    {
        if (positions == null)
        {
            return;
        }

        Gizmos.color = color;

        for (int i = 1; i < positions.Length; i++)
        {
            Gizmos.DrawLine(positions[i - 1], positions[i]);
        }

        for (int i = 0; i < positions.Length; i++)
        {
            bool l_IsFixed = (i == 0 && m_FixedToStart) || (i == positions.Length - 1 && m_FixedToEnd);

            if (l_IsFixed)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawCube(positions[i], Vector3.one * m_GizmoParticleRadius * 2.5f);
            }
            else
            {
                Gizmos.color = color;
                Gizmos.DrawSphere(positions[i], m_GizmoParticleRadius);
            }
        }
    }
}
