using System.Collections.Generic;
using UnityEngine;

public class ConstraintsHandler
{
    public List<DistanceConstraint> Constraints = new();
    public List<Particle> Particles = new();


    public ConstraintsHandler(List<DistanceConstraint> constraintsList)
    {
        Constraints = constraintsList;
        
        if (Constraints != null && Constraints.Count > 0)
        {
            foreach (var c in Constraints)
            {
                if (c.ParticleA != null)
                {
                    AddParticle(c.ParticleA);
                }

                if (c.ParticleB != null)
                {
                    AddParticle(c.ParticleB);
                }
            }
        }
    }

    private void AddParticle(Particle particle)
    {
        if (!Particles.Contains(particle))
        {
            Particles.Add(particle);
        }
    }

    public void UpdateConstraints(int iterations, float dt)
    {
        if (Constraints.Count <= 0 || Particles.Count <= 0)
        {
            return;
        }

        foreach (var p in Particles)
        {
            if (p != null)
            {
                p.Integrate(dt);
            }
        }

        foreach (var c in Constraints)
        {
            c.BeginStep();
        }

        for (int i = 0; i < iterations; i++)
        {
            for (int j = 0; j < Constraints.Count; j++)
            {
                Constraints[j].Solve(dt);
            }
        }

        foreach (var p in Particles)
        {
            if (p != null && !p.IsStatic)
            {
                p.UpdateVelocity(dt);
            }
        }

        foreach (var c in Constraints)
        {
            Debug.DrawLine(c.ParticleA.Position, c.ParticleB.Position);
        }
    }
}
