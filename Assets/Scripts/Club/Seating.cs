using UnityEngine;
using TacoTorto.Game;

namespace TacoTorto.Club
{
    /// <summary>Todos os assentos do salão: cadeiras, poltronas, banquetas, sofás e o pufe.</summary>
    public class Seating : MonoBehaviour
    {
        public struct Seat
        {
            public string name; public Vector3 pos; public float height, yaw;
            public Seat(string n, float x, float z, float h, float y) { name = n; pos = new Vector3(x, 0f, z); height = h; yaw = y; }
        }

        // posições dos móveis da cena (TTPremiumScene); o sofá tem dois lugares
        public static readonly Seat[] Seats =
        {
            new Seat("Banqueta do bar 1", -2.4f, -3.02f, 0.78f, 168f),
            new Seat("Banqueta do bar 2", -1.4f, -3.02f, 0.78f, 177f),
            new Seat("Banqueta do bar 3", -0.4f, -3.02f, 0.78f, 186f),
            new Seat("Banqueta do bar 4", 0.6f, -3.02f, 0.78f, 195f),
            new Seat("Banqueta da mesa 1", -0.75f, 1.65f, 0.78f, 180f),
            new Seat("Banqueta da mesa 2", 0.85f, 1.78f, 0.78f, 180f),
            new Seat("Sofá dos fundos, esquerda", 2.33f, 3.08f, 0.45f, 180f),
            new Seat("Sofá dos fundos, direita", 3.17f, 3.08f, 0.45f, 180f),
            new Seat("Sofá lateral, esquerda", -4.98f, -0.42f, 0.45f, 90f),
            new Seat("Sofá lateral, direita", -4.98f, 0.42f, 0.45f, 90f),
            new Seat("Sofá do canto, esquerda", 3.05f, -4.68f, 0.47f, 0f),
            new Seat("Sofá do canto, direita", 3.95f, -4.68f, 0.47f, 0f),
            new Seat("Poltrona do leitor", -4.35f, 2.55f, 0.42f, 130f),
            new Seat("Poltrona", 2.2f, -3.45f, 0.42f, 75f),
            new Seat("Cadeira 1", -4.9f, -2.75f, 0.48f, 110f),
            new Seat("Cadeira 2", -4.9f, -4.15f, 0.48f, 70f),
            new Seat("Pufe", 3.5f, -2.6f, 0.42f, 270f),
        };

        void Start()
        {
            var it = ClubInteraction.Instance;
            foreach (var seat in Seats)
            {
                var s = seat;
                it.Spots.Add(new Spot
                {
                    Id = "assento:" + s.name,
                    Position = () => s.pos,
                    Radius = 1.05f,
                    Label = () => "SENTAR",
                    Use = () => { var pc = PlayerController.Instance; if (pc != null) pc.Sit(s.pos, s.height, s.yaw); }
                });
            }
        }
    }
}
