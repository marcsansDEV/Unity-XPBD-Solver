using System.Collections.Generic;
using UnityEditor.Rendering;
using UnityEngine;

public class ConstraintsHandler
{
    public List<IConstraint> Constraints = new();
    public List<Particle> Particles = new();


    public ConstraintsHandler(List<Particle> particles, List<IConstraint> constraints)
    {
        Constraints = constraints;
        Particles = particles;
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
            if (p != null)
            {
                p.UpdateVelocity(dt);
            }
        }

        foreach (var c in Constraints)
        {
            c.SolveVelocity();
        }


        //foreach (var c in Constraints)
        //{
        //    if (c is DistanceConstraint)
        //    {
        //        var d = c as DistanceConstraint;
        //        Debug.DrawLine(d.ParticleA.Position, d.ParticleB.Position);
        //    }
        //}
    }
}
