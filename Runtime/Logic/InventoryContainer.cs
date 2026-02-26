using System.Collections.Generic;
using UnityEngine;
using Items.Runtime.Data; // ItemData'ya erişim için

namespace Items.Runtime.Logic
{
    public class InventoryContainer
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        
        // Hangi koordinatta hangi slot var?
        // Bu bir harita (Map) gibidir. [2,3] koordinatında eşya var mı?
        private InventorySlot[,] _gridSlots;

        // Eşya listesi (Hızlı erişim ve Save sistemi için)
        public List<InventorySlot> Items { get; private set; }

        public InventoryContainer(int width, int height)
        {
            Width = width;
            Height = height;
            _gridSlots = new InventorySlot[width, height];
            Items = new List<InventorySlot>();
        }

        // --- CORE LOGIC: EKLEME ---

        public bool TryAddItem(ItemData itemData, out InventorySlot createdSlot)
        {
            createdSlot = null;

            // 1. Grid üzerinde boş yer ara
            if (FindSpaceForItem(itemData, out Vector2Int foundPos))
            {
                // 2. Yer bulundu, eşyayı oluştur
                var newSlot = new InventorySlot
                {
                    ItemID = itemData.ID,
                    Quantity = 1,
                    GridPos = foundPos,
                    IsRotated = false
                };

                // 3. Grid'e yaz
                PlaceItem(newSlot, itemData.GridSize);
                
                createdSlot = newSlot;
                return true;
            }

            return false; // Yer yok
        }

        // Tetris Algoritması: Sol üstten başla, sığacak yer ara
        private bool FindSpaceForItem(ItemData item, out Vector2Int pos)
        {
            pos = Vector2Int.zero;
            int itemW = item.GridSize.x;
            int itemH = item.GridSize.y;

            for (int y = 0; y <= Height - itemH; y++)
            {
                for (int x = 0; x <= Width - itemW; x++)
                {
                    if (CheckAreaFree(x, y, itemW, itemH))
                    {
                        pos = new Vector2Int(x, y);
                        return true;
                    }
                }
            }
            return false;
        }

        // Belirtilen alan tamamen boş mu?
        private bool CheckAreaFree(int startX, int startY, int width, int height)
        {
            for (int x = startX; x < startX + width; x++)
            {
                for (int y = startY; y < startY + height; y++)
                {
                    if (_gridSlots[x, y] != null) // Dolu
                        return false;
                }
            }
            return true;
        }

        // Eşyayı fiziksel olarak grid array'ine işle
        private void PlaceItem(InventorySlot slot, Vector2Int size)
        {
            Items.Add(slot);
            for (int x = slot.GridPos.x; x < slot.GridPos.x + size.x; x++)
            {
                for (int y = slot.GridPos.y; y < slot.GridPos.y + size.y; y++)
                {
                    _gridSlots[x, y] = slot;
                }
            }
        }
        
        // --- CORE LOGIC: SİLME / ÇIKARMA ---

        public bool RemoveItem(InventorySlot slot, Vector2Int size)
        {
            if (!Items.Contains(slot)) return false;

            // Listeden sil
            Items.Remove(slot);

            // Grid'den sil (Null yap)
            for (int x = slot.GridPos.x; x < slot.GridPos.x + size.x; x++)
            {
                for (int y = slot.GridPos.y; y < slot.GridPos.y + size.y; y++)
                {
                    _gridSlots[x, y] = null;
                }
            }
            return true;
        }
        
        // Toplam Ağırlık Hesaplama (Dokümandaki Player Speed formülü için)
        public float CalculateTotalWeight(Dictionary<string, ItemData> database)
        {
            float total = 0;
            foreach (var slot in Items)
            {
                if (database.TryGetValue(slot.ItemID, out ItemData data))
                {
                    total += data.BaseWeight; // İleride miktar ile çarpılabilir
                }
            }
            return total;
        }
    }
}