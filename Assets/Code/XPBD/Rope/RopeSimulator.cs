using System.Collections.Generic;
using UnityEngine;

// How the rope is placed when it's created. It doesn't decide which ends are fixed.
public enum RopeLayout
{
    // Straight line from Start Point along its forward, with the given length.
    Straight,

    // Hanging between Start Point and End Point, keeping the given length and sagging in the direction of gravity.
    BetweenPoints
}

// A rope made of particles connected by distance constraints, with a collision constraint per particle.
// You set it up in the inspector, see a preview with gizmos in the editor, and it gets simulated in Play.
public class RopeSimulator : MonoBehaviour
{
    // Margin so rounding errors don't mark a rope as "too short" when it's exactly as long as the distance.
    private const float k_LenghtTolerance = 0.001f;
    // Steps of the bisection that finds how much the hanging rope sags. Each one halves the error.
    private const int k_BisectionIterations = 24;
    // Number of straight pieces used to measure the hanging curve.
    private const int k_CurveSamples = 64;
    // Total mass of the rope, split between its particles.
    private const float k_RopeMass = 10f;


    [Header("Configuration")]
    [SerializeField] private RopeLayout m_Layout = RopeLayout.Straight;
    [SerializeField] private float m_Length = 5f;
    // Particles = segments + 1.
    [SerializeField] private int m_Segments = 5;
    // A fixed end has mass 0 and follows its point in Play (the end only does it in BetweenPoints).
    [SerializeField] private bool m_FixedToStart = true;
    [SerializeField] private bool m_FixedToEnd = true;

    [Header("Collision")]
    [SerializeField] private float m_CollisionRadius = 0.01f;
    [SerializeField] private LayerMask m_CollisionLayerMask;

    [Header("Simulation")]
    // How stretchy the whole rope is (0 = it doesn't stretch).
    [SerializeField] private float m_Compliance = 0f;
    // Solver iterations per step. More = stiffer and more accurate, but slower.
    [SerializeField] private int m_Iterations = 10;
    [SerializeField] private Vector3 m_Gravity = new(0f, -9.81f, 0);

    [Header("Time Step")]
    // Simulation time advanced by each solver step, in seconds (1/120 = 120 steps per second).
    [SerializeField] private float m_TimeStep = 1f / 120f;
    // Safety limit: if a frame takes too long, we stop catching up instead of freezing the game.
    [SerializeField] private int m_MaxStepsPerFrame = 8;

    [Header("References")]
    // If Start Point is empty, the rope uses this GameObject. End Point is only used in BetweenPoints.
    [SerializeField] private Transform m_StartPoint;
    [SerializeField] private Transform m_EndPoint;

    [Header("Editor Preview")]
    [SerializeField] private float m_GizmoParticleRadius = 0.05f;
    
    private ConstraintsHandler m_Handler;
    // Reused buffers, so reading positions and drawing the preview don't allocate memory every frame.
    private Vector3[] m_RopePositions = new Vector3[0];
    private Vector3[] m_CurveSamples = new Vector3[k_CurveSamples + 1];
    private Vector3[] m_PreviewPositions;
    // Real time that hasn't been simulated yet.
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

    // Builds the particles and constraints from the inspector settings.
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
        // Mass and compliance are split so the rope behaves the same with 5 or 50 segments:
        // the total mass doesn't change, and segments in a row add up their compliance (like springs in series).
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

        // One collision constraint per particle.
        foreach (Particle l_Particle in l_Particles)
        {
            CollisionConstraint l_CollisionConstraint = new CollisionConstraint(l_Particle, m_CollisionRadius, m_CollisionLayerMask);
            l_Constraints.Add(l_CollisionConstraint);
        }

        // Fixed ends: mass 0, so only their Transform moves them.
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

    // Fills 'result' with the starting positions of the particles. It's used both to create the rope
    // and to draw the editor preview, so what you see before Play is exactly what gets created.
    // Returns false if the rope is too short to reach End Point.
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
    
    // Straight line from Start along its forward.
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

    // Hanging rope between Start and End, with exactly m_Length:
    // 1. Find the direction it sags in: gravity, minus its part along the Start -> End line.
    // 2. Use a parabola that sags 'sag' in the middle.
    // 3. Find the sag with a bisection, so the curve is as long as the rope.
    // 4. Place the particles at the same distance along the curve.
    private bool ComputeHangingPositions(Vector3[] result)
    {
        Vector3 l_Start = GetStartPosition();
        Vector3 l_End = m_EndPoint.position;

        Vector3 l_Chord = l_End - l_Start;
        float l_ChordLength = l_Chord.magnitude;

        // Start and End are in the same spot: there's no line between them, so we make a straight rope.
        if (l_ChordLength <= Mathf.Epsilon)
        {
            ComputeStraightPositions(result);
            return true;
        }

        // The rope doesn't reach (or just reaches): straight line between the points. The simulation will stretch it if needed.
        if (m_Length <= l_ChordLength)
        {
            ComputeLinePositions(l_Start, l_End, result);

            bool l_ReachesEnd = m_Length >= l_ChordLength - k_LenghtTolerance;
            return l_ReachesEnd;
        }

        Vector3 l_ChordDir = l_Chord / l_ChordLength;
        Vector3 l_SagDir = GetSagDirection(l_ChordDir);

        // No sag direction (no gravity, or Start and End aligned with it): straight line between the points.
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
    
    // Evenly spaced points on the straight line from start to end.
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

    // Saves the curve as a polyline, to measure it and walk along it.
    private void SampleCurve(Vector3 start, Vector3 end, Vector3 sagDir, float sag, Vector3[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            float l_T = (float)i / (samples.Length - 1);
            samples[i] = EvaluateCurve(start, end, sagDir, sag, l_T);
        }
    }
    
    // Places the particles at the same distance along the curve.
    // Spacing them evenly in t doesn't work: on a parabola, equal steps in t aren't equal lengths.
    // It walks the polyline once, like a measuring tape, dropping a particle every 'spacing'.
    private void ResampleByArcLength(Vector3[] samples, Vector3[] result)
    {
        float l_TotalLength = 0f;

        for (int i = 1; i < samples.Length; i++)
        {
            l_TotalLength += Vector3.Distance(samples[i - 1], samples[i]);
        }

        float l_SpacingAlongCurve = l_TotalLength / (result.Length - 1);

        // The ends go exactly on Start and End.
        result[0] = samples[0];
        result[result.Length - 1] = samples[samples.Length - 1];

        // Where we are on the polyline. They don't reset between particles: each target is further than the last one.
        int l_SampleIndex = 0;  
        float l_LengthAtSampleStart = 0f;

        for (int i = 1; i < result.Length - 1; i++)
        {
            float l_TargetLength = i * l_SpacingAlongCurve;

            float l_SegmentLength = Vector3.Distance(samples[l_SampleIndex], samples[l_SampleIndex + 1]);
            
            // Move forward until we reach the piece of the polyline that contains the target length.
            while (l_LengthAtSampleStart + l_SegmentLength < l_TargetLength && l_SampleIndex < samples.Length - 2)
            {
                l_LengthAtSampleStart += l_SegmentLength;
                l_SampleIndex++;
                l_SegmentLength = Vector3.Distance(samples[l_SampleIndex], samples[l_SampleIndex + 1]);
            }

            // Where the target falls inside that piece (0 = its start, 1 = its end).
            float l_LocalT = 0f;

            if (l_SegmentLength > Mathf.Epsilon)
            {
                l_LocalT = (l_TargetLength - l_LengthAtSampleStart) / l_SegmentLength;
            }

            result[i] = Vector3.Lerp(samples[l_SampleIndex], samples[l_SampleIndex + 1], l_LocalT);
        }
    }

    // Point of the curve for a progress t from 0 (start) to 1 (end):
    //   P(t) = start + (end - start) * t + sagDir * sag * 4t(1 - t)
    private Vector3 EvaluateCurve(Vector3 start, Vector3 end, Vector3 sagDir, float sag, float t)
    {
        Vector3 l_PointOnChord = start + (end - start) * t;

        // 4t(1 - t) is 0 at both ends and 1 in the middle, so the curve always starts and ends at the points.

        float l_SagFactor = 4f * t * (1f - t);
        float l_SagOnPointOnChord = sag * l_SagFactor;

        return l_PointOnChord + sagDir * (l_SagOnPointOnChord);
    }
    
    // Direction the rope hangs in: the part of gravity perpendicular to the Start -> End line.
    // Returns zero if there isn't one.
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
    
    // Bisection: finds how much the curve has to sag so its length is m_Length.
    // It works because the curve always gets longer as the sag grows. The answer is always between 0 and m_Length.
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

    // Length of the curve, as the sum of k_CurveSamples straight pieces.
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

    // Current positions of the particles, for rendering. Never returns null.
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

    // Only clamps values. The preview is drawn in OnDrawGizmos instead, because OnValidate isn't called
    // when you move Start Point or End Point in the scene.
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

    // Before Play: preview of the rope that will be created. In Play: the real particles.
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

    // Yellow = preview, red = the rope can't reach End Point, green = simulation, cyan cubes = fixed ends.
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
