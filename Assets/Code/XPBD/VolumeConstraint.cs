using System;
using UnityEngine;

[Serializable]
public class VolumeConstraint
{
    [SerializeField] private float m_RestVolume;
    private float m_LagrangeMultiplier;

    public VolumeConstraint()
    {

    }

    private float CalculateVolume(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float l_Volume = (1f/6f)*Vector3.Dot(b-a, Vector3.Cross(c-a, d-a));

        return l_Volume;
    }
}
