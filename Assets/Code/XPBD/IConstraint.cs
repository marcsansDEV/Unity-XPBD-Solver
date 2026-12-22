public interface IConstraint
{
    public void BeginStep();
    public void Solve(float dt);
    public void SolveVelocity();
}
