using UnityEngine;

namespace TacoTorto.Game
{
    public enum TableSurfaceKind { Felt, Cushion }

    /// <summary>Marca colliders da mesa para que as bolas saibam em que tipo de superfície bateram.</summary>
    public class TableSurface : MonoBehaviour
    {
        public TableSurfaceKind kind = TableSurfaceKind.Cushion;
    }
}
