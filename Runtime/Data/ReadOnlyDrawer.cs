#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Items.Runtime.Data;

namespace Items.Editor
{
    // Not: Eğer bir önceki mesajındaki gibi [DataReadOnly] attribute'unu kullanacaksan,
    // aşağıdaki kısmı typeof(DataReadOnlyAttribute) olarak değiştirmelisin.
    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    public class ReadOnlyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Inspector'ı devre dışı bırakıp soluklaştırır
            GUI.enabled = false;
            
            // Değeri Inspector'a çizer (true parametresi array ve listeleri de desteklemesini sağlar)
            EditorGUI.PropertyField(position, property, label, true);
            
            // Sonraki çizilecek özellikler için Inspector'ı tekrar aktif eder
            GUI.enabled = true;
        }
    }
}
#endif