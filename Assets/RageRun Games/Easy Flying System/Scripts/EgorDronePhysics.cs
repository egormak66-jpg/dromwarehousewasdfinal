using UnityEngine;

public class EgorDronePhysics : MonoBehaviour
{
    public Rigidbody rb;
    public float thrustPower = 15f; // ���� �������/��������

    void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
    }

    // ���� ����� ����� �������� ��� "����" (Agent)
    public void MoveDrone(float x, float y, float z)
    {
        // x, y, z �������� �� ��������� � ��������� �������� �� -1 �� 1
        Vector3 force = new Vector3(x, y, z) * thrustPower;

        // ��������� ���� � ������ �����
        rb.AddForce(force, ForceMode.Acceleration);

        // ������������: ������� ����� ��������, ����� ���� �� ���������� ����������
        rb.linearVelocity *= 0.98f;
        rb.angularVelocity *= 0.9f;
    }

    // ����� ������ ��� ������ ������ �������
    public void ResetPhysics()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}