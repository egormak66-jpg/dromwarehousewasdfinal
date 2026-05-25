using UnityEngine;
using System.Collections;

public class EgorWarehouseLogic : MonoBehaviour
{
    [Header("Настройки сцены")]
    public Transform startZone;   // Куда возвращаться
    public Transform dropZone;    // Куда нести коробку
    public GameObject boxPrefab;  // Префаб коробки

    [Header("Границы спавна (половина размера склада)")]
    public float spawnRangeX = 10f;
    public float spawnRangeZ = 10f;
    public float spawnHeightY = 2f; // Высота пола + чуть выше

    private GameObject currentBox;
    private EgorDroneBrain droneBrain;

    void Start()
    {
        // Находим мозг дрона автоматически
        droneBrain = FindObjectOfType<EgorDroneBrain>();

        // Первый запуск
        ResetLevel();
    }

    // Этот метод вызывается из мозга дрона, когда эпизод закончился
    public void ResetLevel()
    {
        // 1. Удаляем старую коробку, если есть
        if (currentBox != null)
        {
            Destroy(currentBox);
        }

        // 2. Создаем новую коробку в случайном месте
        Vector3 randomPos = new Vector3(
            Random.Range(-spawnRangeX, spawnRangeX),
            spawnHeightY,
            Random.Range(-spawnRangeZ, spawnRangeZ)
        );

        currentBox = Instantiate(boxPrefab, randomPos, Quaternion.identity);

        // 3. Сообщаем дрону, где теперь коробка и цели
        if (droneBrain != null)
        {
            droneBrain.SetTargets(currentBox.transform, dropZone, startZone);
        }
    }
}