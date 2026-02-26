using System;
using UnityEngine; // Sadece Vector2Int için

namespace Items.Runtime.Logic
{
    [Serializable]
    public class InventorySlot
    {
        public string ItemID;        // Hangi eşya? (ItemData ID'si)
        public int Quantity;         // Kaç tane? (Mermi vb. için)
        public Vector2Int GridPos;   // Grid'deki başlangıç koordinatı (X, Y)
        public bool IsRotated;       // Eşya döndürüldü mü? (İleride lazım olabilir)
        
        // Bu slot boş mu?
        public bool IsEmpty => string.IsNullOrEmpty(ItemID);

        public InventorySlot()
        {
            ItemID = "";
            Quantity = 0;
            GridPos = Vector2Int.zero;
            IsRotated = false;
        }

        public void Clear()
        {
            ItemID = "";
            Quantity = 0;
            GridPos = Vector2Int.zero;
            IsRotated = false;
        }
    }
}