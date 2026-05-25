using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEditor;
using UnityEngine;

namespace RageRunGames.EasyFlyingSystem
{
    public static class FlyCreator
    {
        [MenuItem("Tools/Egor Drone/Create ML-Agent Drone")]
        [MenuItem("GameObject/Egor Drone/Create ML-Agent Drone")]
        public static void CreateEgorDrone()
        {
            // Создаем пустой объект дрона
            GameObject drone = new GameObject("EgorDrone");
            drone.transform.position = new Vector3(0f, 2f, 0f);

            // Добавляем Rigidbody
            Rigidbody rb = drone.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.linearDamping = 0.5f;
            rb.angularDamping = 0.5f;
            rb.useGravity = true;

            // Добавляем Collider
            BoxCollider col = drone.AddComponent<BoxCollider>();
            col.size = new Vector3(1f, 0.5f, 1f);

            // Добавляем наши новые скрипты
            EgorDronePhysics physics = drone.AddComponent<EgorDronePhysics>();
            physics.rb = rb;

            EgorDroneBrain brain = drone.AddComponent<EgorDroneBrain>();
            brain.physics = physics;

            // Добавляем компоненты ML-Agents (без настройки — настройка будет в инспекторе!)
            drone.AddComponent<DecisionRequester>();
            drone.AddComponent<BehaviorParameters>();

            Debug.Log("✅ Egor Drone created successfully!");
            Debug.Log("⚙️ Don't forget to configure Behavior Parameters and Decision Requester in the Inspector!");
            Debug.Log("📌 Set Behavior Name: 'EgorDroneBehavior', Vector Obs Size: 10, Continuous Actions: 3");
        }

        [MenuItem("Tools/Egor Drone/Add Camera Follow")]
        [MenuItem("GameObject/Egor Drone/Add Camera Follow")]
        public static void AddCameraFollow()
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                Debug.LogWarning("No Main Camera found in scene!");
                return;
            }

            if (mainCam.GetComponent<CameraController>() == null)
            {
                CameraController camCtrl = mainCam.gameObject.AddComponent<CameraController>();
                camCtrl.offset = new Vector3(0f, 5f, -10f);
                camCtrl.smoothSpeed = 0.125f;
                Debug.Log("📷 Camera follow added to Main Camera.");
            }
            else
            {
                Debug.Log("️ CameraController already exists on Main Camera.");
            }
        }
    }
}