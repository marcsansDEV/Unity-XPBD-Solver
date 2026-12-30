// Every constraint goes through the same three phases in each simulation step.
public interface IConstraint
{
    // Once per step, before the solver iterations.
    // Resets the Lagrange multiplier and prepares what the constraint needs (e.g. finding collision contacts).
    public void BeginStep();
    // Once per solver iteration. Moves the particles to satisfy the constraint.
    public void Solve(float dt);
    // Once per step, after velocities are rebuilt from the positions.
    // For constraints that need to fix velocities directly, like collisions.
    public void SolveVelocity();
}
