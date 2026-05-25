using UnityEngine;
namespace RageRunGames.EasyFlyingSystem
{
    // «аглушка дл€ InputHandler, чтобы избежать NullReferenceException
    public class DummyInputHandler : BaseInputHandler, IInputHandler
    {
        public void HandleInputs()
        {
            // Ќичего не делаем Ч все значени€ остаютс€ нулевыми
            Roll = 0f;
            Pitch = 0f;
            Yaw = 0f;
            Lift = 0f;
            checkInputs = false;
        }
    }
}