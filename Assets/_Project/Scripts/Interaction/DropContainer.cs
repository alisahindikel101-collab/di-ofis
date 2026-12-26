using UnityEngine;

namespace DiOfis.Interaction
{
    /// <summary>
    /// İçine eşya atılan kap: çöp kutusu. Oyuncu kaba bakarken F eşyayı ağzından içine bırakır,
    /// sol tık ise eşyayı ağzına düşecek şekilde fırlatır.
    /// Nişan alanını Box Collider belirler; Is Trigger işaretli olmalıdır.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class DropContainer : MonoBehaviour
    {
        [Tooltip("Kabın ağzının ortası (bu objeye göre, metre).")]
        [SerializeField] private Vector3 opening = new Vector3(0f, 0.4f, 0f);

        /// <summary>Kabın ağzının ortası (dünya koordinatında).</summary>
        public Vector3 Opening => transform.TransformPoint(opening);
    }
}
