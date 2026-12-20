using Unity.Collections.Tests.CoreCLR.TestJobs;
using UnityEngine;

public interface IConstraint
{
    public void BeginStep();
    public void Solve(float dt);
    public void SolveVelocity();
}
