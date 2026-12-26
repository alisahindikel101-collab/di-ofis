using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>
    /// Ofise eklenen paketleri (Gorevler, Istasyonlar) ofisin sıfır noktasına oturtur.
    /// Paket nereye bırakılırsa bırakılsın içindeki eşyalar ofiste olması gereken yerde durur.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class SnapToOrigin : MonoBehaviour
    {
        private void Awake()
        {
            // Başka bir objenin altına bırakılan paket oradan çıkar; yoksa onunla birlikte kayar veya küçülür.
            transform.SetParent(null, false);
            Snap();
            Physics.SyncTransforms();
        }

        private void Snap()
        {
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
        }

#if UNITY_EDITOR
        /// <summary>Paket sahneye sürüklenince oyun başlamadan, editörde de yerine oturur.</summary>
        [UnityEditor.InitializeOnLoadMethod]
        private static void SnapInEditor()
        {
            UnityEditor.EditorApplication.hierarchyChanged += () =>
            {
                if (Application.isPlaying) return;

                foreach (SnapToOrigin package in FindObjectsByType<SnapToOrigin>())
                {
                    package.Snap();
                }
            };
        }
#endif
    }
}
