using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class DroneAgent : Agent
{
    [Header("Цели миссии")]
    public Transform startLocation;      // Точка старта (где дрон появляется)
    public Transform landingPad;         // Посадочная площадка (куда нести груз)
    public GameObject cargoBox;          // Коробка

    [Header("Компоненты")]
    private CargoHandler cargoHandler;
    private Rigidbody rb;

    // Параметры физики (настраиваются под твой дрон)
    private const float MaxSpeed = 80f;
    private const float PitchAmount = 30f;
    private const float RollAmount = 30f;
    private const float YawAmount = 4f;

    // Состояния миссии
    private enum MissionState { GoToCargo, GrabCargo, GoToPad, DropCargo, ReturnToStart }
    private MissionState currentState = MissionState.GoToCargo;

    public override void Initialize()
    {
        cargoHandler = GetComponent<CargoHandler>();
        rb = GetComponent<Rigidbody>();

        if (cargoHandler == null)
        {
            Debug.LogError("[Agent] CargoHandler not found on Drone!");
            enabled = false;
            return;
        }

        ResetMission();
    }

    // Сброс позиции дрона перед каждым новым эпизодом обучения
    private void ResetMission()
    {
        transform.position = startLocation.position + Vector3.up * 1.5f; // Поднимаем чуть выше, чтобы не застрять
        transform.rotation = Quaternion.identity;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Сбрасываем состояние
        currentState = MissionState.GoToCargo;
        if (cargoHandler.IsHolding) cargoHandler.DropCargoManual();
    }

    public override void OnEpisodeBegin()
    {
        ResetMission();
    }

    /// <summary>
    /// НАБЛЮДЕНИЯ: Что видит дрон
    /// </summary>
    public override void CollectObservations(VectorSensor sensor)
    {
        // 1. Вектор до коробки (3)
        sensor.AddObservation(cargoBox.transform.position - transform.position);

        // 2. Вектор до площадки (3)
        sensor.AddObservation(landingPad.position - transform.position);

        // 3. Вектор до старта (3)
        sensor.AddObservation(startLocation.position - transform.position);

        // 4. Скорость дрона (3)
        sensor.AddObservation(rb.linearVelocity);

        // 5. Углы наклона (3) - нормализуем делением на 360
        sensor.AddObservation(transform.rotation.eulerAngles / 360f);

        // 6. Держит ли груз? (1)
        sensor.AddObservation(cargoHandler.IsHolding ? 1f : 0f);
    }

    /// <summary>
    /// ДЕЙСТВИЯ: Что делает дрон
    /// </summary>
    public override void OnActionReceived(ActionBuffers actions)
    {
        // Получаем 5 значений от нейросети
        float pitch = actions.ContinuousActions[0]; // Вперед/Назад (-1 to 1)
        float roll = actions.ContinuousActions[1];  // Влево/Вправо (-1 to 1)
        float yaw = actions.ContinuousActions[2];   // Поворот (-1 to 1)
        float lift = actions.ContinuousActions[3];  // Тяга вверх/вниз (-1 to 1)
        float grabAction = actions.ContinuousActions[4]; // Кнопка действия (0 or 1)

        // Применяем силы полета напрямую к Rigidbody
        ApplyAIForces(pitch, roll, yaw, lift);

        // Логика кнопки "Взять/Отпустить"
        HandleGrabLogic(grabAction);

        // Оценка прогресса и награды
        EvaluateReward();
    }

    private void ApplyAIForces(float pitch, float roll, float yaw, float lift)
    {
        // --- ЛОГИКА ПОЛЕТА ---

        // 1. Поворот
        Quaternion targetRotation = Quaternion.Euler(
            pitch * PitchAmount,
            yaw * YawAmount,
            roll * RollAmount
        );
        rb.MoveRotation(targetRotation);

        // 2. Тяга (Lift)
        // lift идет от -1 до 1. 
        // 0.5f - базовая тяга для зависания (компенсация гравитации примерно)
        // lift * 0.5f - добавка для подъема или спуска
        float upwardForce = (0.5f + lift * 0.5f) * MaxSpeed;

        Vector3 force = transform.up * upwardForce;

        // 3. Маневрирование (Pitch/Roll создают движение вперед/вбок)
        Vector3 forwardForce = transform.forward * (pitch * MaxSpeed * 0.2f);
        Vector3 sidewaysForce = transform.right * (roll * MaxSpeed * 0.2f);

        rb.AddForce(force + forwardForce + sidewaysForce, ForceMode.Force);
    }

    private void HandleGrabLogic(float grabAction)
    {
        // Нейросеть выдает значение > 0.5, когда хочет нажать кнопку
        if (grabAction > 0.5f)
        {
            float distToCargo = Vector3.Distance(transform.position, cargoBox.transform.position);

            // ЛОГИКА ЗАХВАТА
            if (currentState == MissionState.GoToCargo && !cargoHandler.IsHolding)
            {
                // Если близко к коробке -> берем
                if (distToCargo < cargoHandler.grabDistance + 0.5f)
                {
                    cargoHandler.GrabCargoManual();
                    currentState = MissionState.GrabCargo;
                    SetReward(0.5f); // Награда за взятие
                    Debug.Log("[Agent] STATE: Cargo Grabbed");
                }
            }
            // ЛОГИКА СБРОСА
            else if (currentState == MissionState.GoToPad && cargoHandler.IsHolding)
            {
                // Если над площадкой -> бросаем
                if (IsOverLandingPad())
                {
                    cargoHandler.DropCargoManual();
                    currentState = MissionState.DropCargo;
                    SetReward(1.0f); // Большая награда за доставку!
                    Debug.Log("[Agent] STATE: Cargo Dropped");
                }
            }
        }
    }

    private void EvaluateReward()
    {
        float distToCargo = Vector3.Distance(transform.position, cargoBox.transform.position);
        float distToPad = Vector3.Distance(transform.position, landingPad.position);
        float distToStart = Vector3.Distance(transform.position, startLocation.position);
        float angleError = Vector3.Angle(transform.up, Vector3.up);

        // --- ШТРАФЫ ЗА ПРОМАХИ ---

        // Упал
        if (transform.position.y < 0.5f)
        {
            SetReward(-1.0f);
            EndEpisode();
            return;
        }
        // Перевернулся
        if (angleError > 120f)
        {
            SetReward(-1.0f);
            EndEpisode();
            return;
        }
        // Улетел слишком далеко от зоны интереса
        if (distToStart > 60f || distToPad > 60f)
        {
            SetReward(-1.0f);
            EndEpisode();
            return;
        }

        // --- НАГРАДЫ ЗА ПРОГРЕСС ---

        switch (currentState)
        {
            case MissionState.GoToCargo:
                // Поощряем приближение к коробке
                SetReward(-0.001f); // Маленький штраф за время, чтобы учился быстрее
                if (distToCargo < 3f) SetReward(0.01f);
                break;

            case MissionState.GrabCargo:
                // Переход к следующему этапу, если груз взят
                if (cargoHandler.IsHolding)
                {
                    currentState = MissionState.GoToPad;
                    SetReward(0.2f);
                    Debug.Log("[Agent] STATE: Going to Pad");
                }
                else
                {
                    // Если потеряли груз сразу после взятия (баг или физика)
                    SetReward(-0.1f);
                    currentState = MissionState.GoToCargo;
                }
                break;

            case MissionState.GoToPad:
                // Поощряем приближение к площадке с грузом
                SetReward(-0.001f);
                if (distToPad < 5f) SetReward(0.01f);

                // Если уронили груз по дороге
                if (!cargoHandler.IsHolding)
                {
                    SetReward(-0.5f);
                    currentState = MissionState.GoToCargo; // Возвращаемся за коробкой
                    Debug.Log("[Agent] STATE: Lost Cargo, Returning");
                }
                break;

            case MissionState.DropCargo:
                // После сброса летим домой
                currentState = MissionState.ReturnToStart;
                Debug.Log("[Agent] STATE: Returning to Start");
                break;

            case MissionState.ReturnToStart:
                // Поощряем возвращение
                SetReward(-0.001f);
                if (distToStart < 2f)
                {
                    SetReward(2.0f); // СУПЕР НАГРАДА ЗА ВЫПОЛНЕНИЕ МИССИИ
                    Debug.Log("[Agent] MISSION COMPLETE!");
                    EndEpisode();
                }
                break;
        }
    }

    private bool IsOverLandingPad()
    {
        // Проверка по горизонтали (игнорируем высоту Y)
        Vector3 dronePos = transform.position;
        Vector3 padPos = landingPad.position;
        dronePos.y = 0;
        padPos.y = 0;
        return Vector3.Distance(dronePos, padPos) < 2.5f;
    }

    /// <summary>
    /// РУЧНОЕ УПРАВЛЕНИЕ (Для тестов)
    /// WASD + Стрелки + Пробел (Взять/Бросить)
    /// Можно удалить позже, если не нужно тестировать вручную
    /// </summary>
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var c = actionsOut.ContinuousActions;

        c[0] = Input.GetKey(KeyCode.W) ? 1f : (Input.GetKey(KeyCode.S) ? -1f : 0f); // Pitch
        c[1] = Input.GetKey(KeyCode.D) ? 1f : (Input.GetKey(KeyCode.A) ? -1f : 0f); // Roll
        c[2] = Input.GetKey(KeyCode.RightArrow) ? 1f : (Input.GetKey(KeyCode.LeftArrow) ? -1f : 0f); // Yaw
        c[3] = Input.GetKey(KeyCode.UpArrow) ? 1f : (Input.GetKey(KeyCode.DownArrow) ? -1f : 0f); // Lift
        c[4] = Input.GetKey(KeyCode.Space) ? 1f : 0f; // Grab/Drop
    }
}