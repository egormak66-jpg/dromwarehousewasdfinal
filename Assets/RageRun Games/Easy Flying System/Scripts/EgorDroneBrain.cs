using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class EgorDroneBrain : Agent
{
    [Header("Компоненты")]
    public EgorDronePhysics physics; // Ссылка на скрипт физики
    public EgorWarehouseLogic warehouseManager; // Ссылка на менеджера

    [Header("Объекты цели (заполняются менеджером)")]
    private Transform targetBox;
    private Transform targetDrop;
    private Transform targetStart;

    [Header("Состояние дрона")]
    private bool hasBox = false;
    private bool isDelivered = false;

    [Header("Настройки наград — ОПТИМИЗИРОВАНО ДЛЯ ОБУЧЕНИЯ")]
    public float rewardForTouchingBox = 20f;      // Награда за взятие коробки
    public float rewardForDelivery = 30f;         // Награда за сброс коробки
    public float rewardForReturn = 30f;           // Награда за возврат домой
    public float penaltyPerStep = 0f;             // Штраф за время — ПОКА НУЛЕВОЙ!
    public float penaltyForCrash = -50f;          // Штраф за падение/вылет
    public float shapingRewardMultiplier = 0.1f;  // Множитель награды за приближение к цели

    // Для отслеживания предыдущей дистанции (для shaping reward)
    private float lastDistanceToTarget = 999f;

    // Инициализация целей извне
    public void SetTargets(Transform box, Transform drop, Transform start)
    {
        targetBox = box;
        targetDrop = drop;
        targetStart = start;
        lastDistanceToTarget = Vector3.Distance(transform.position, targetBox.position);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // 1. Позиция дрона (нормализованная, делим на 20,假设 склад 40x40)
        sensor.AddObservation(transform.position.x / 20f);
        sensor.AddObservation(transform.position.y / 20f);
        sensor.AddObservation(transform.position.z / 20f);

        // 2. Скорость дрона
        sensor.AddObservation(physics.rb.linearVelocity.x / 10f);
        sensor.AddObservation(physics.rb.linearVelocity.y / 10f);
        sensor.AddObservation(physics.rb.linearVelocity.z / 10f);

        // 3. Вектор до ТЕКУЩЕЙ цели
        Vector3 targetPos;
        if (!hasBox)
            targetPos = targetBox.position;
        else if (!isDelivered)
            targetPos = targetDrop.position;
        else
            targetPos = targetStart.position;

        Vector3 direction = targetPos - transform.position;
        sensor.AddObservation(direction.x / 20f);
        sensor.AddObservation(direction.y / 20f);
        sensor.AddObservation(direction.z / 20f);

        // 4. Фаза миссии (0: ищу коробку, 1: несу к дропзоне, 2: лечу домой)
        int phase = 0;
        if (hasBox && !isDelivered) phase = 1;
        if (isDelivered) phase = 2;
        sensor.AddObservation(phase / 2f);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        // Получаем 3 числа от нейросети (от -1 до 1 обычно)
        float moveX = actions.ContinuousActions[0];
        float moveY = actions.ContinuousActions[1];
        float moveZ = actions.ContinuousActions[2];

        // Передаем их в физику
        physics.MoveDrone(moveX, moveY, moveZ);

        // === SHAPING REWARD: награда за приближение к текущей цели ===
        Vector3 currentTarget;
        if (!hasBox)
            currentTarget = targetBox.position;
        else if (!isDelivered)
            currentTarget = targetDrop.position;
        else
            currentTarget = targetStart.position;

        float currentDistance = Vector3.Distance(transform.position, currentTarget);
        float distanceChange = lastDistanceToTarget - currentDistance; // Положительное значение = стали ближе

        AddReward(distanceChange * shapingRewardMultiplier); // Награждаем за приближение
        lastDistanceToTarget = currentDistance;

        // Штраф за существование (пока нулевой, но можно включить позже)
        AddReward(penaltyPerStep);

        // Проверка на падение или вылет за карту
        if (transform.position.y < 0.5f || Mathf.Abs(transform.position.x) > 25f || Mathf.Abs(transform.position.z) > 25f)
        {
            AddReward(penaltyForCrash);
            Debug.Log("💥 Drone crashed!");
            EndEpisode();
        }

        // === ОТЛАДКА: выводим действия в консоль ===
        if (Time.frameCount % 60 == 0) // Каждую секунду (при 60 FPS)
        {
            Debug.Log($"🎮 Actions: X={moveX:F2}, Y={moveY:F2}, Z={moveZ:F2} | Dist to Target: {currentDistance:F2}");
        }
    }

    // Обработка столкновений
    private void OnTriggerEnter(Collider other)
    {
        // 1. Взятие коробки
        if (!hasBox && other.CompareTag("Box"))
        {
            hasBox = true;
            // "Приклеиваем" коробку
            other.attachedRigidbody.isKinematic = true;
            other.transform.SetParent(transform);
            other.transform.localPosition = new Vector3(0, -0.5f, 0);

            AddReward(rewardForTouchingBox);
            Debug.Log("📦 Box picked up! Reward: +" + rewardForTouchingBox);

            // Сбрасываем дистанцию для новой цели (drop zone)
            lastDistanceToTarget = Vector3.Distance(transform.position, targetDrop.position);
        }

        // 2. Сброс коробки
        if (hasBox && !isDelivered && other.CompareTag("DropZone"))
        {
            isDelivered = true;
            hasBox = false;

            // Отцепляем коробку
            if (transform.childCount > 0)
            {
                Transform child = transform.GetChild(0);
                Rigidbody boxRb = child.GetComponent<Rigidbody>();
                if (boxRb != null)
                {
                    boxRb.isKinematic = false;
                    boxRb.linearVelocity = Vector3.zero;
                    boxRb.angularVelocity = Vector3.zero;
                }
                child.SetParent(null);
            }

            AddReward(rewardForDelivery);
            Debug.Log("🎯 Box delivered! Reward: +" + rewardForDelivery);

            // Сбрасываем дистанцию для новой цели (start zone)
            lastDistanceToTarget = Vector3.Distance(transform.position, targetStart.position);
        }

        // 3. Возврат на базу
        if (isDelivered && other.CompareTag("StartZone"))
        {
            AddReward(rewardForReturn);
            Debug.Log("🏠 Returned home! Reward: +" + rewardForReturn);
            EndEpisode(); // Успех! Перезапуск уровня
        }
    }

    public override void OnEpisodeBegin()
    {
        // Сбрасываем флаги
        hasBox = false;
        isDelivered = false;

        // Сбрасываем физику дрона
        physics.ResetPhysics();

        // Просим менеджера переставить предметы
        if (warehouseManager != null)
        {
            warehouseManager.ResetLevel();
        }
        else
        {
            Debug.LogWarning("⚠️ Warehouse Manager not assigned!");
        }

        // Сбрасываем дистанцию для первой цели (коробка)
        if (targetBox != null)
        {
            lastDistanceToTarget = Vector3.Distance(transform.position, targetBox.position);
        }
    }

    // Для ручной проверки управления (WASD + Space/Ctrl)
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuousActionsOut = actionsOut.ContinuousActions;
        continuousActionsOut[0] = Input.GetAxis("Horizontal"); // A/D
        continuousActionsOut[1] = Input.GetKey(KeyCode.Space) ? 1f : (Input.GetKey(KeyCode.LeftControl) ? -1f : 0f); // Space/Ctrl
        continuousActionsOut[2] = Input.GetAxis("Vertical");   // W/S
    }
}