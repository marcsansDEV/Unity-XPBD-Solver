# Unity XPBD Solver

A small physics solver for Unity based on **XPBD** (Extended Position Based Dynamics), written in C#. The first simulation built on it is a rope, with no Rigidbodies and no Joints.

I am making it to learn how this kind of simulation works on the inside, so it is a project in progress and not a finished library.

<p align="center">
  <img src="Media/rope.webp" alt="Three clips: a rope wrapping around a bar, three ropes with different compliance, and the first rope with its particles visible" width="720">
</p>

The clips show a rope falling onto a bar, three identical ropes where only the compliance changes, and the first test again with the particles visible.

## Some context

This started as something else. I wanted to make a jelly-like sphere the player could move around a level, and while looking into how to simulate it I found PBD and XPBD. I began with single particles, then distance constraints, then volume, and at some point I had a base that could be used for a lot more than the sphere.

So I decided to go step by step and start with something simpler. The sphere is still the goal.

## How it works

Everything is made of particles and constraints. A particle has a position, a velocity and an inverse mass. A constraint is a rule that some particles have to respect, like staying at a certain distance.

The rope runs with its own fixed time step (120 steps per second by default), independent from `FixedUpdate`. In every step, `ConstraintsHandler` does this:

1. **Predict.** Each particle applies gravity and moves to where its velocity takes it.
2. **Prepare.** Each constraint resets its Lagrange multiplier. Collision constraints look for contacts here.
3. **Solve.** The constraints correct the positions, one after another, for a number of iterations.
4. **Update velocities.** The new velocity is how far the particle really moved, divided by the time step.
5. **Velocity pass.** Collision constraints remove the velocity that goes into the surface.

What XPBD adds to PBD is the **compliance**, the inverse of stiffness. In PBD, how stiff something looks depends on the number of iterations and the time step. With compliance, stiffness is a property of the constraint: 0 is rigid, and higher values stretch more.

## Constraints

| Constraint | Particles | What it does |
|---|---|---|
| [`DistanceConstraint`](Assets/Code/XPBD/DistanceConstraint.cs) | 2 | Keeps two particles at a rest distance. |
| [`TetrahedronVolumeConstraint`](Assets/Code/XPBD/Tetrahedron/TetrahedronVolumeConstraint.cs) | 4 | Keeps the volume of a tetrahedron. |
| [`CollisionConstraint`](Assets/Code/XPBD/CollisionConstraint.cs) | 1 | Keeps a particle outside of a collider. It can push, but never pull. |

Collisions use Unity only for detection: a `SphereCast` along the movement of the particle, and an overlap test if it was already inside something. The response is part of the solver, like any other constraint.

## The rope

[`RopeSimulator`](Assets/Code/XPBD/Rope/RopeSimulator.cs) creates the particles and constraints, and [`RopeRenderer`](Assets/Code/XPBD/Rope/RopeRenderer.cs) draws them with a `LineRenderer`. The simulation does not know how it is drawn.

From the Inspector you can set:

- **Layout.** `Straight` goes from the start point towards its forward. `BetweenPoints` hangs between the start and end points, keeping the length you chose.
- **Length and segments.**
- **Fixed ends.** Each end can be fixed or free. In Play, a fixed end follows its Transform, so you can attach the rope to something that moves.
- **Compliance, iterations, gravity and time step.** Compliance describes the whole rope: it is split between the segments, and the total mass between the particles, so changing the number of segments does not change how stretchy the rope is.
- **Collision radius and layers.**

The initial shape is previewed in the Scene view before pressing Play. It turns red if the rope is too short to reach the end point.

## Start here

If you only have a few minutes, these are the files I would open first:

1. [`ConstraintsHandler.cs`](Assets/Code/XPBD/ConstraintsHandler.cs): the whole simulation step.
2. [`DistanceConstraint.cs`](Assets/Code/XPBD/DistanceConstraint.cs): the simplest constraint, with the compliance and the Lagrange multiplier.
3. [`CollisionConstraint.cs`](Assets/Code/XPBD/CollisionConstraint.cs): contact detection and response.
4. [`RopeSimulator.cs`](Assets/Code/XPBD/Rope/RopeSimulator.cs): how a rope is built from all of the above.

## Getting started

1. Clone the repo and open it with Unity **6000.6.10f1** (URP).
2. Open `Assets/Scenes/XPBD_Learning.unity` and press Play.
3. Select `Rope` and change its values in the Inspector.

If the rope looks too stretchy with compliance 0, raise the iterations. The clips above were recorded with 120 iterations and 120 steps per second.

## Known limitations

- There is no friction, so the rope slides off everything.
- Long ropes need many iterations to look rigid.
- The rope does not collide with itself.
- In the `Straight` layout only the start follows its Transform. A fixed end stays where it was created.
- `TetrahedronShape` is an early test. Its default rest volume does not match its edge length, so its constraints fight each other.

## What is next

A real mesh for the rope instead of the `LineRenderer`, and then more complex bodies.

## Project structure

```
Assets/
  Code/XPBD/       The solver: particles, constraints and the step
    Rope/          Rope simulation and rendering
    Tetrahedron/   Volume constraint and its test shape
  Scenes/          XPBD_Learning, the scene to open
  Materials/       Materials used in the scene
  _Archive/        Early experiments, not part of the solver
```

## References

- M. Müller et al., *Position Based Dynamics*, 2007.
- M. Macklin, M. Müller, N. Chentanez, *XPBD: Position-Based Simulation of Compliant Constrained Dynamics*, 2016.

## About this repository

I wrote the solver to learn XPBD, studying the theory with the help of AI assistants and rewriting reference code in my own way. I also used Claude to clean up the repository, fix the build, make the scene materials, write this documentation and record the clips.

## License

MIT. See [`LICENSE`](LICENSE) for details.
