using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Masasında oturan iş arkadaşı. Şimdilik yalnızca oturur ve hafifçe kıpırdanır; tepkileri ve sözleri ileride buraya gelecek.
    /// Görünüşü Model alt objesidir: yeni karakter gelince yalnızca o değişir.
    /// </summary>
    [DisallowMultipleComponent]
    public class Coworker : MonoBehaviour
    {
        [Tooltip("Kıpırdanma hızı, bu iki değer arasından rastgele seçilir. 1 = hareketin kendi hızı.")]
        [SerializeField] private Vector2 speedRange = new Vector2(0.8f, 1.1f);

        private void Start()
        {
            // Herkes harekete başka bir yerinden ve başka bir hızla başlar; yoksa altı kişi aynı anda bacak sallardı.
            Animator body = GetComponentInChildren<Animator>();
            body.speed = Random.Range(speedRange.x, speedRange.y);
            body.Play(0, 0, Random.value);
        }
    }
}
