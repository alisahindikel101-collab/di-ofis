using DiOfis.Interaction;
using DiOfis.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Ekranın ortasındaki nişangâh ve bakılan nesnenin kısa ipucu (ör. "Dosya  [F] Al").
    /// Bir Canvas'a eklenince nişangâhı ve ipucu kutusunu kendisi oluşturur.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public class InteractionHud : MonoBehaviour
    {
        // İpucu yazısındaki renkler: tuş, kazanç, kayıp ve "Paran yetmiyor" gibi nedenler.
        private const string KeyColor = "#FFD24D";
        private const string GainColor = "#8FDE99";
        private const string LossColor = "#FF9A8F";
        private const string NoteColor = "#FFFFFFB4";

        [Header("Referanslar")]
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Image crosshair;
        [SerializeField] private GameObject promptBox;
        [SerializeField] private TMP_Text promptText;

        [Header("Görünüm")]
        [Tooltip("Kapatılırsa yalnızca nişangâh görünür, ipucu yazısı çıkmaz.")]
        [SerializeField] private bool showPrompt = true;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color focusColor = new Color(1f, 0.82f, 0.3f, 1f);
        [Tooltip("Bir nesneye bakınca nişangâh kaç kat büyüsün.")]
        [SerializeField] private float focusScale = 1.8f;

        private void Awake()
        {
            if (interactor == null)
            {
                interactor = FindAnyObjectByType<PlayerInteractor>();
            }
        }

        private void LateUpdate()
        {
            if (interactor == null) return;

            bool usable = interactor.CanUseFocus;
            crosshair.enabled = interactor.CanAct;
            crosshair.color = usable ? focusColor : idleColor;
            crosshair.rectTransform.localScale = Vector3.one * (usable ? focusScale : 1f);

            bool focused = interactor.FocusedItem != null || interactor.FocusedStation != null;
            bool promptVisible = focused && showPrompt;
            if (promptVisible)
            {
                promptText.text = BuildPrompt();
            }
            if (promptBox.activeSelf != promptVisible)
            {
                promptBox.SetActive(promptVisible);
            }
        }

        private string BuildPrompt()
        {
            Carryable item = interactor.FocusedItem;
            Interactable station = interactor.FocusedStation;
            string text = $"<b>{(item != null ? item.DisplayName : station.DisplayName)}</b>";
            if (item != null) text += $"{Colored("[F]", KeyColor)} Al";
            if (station == null) return text;

            // Eldeki eşya nesneye F ile verilir; el boşken nesne sol tıkla kullanılır.
            if (interactor.Held != null) return text + $"{Colored("[F]", KeyColor)} {station.ActionName}";
            if (!station.CanInteract) return text + Colored(station.BlockedReason, NoteColor);

            text += $"{Colored("[Sol Tık]", KeyColor)} {station.ActionName}";
            int money = station.MoneyChange;
            int happiness = station.HappinessChange;
            if (money != 0) text += Colored(ChangeText.Money(money), money > 0 ? GainColor : LossColor);
            if (happiness != 0) text += Colored(ChangeText.Percent(happiness), happiness > 0 ? GainColor : LossColor);
            return text;
        }

        private static string Colored(string text, string color) => $"   <color={color}>{text}</color>";

#if UNITY_EDITOR
        /// <summary>Bileşen eklendiğinde Unity bunu çağırır: eksik parçaları Hierarchy'de oluşturur.</summary>
        private void Reset()
        {
            interactor = FindAnyObjectByType<PlayerInteractor>();

            if (TryGetComponent(out CanvasScaler scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            crosshair = transform.Find("Nisangah") is Transform oldCrosshair
                ? oldCrosshair.GetComponent<Image>()
                : CreateCrosshair();

            if (transform.Find("Ipucu") is Transform oldBox)
            {
                promptBox = oldBox.gameObject;
                promptText = oldBox.GetComponentInChildren<TMP_Text>(true);
            }
            else
            {
                CreatePrompt();
            }
        }

        private Image CreateCrosshair()
        {
            RectTransform rect = CreateChild("Nisangah", transform);
            rect.sizeDelta = new Vector2(9f, 9f);

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            image.color = idleColor;
            image.raycastTarget = false;
            return image;
        }

        private void CreatePrompt()
        {
            RectTransform rect = CreateChild("Ipucu", transform);
            rect.anchoredPosition = new Vector2(0f, -70f);
            promptBox = rect.gameObject;

            Image background = promptBox.AddComponent<Image>();
            background.sprite = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            background.type = Image.Type.Sliced;
            background.color = new Color(0f, 0f, 0f, 0.6f);
            background.raycastTarget = false;

            HorizontalLayoutGroup layout = promptBox.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = promptBox.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI text = CreateChild("Ipucu Yazisi", rect).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = "<b>Dosya</b>   <color=#FFD24D>[F]</color> Al";
            text.fontSize = 26f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            promptText = text;
        }

        private static RectTransform CreateChild(string childName, Transform parent)
        {
            GameObject child = new GameObject(childName, typeof(RectTransform));
            UnityEditor.Undo.RegisterCreatedObjectUndo(child, "Etkileşim arayüzü");
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }
#endif
    }
}
