using UnityEngine;

public class CargoHandler : MonoBehaviour
{
    [Header("Настройки захвата")]
    public float grabDistance = 0.8f; // Радиус захвата (впритык)

    private GameObject heldCargo;
    private bool isHolding = false;
    private FixedJoint joint;

    // Свойство, чтобы ИИ знал, держим мы груз или нет
    public bool IsHolding => isHolding;

    // Метод для ИИ: Попытка взять груз
    public void TryGrabCargo()
    {
        if (isHolding) return;

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, grabDistance);

        foreach (var hitCollider in hitColliders)
        {
            // Ищем объект с тегом "Cargo"
            if (hitCollider.CompareTag("Cargo"))
            {
                Rigidbody cargoRb = hitCollider.GetComponent<Rigidbody>();
                if (cargoRb != null)
                {
                    GrabCargo(hitCollider.gameObject, cargoRb);
                    return;
                }
            }
        }
    }

    // Метод для ИИ: Принудительный захват (если проверка расстояния прошла успешно)
    public void GrabCargoManual()
    {
        if (!isHolding) TryGrabCargo();
    }

    void GrabCargo(GameObject cargoObj, Rigidbody cargoRb)
    {
        heldCargo = cargoObj;
        isHolding = true;

        // Используем Joint для реалистичного качания груза
        joint = gameObject.AddComponent<FixedJoint>();
        joint.connectedBody = cargoRb;
        joint.breakForce = 1000f;
        joint.breakTorque = 1000f;

        Debug.Log("[Cargo] Груз захвачен!");
    }

    // Метод для ИИ: Принудительный сброс
    public void DropCargoManual()
    {
        if (!isHolding) return;

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        heldCargo = null;
        isHolding = false;
        Debug.Log("[Cargo] Груз отпущен!");
    }

    // Визуализация радиуса в редакторе
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, grabDistance);
    }
}