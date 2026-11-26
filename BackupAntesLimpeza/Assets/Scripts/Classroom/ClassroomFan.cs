using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>Gira as pás do ventilador de teto da sala de aula (apenas visual).</summary>
    public class ClassroomFan : MonoBehaviour
    {
        public float speed = 200f;

        void Update()
        {
            transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
