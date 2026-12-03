using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class AssemblyPanel : MonoBehaviour
{
    [System.Serializable]
    private struct AngleControl
    {
        public Slider slider;
        public Text label;
        public Text value;
        public Button reset;

        public void Initialize(UnityEngine.Events.UnityAction<float> set)
        {
            slider.onValueChanged.AddListener(set);
            reset.onClick.AddListener(() => set(0f));
        }

        public void Show(float degrees, bool available)
        {
            slider.SetValueWithoutNotify(degrees);
            slider.interactable = available;
            reset.interactable = available && degrees != 0f;
            value.text = available ? $"{degrees:0}°" : "—";
        }
    }

    private static readonly Color Card = new Color32(43, 62, 73, 255);
    private static readonly Color Selected = new Color32(163, 224, 208, 255);
    private static readonly Color Ink = new Color32(15, 34, 39, 255);
    private static readonly Color TextColor = new Color32(229, 240, 239, 255);

    [SerializeField] private RectTransform sidebar;
    [SerializeField] private RectTransform coursePanel;
    [SerializeField] private RectTransform anglePanel;
    [SerializeField] private AngleControl bodyAngle;
    [SerializeField] private AngleControl tireAngle;
    [SerializeField] private RectTransform overlay;
    [SerializeField] private GameObject editingPanel;
    [SerializeField] private GameObject drivingPanel;
    [SerializeField] private Transform bodyOptions;
    [SerializeField] private Transform tireOptions;
    [SerializeField] private Button[] slots;
    [SerializeField] private Text[] axleNumbers;
    [SerializeField] private Text tireSelection;
    [SerializeField] private Text feedback;
    [SerializeField] private Button addTire;
    [SerializeField] private Button removeTire;
    [SerializeField] private Button restoreSample;
    [SerializeField] private Button startDrive;
    [SerializeField] private Button edit;
    [SerializeField] private Button retry;

    private readonly List<(PartDefinition Part, Button Button, Text Caption)> bodyButtons = new();
    private readonly List<(PartDefinition Part, Button Button, Text Caption)> tireButtons = new();
    private AssemblyPrototype assembly;

    public void Initialize(AssemblyPrototype prototype, PartCatalog catalog)
    {
        assembly = prototype;
        foreach (PartDefinition definition in catalog.Parts)
        {
            PartDefinition part = definition;
            bodyButtons.Add(CreatePartButton(bodyOptions, part, "Body ", () => assembly.SelectBody(part)));
            tireButtons.Add(CreatePartButton(tireOptions, part, "Tire ", () => assembly.SelectTire(part)));
        }

        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i].onClick.AddListener(() => assembly.SelectSlot(slot));
        }

        addTire.onClick.AddListener(assembly.AddTire);
        removeTire.onClick.AddListener(assembly.RemoveTire);
        restoreSample.onClick.AddListener(assembly.RestoreSample);
        startDrive.onClick.AddListener(assembly.StartDrive);
        edit.onClick.AddListener(assembly.ReturnToAssembly);
        retry.onClick.AddListener(assembly.Retry);
        if (anglePanel != null)
        {
            bodyAngle.Initialize(assembly.SetBodyAngle);
            tireAngle.Initialize(assembly.SetSelectedTireAngle);
        }
    }

    public bool ContainsPointer(Vector2 position)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(sidebar, position)
            || (coursePanel != null && RectTransformUtility.RectangleContainsScreenPoint(coursePanel, position))
            || (anglePanel != null && anglePanel.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(anglePanel, position));
    }

    public void Refresh()
    {
        bool editing = !assembly.IsDriving;
        editingPanel.SetActive(editing);
        drivingPanel.SetActive(!editing);

        int active = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            bool occupied = assembly.TireAt(i) != null;
            bool selected = occupied && i == assembly.SelectedSlot;
            if (occupied)
            {
                active++;
            }

            var number = slots[i].GetComponentInChildren<Text>();
            number.text = occupied ? (i + 1).ToString() : "-";
            slots[i].interactable = occupied;
            Highlight(slots[i], number, selected);
            axleNumbers[i].enabled = editing && occupied;
            axleNumbers[i].color = selected ? Selected : TextColor;
        }

        PartDefinition tire = assembly.TireAt(assembly.SelectedSlot);
        tireSelection.text = tire == null ? "Tire part" : $"Tire {assembly.SelectedSlot + 1} part";
        if (anglePanel != null)
        {
            anglePanel.gameObject.SetActive(editing);
            bodyAngle.Show(assembly.BodyAngle, editing);
            tireAngle.label.text = tire == null ? "Tire" : $"Tire {assembly.SelectedSlot + 1}";
            tireAngle.Show(assembly.TireAngleAt(assembly.SelectedSlot), editing && tire != null);
        }
        foreach (var option in bodyButtons)
        {
            Highlight(option.Button, option.Caption, option.Part == assembly.BodyPart);
        }

        foreach (var option in tireButtons)
        {
            option.Button.interactable = tire != null;
            Highlight(option.Button, option.Caption, option.Part == tire);
        }

        addTire.interactable = active < assembly.SlotCount;
        removeTire.interactable = tire != null;
        startDrive.interactable = assembly.CanDrive;
        feedback.text = assembly.Feedback;
    }

    private void LateUpdate()
    {
        if (assembly == null || assembly.IsDriving)
        {
            return;
        }

        for (int i = 0; i < axleNumbers.Length; i++)
        {
            Text number = axleNumbers[i];
            if (number.enabled && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                overlay, assembly.AxleScreenPosition(i), null, out Vector2 position))
            {
                number.rectTransform.anchoredPosition = position;
            }
        }
    }

    private (PartDefinition, Button, Text) CreatePartButton(Transform parent, PartDefinition part, string prefix,
        UnityEngine.Events.UnityAction select)
    {
        var root = new GameObject(prefix + part.ObjectId, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        var rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        var layout = root.GetComponent<LayoutElement>();
        layout.minWidth = layout.preferredWidth = 109f;
        layout.preferredHeight = 62f;
        var button = root.GetComponent<Button>();
        button.targetGraphic = root.GetComponent<Image>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(0.88f, 0.94f, 0.95f),
            pressedColor = new Color(0.74f, 0.84f, 0.85f),
            selectedColor = Color.white,
            disabledColor = new Color(0.5f, 0.55f, 0.57f),
            colorMultiplier = 1f,
            fadeDuration = 0.08f
        };
        button.onClick.AddListener(select);

        var art = new GameObject("Sprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        art.rectTransform.SetParent(rect, false);
        art.rectTransform.anchorMin = new Vector2(0.20f, 0f);
        art.rectTransform.anchorMax = new Vector2(0.80f, 1f);
        art.rectTransform.offsetMin = new Vector2(0f, 18f);
        art.rectTransform.offsetMax = new Vector2(0f, -4f);
        art.sprite = part.Sprite;
        art.preserveAspect = true;
        art.raycastTarget = false;

        var caption = new GameObject("Name", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        caption.rectTransform.SetParent(rect, false);
        caption.rectTransform.anchorMin = Vector2.zero;
        caption.rectTransform.anchorMax = new Vector2(1f, 0f);
        caption.rectTransform.pivot = new Vector2(0.5f, 0f);
        caption.rectTransform.offsetMin = new Vector2(3f, 2f);
        caption.rectTransform.offsetMax = new Vector2(-3f, 21f);
        caption.font = tireSelection.font;
        caption.fontSize = 13;
        caption.alignment = TextAnchor.MiddleCenter;
        caption.horizontalOverflow = HorizontalWrapMode.Overflow;
        caption.resizeTextForBestFit = true;
        caption.resizeTextMinSize = 9;
        caption.resizeTextMaxSize = 13;
        caption.text = part.DisplayName;
        caption.raycastTarget = false;
        Highlight(button, caption, false);
        return (part, button, caption);
    }

    private static void Highlight(Button button, Text caption, bool selected)
    {
        button.targetGraphic.color = selected ? Selected : Card;
        caption.color = selected ? Ink : TextColor;
    }
}
