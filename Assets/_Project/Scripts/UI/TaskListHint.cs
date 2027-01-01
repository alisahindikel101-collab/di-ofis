using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.UI
{
    /// <summary>
    /// Görev listesinin bilgi yazısı: liste ekrandayken altında "Q ile gizle",
    /// liste kapalıyken onun yerinde "Q ile görevleri aç" yazar. X ile gizlenir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class TaskListHint : MonoBehaviour
    {
        // Yazının belirme ve silinme süreleri (saniye).
        private const float FadeInTime = 0.3f;
        private const float FadeOutTime = 0.12f;

        [SerializeField] private TMP_Text text;
        [Tooltip("Yazıdaki tuş adlarının rengi.")]
        [SerializeField] private Color keyColor = new Color(1f, 0.82f, 0.3f);

        private TaskList list;
        private Hints hints;
        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 underList;
        private bool writtenForList;

        private void Awake()
        {
            list = GetComponentInParent<TaskList>();
            hints = GetComponentInParent<Hints>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            rect = (RectTransform)transform;
            underList = rect.anchoredPosition;
        }

        private void Start()
        {
            Write(true);
        }

        private void Update()
        {
            // Liste kapalıyken bir satır veya sayaç gelirse yazı ona yer açar.
            bool listShown = list.ShowsAll;
            bool hasPlace = listShown || !list.HasPanelOnScreen;
            bool visible = hints.AreVisible && list.CanShow && hasPlace && listShown == writtenForList;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.deltaTime / (visible ? FadeInTime : FadeOutTime));

            // Yazı ve yeri yalnızca görünmezken değişir.
            if (listShown != writtenForList && group.alpha == 0f) Write(listShown);
        }

        private void Write(bool listShown)
        {
            writtenForList = listShown;
            rect.anchoredPosition = listShown ? underList : list.Rows[0].Position;
            text.text = $"{KeyName(list.ToggleKey)} ile {(listShown ? "gizle" : "görevleri aç")}   {KeyName(hints.ToggleKey)} ile bu yazıyı kapat";
        }

        private string KeyName(Key key) => $"<b><color=#{ColorUtility.ToHtmlStringRGB(keyColor)}>{key}</color></b>";
    }
}
