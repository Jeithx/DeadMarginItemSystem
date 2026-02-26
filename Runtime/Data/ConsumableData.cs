using UnityEngine;

namespace Items.Runtime.Data
{
    [CreateAssetMenu(fileName = "NewConsumable", menuName = "Items/Consumable Data")]
    public class ConsumableData : ItemData
    {
        // Bir consumable birden fazla etkiye sahip olabilir.
        // Örnek: Painkiller hem HealOverTime hem StaminaReduction içerir.
        [Header("Effects")]
        public ConsumableEffect[] Effects;

        [Header("Stackable Usage")]
        // True ise art arda kullanıldığında etkiler sürece eklenir (katlanmaz).
        // Painkiller bu şekilde çalışır.
        public bool StacksDuration;
    }

    [System.Serializable]
    public class ConsumableEffect
    {
        public ConsumableEffectType EffectType;

        [Tooltip("Anlık etki miktarı. HealFlat için HP, Teleport için 0 bırak.")]
        public float FlatAmount;

        [Tooltip("Zamanla etki için saniye başına miktar. HealOverTime için HP/sn.")]
        public float AmountPerSecond;

        [Tooltip("Etkinin kaç saniye süreceği.")]
        public float Duration;

        [Tooltip("Stamina tavan değişimi. Marlboro Gold için 200, diğerleri 0.")]
        public float StaminaCapOverride;

        [Tooltip("StaminaReduction için tüketim çarpanı. 0.25 = 1/4 oranında azalt.")]
        public float StaminaConsumptionMultiplier = 1f;

        [Tooltip("Noise bombası için etki yarıçapı (metre).")]
        public float EffectRadius;
    }
}