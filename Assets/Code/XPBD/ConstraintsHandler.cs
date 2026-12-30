using System.Collections.Generic;

// The solver: runs one XPBD step over a group of particles and constraints.
public class ConstraintsHandler
{
    public List<IConstraint> Constraints = new();
    public List<Particle> Particles = new();


    public ConstraintsHandler(List<Particle> particles, List<IConstraint> constraints)
    {
        Constraints = constraints;
        Particles = particles;
    }

    // Advances the simulation by dt seconds.
    public void UpdateConstraints(int iterations, float dt)
    {
        if (Constraints.Count <= 0 || Particles.Count <= 0)
        {
            return;
        }

        // 1. Predict: every particle moves with gravity and its velocity, ignoring constraints.
        foreach (var p in Particles)
        {
            if (p != null)
            {
                p.Integrate(dt);
            }
        }

        // 2. Prepare: constraints reset their multiplier and find what they need (e.g. contacts).
        foreach (var c in Constraints)
        {
            c.BeginStep();
        }

        // 3. Solve: each constraint corrects the positions one after another, using the positions already
        // corrected by the previous ones (Gauss-Seidel). More iterations = closer to satisfying all of them.
        for (int i = 0; i < iterations; i++)
        {
            for (int j = 0; j < Constraints.Count; j++)
            {
                Constraints[j].Solve(dt);
            }
        }

        // 4. Rebuild velocities from how much each particle really moved.
        foreach (var p in Particles)
        {
            if (p != null)
            {
                p.UpdateVelocity(dt);
            }
        }

        // 5. Velocity pass: e.g. collisions remove the velocity going into a surface.
        foreach (var c in Constraints)
        {
            c.SolveVelocity();
        }
    }
}
