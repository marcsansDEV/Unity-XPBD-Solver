using UnityEngine;

public class OrganismMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float acceleration = 15f;

    private Transform m_ParentTransform;

    private Vector3 m_MovementInput;
    private Vector3 m_CurrentVelocity;

    private void Start()
    {
        m_ParentTransform = transform.parent;
    }

    private void Update()
    {
        ReadInput();
        Move();
    }

    private void ReadInput()
    {
        float l_Horizontal = Input.GetAxisRaw("Horizontal");
        float l_Vertical = Input.GetAxisRaw("Vertical");
        
        m_MovementInput = new Vector3(l_Horizontal, 0f, l_Vertical).normalized;
    }

    private void Move()
    {
        var l_CameraInput = WorldSpaceToCameraSpaceInput(m_MovementInput);

        var l_TargetVelocity = l_CameraInput * moveSpeed;

        m_CurrentVelocity = Vector3.MoveTowards(
            m_CurrentVelocity,
            l_TargetVelocity,
            acceleration * Time.deltaTime
        );

        m_ParentTransform.position += m_CurrentVelocity * Time.deltaTime;
    }

    private Vector3 WorldSpaceToCameraSpaceInput(Vector3 input)
    {
        Vector3 l_CameraSpaceInput = Vector3.zero;

        var l_CameraForward = Camera.main.transform.forward;
        l_CameraForward = new Vector3(l_CameraForward.x, .0f, l_CameraForward.z);
        var l_CameraRight = Camera.main.transform.right;
        l_CameraRight = new Vector3(l_CameraRight.x,.0f, l_CameraRight.z);

        l_CameraSpaceInput = (l_CameraRight * input.x) + (l_CameraForward * input.z);
        l_CameraSpaceInput.Normalize();
        return l_CameraSpaceInput;
    }
}
