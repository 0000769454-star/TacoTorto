using System.Collections.Generic;
using UnityEngine;

namespace Rancho
{
    /// <summary>Item caido no chao que o jogador pode pegar.</summary>
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Egg, Milk }
        public Kind kind;

        public static readonly List<Pickup> OnGround = new List<Pickup>();

        void OnEnable() { OnGround.Add(this); }
        void OnDisable() { OnGround.Remove(this); }
    }
}
