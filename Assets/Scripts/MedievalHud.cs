using Ilumisoft.HealthSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MedievalHud : MonoBehaviour
{
    private static readonly Color Gold = new Color32(224, 183, 99, 255);
    private static readonly Color Parchment = new Color32(248, 225, 180, 255);
    private static readonly Color Panel = new Color32(39, 22, 17, 221);
    private Health health;
    private PlayerController player;
    private ShootController shooting;
    private TextMeshProUGUI life;
    [SerializeField] private TextMeshProUGUI healing;
    [SerializeField] private TextMeshProUGUI objectives;
    [SerializeField] private TextMeshProUGUI gems;
    private PlayerDeathAndContactDamage checkpoint;
    private Level2Challenge level2;
    [SerializeField] private RectTransform fill;

    public void Initialize(Health source, PlayerController controller, ShootController attacks, TextMeshProUGUI healthLabel)
    {
        health = source;
        player = controller;
        checkpoint = player.GetComponent<PlayerDeathAndContactDamage>();
        shooting = attacks;
        life = healthLabel;
        if (fill == null)
            BuildLayout(healthLabel, controller, attacks);

        LateUpdate();
    }

    private void BuildLayout(TextMeshProUGUI healthLabel, PlayerController controller, ShootController attacks)
    {
        TMP_FontAsset font = healthLabel.font;
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 540);
            scaler.matchWidthOrHeight = 0f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        RectTransform lifePanel = Card("VIDA", new Vector2(0, 1), new Vector2(18, -18), new Vector2(195, 83), font);
        Restyle(healthLabel, lifePanel, new Vector2(8, 5), new Vector2(187, 26), 15, Parchment);
        RectTransform rim = ImageRect("Marco de vida", lifePanel, Gold);
        Fit(rim, new Vector2(12, 31), new Vector2(183, 48));
        RectTransform track = ImageRect("Fondo de vida", rim, new Color32(47, 20, 18, 255));
        Stretch(track, new Vector2(2, 2), new Vector2(-2, -2));
        fill = ImageRect("Vida restante", track, new Color32(151, 37, 43, 255));
        Stretch(fill, Vector2.zero, Vector2.zero);

        RectTransform score = Card("PUNTUACIÓN", Vector2.one, new Vector2(-18, -18), new Vector2(195, 83), font);
        Restyle(controller.textCounter, score, new Vector2(8, 8), new Vector2(187, 55), 32, Gold);

        RectTransform counters = Card(null, new Vector2(0.5f, 0), new Vector2(0, 33), new Vector2(390, 40), font);
        Restyle(attacks.textCounter, counters, new Vector2(8, 3), new Vector2(190, 37), 17, Parchment);
        Restyle(attacks.textVaseCounter, counters, new Vector2(200, 3), new Vector2(382, 37), 17, Parchment);

        RectTransform healingPanel = Card(null, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(258, 31), font);
        healing = Label("Estado de curación", healingPanel, font, new Vector2(4, 2), new Vector2(254, 29), 15, Gold);

        RectTransform objectivePanel = Card(null, Vector2.one, new Vector2(-18, -76), new Vector2(326, 92), font);
        Label("OBJETIVO", objectivePanel, font, new Vector2(8, 68), new Vector2(318, 89), 14, Gold);
        objectives = Label("Objetivo actual", objectivePanel, font, new Vector2(8, 32), new Vector2(318, 71), 16, Parchment);

        counters.name = "Contadores";
        healingPanel.name = "Curación";
        objectivePanel.name = "Objetivo";

        RectTransform controlsPanel = Card(null, Vector2.zero, new Vector2(18, 16), new Vector2(318, 226), font);
        controlsPanel.name = "Controles";
        Label("CONTROLES", controlsPanel, font, new Vector2(14, 194), new Vector2(304, 222), 18, Gold);
        gems = Label("Gemas rojas", objectivePanel, font, new Vector2(8, 4.5f), new Vector2(318, 29.5f), 17, Gold);

        ControlRow(controlsPanel, font, 171, "WASD", "Moverse");
        ControlRow(controlsPanel, font, 146, "Ratón", "Mirar");
        ControlRow(controlsPanel, font, 121, "Espacio", "Saltar");
        ControlRow(controlsPanel, font, 96, "Shift", "Correr");
        ControlRow(controlsPanel, font, 71, "Ctrl / clic izq.", "Atacar");
        ControlRow(controlsPanel, font, 46, "Q / E", "Gema / curar");
        ControlRow(controlsPanel, font, 21, "T", "Abrir puerta");
    }

    private static void ControlRow(RectTransform panel, TMP_FontAsset font, int y, string key, string action)
    {
        TextMeshProUGUI keyLabel = Label(key, panel, font, new Vector2(16, y), new Vector2(137, y + 24), 17, Gold);
        TextMeshProUGUI actionLabel = Label(action, panel, font, new Vector2(143, y), new Vector2(304, y + 24), 17, Parchment);
        keyLabel.alignment = actionLabel.alignment = TextAlignmentOptions.MidlineLeft;
        keyLabel.characterSpacing = actionLabel.characterSpacing = 0;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/MonsterEscape/Guardar HUD en Canvas")]
    private static void SaveLayoutInCanvas()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var source = FindFirstObjectByType<PlayerDeathAndContactDamage>();
        var controller = source != null ? source.GetComponent<PlayerController>() : null;
        var attacks = source != null ? source.GetComponentInChildren<ShootController>() : null;
        if (attacks == null)
            attacks = FindFirstObjectByType<ShootController>();

        var healthLabel = source != null
            ? new UnityEditor.SerializedObject(source).FindProperty("healthText").objectReferenceValue as TextMeshProUGUI
            : null;
        var canvas = healthLabel != null ? healthLabel.GetComponentInParent<Canvas>() : null;
        if (canvas == null || controller == null || attacks == null)
        {
            Debug.LogError("No se encontraron el Canvas y los contadores de MonsterEscape.");
            return;
        }

        if (!canvas.TryGetComponent(out MedievalHud hud))
        {
            hud = canvas.gameObject.AddComponent<MedievalHud>();
            hud.BuildLayout(healthLabel, controller, attacks);
            float maxHealth = source.GetComponent<Health>().MaxHealth;
            healthLabel.text = $"{maxHealth:0} / {maxHealth:0}";
            controller.textCounter.text = "0";
            attacks.textCounter.text = "Dragones  0";
            attacks.textVaseCounter.text = "Jarrones  0";
            hud.healing.text = "[E]  Curación disponible";
            hud.objectives.text = $"Rompe los jarrones  0/{ShootController.VasesRequiredForDoor}";
            hud.gems.text = $"Gemas rojas  0/{PlayerController.RequiredPillarGems}";
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        }

        UnityEditor.Selection.activeGameObject = canvas.gameObject;
    }
#endif

    private void LateUpdate()
    {
        if (health == null || player == null || shooting == null)
            return;

        float ratio = health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 0f;
        fill.anchorMax = new Vector2(ratio, 1f);
        life.SetText("{0:0} / {1:0}", Mathf.CeilToInt(health.CurrentHealth), Mathf.CeilToInt(health.MaxHealth));
        if (player.textCounter != null)
            player.textCounter.SetText("{0:0}", player.TotalScore);
        if (shooting.textCounter != null)
            shooting.textCounter.SetText("Dragones  {0:0}", shooting.DragonsDestroyed);
        if (shooting.textVaseCounter != null)
            shooting.textVaseCounter.SetText("Jarrones  {0:0}", shooting.VasesDestroyed);

        bool inLevel2 = checkpoint != null && checkpoint.IsInLevel2;
        if (!inLevel2)
        {
            gems.gameObject.SetActive(true);
            gems.SetText("Gemas rojas  {0:0}/{1:0}", player.RedGemsCollected, PlayerController.RequiredPillarGems);
        }
        UpdateObjectives();

        if (player.IsHealing)
            healing.text = "[E]  Curando…";
        else if (player.HealingSecondsRemaining > 0f)
            healing.SetText("[E]  Curación en {0:0} s", Mathf.CeilToInt(player.HealingSecondsRemaining));
        else
            healing.text = "[E]  Curación disponible";
    }

    private void UpdateObjectives()
    {
        if (checkpoint != null && checkpoint.IsInLevel2)
        {
            if (level2 == null)
                level2 = FindFirstObjectByType<Level2Challenge>();
            if (level2 == null)
            {
                objectives.text = "Eliminar todos los dragones";
                gems.gameObject.SetActive(false);
                return;
            }

            int remaining = level2.RemainingDragons();
            gems.gameObject.SetActive(remaining > 0);
            if (remaining == 0)
            {
                objectives.text = level2.ShouldVisitRewardPortal ? "Dirígete al portal" : "Toca el cofre";
            }
            else
            {
                objectives.text = "Eliminar todos los dragones";
                gems.SetText("Dragones faltantes  {0:0}", remaining);
            }
        }
        else if (shooting.VasesDestroyed < ShootController.VasesRequiredForDoor)
        {
            objectives.SetText("Rompe los jarrones  {0:0}/{1:0}",
                shooting.VasesDestroyed, ShootController.VasesRequiredForDoor);
        }
        else if (player.TotalScore < PlayerController.DoorScoreRequired)
        {
            objectives.SetText("Consigue {0:0} puntos",
                PlayerController.DoorScoreRequired);
        }
        else if (player.RedGemsCollected < PlayerController.RequiredPillarGems)
        {
            objectives.text = "Recoge las gemas rojas";
        }
        else if (player.AvailableRedGems > 0)
        {
            objectives.SetText("Coloca las gemas [Q]  {0:0}/{1:0}",
                PlayerController.RequiredPillarGems - player.AvailableRedGems, PlayerController.RequiredPillarGems);
        }
        else
        {
            objectives.text = "Cruza el portal al nivel 2";
        }
    }

    private RectTransform Card(string title, Vector2 anchor, Vector2 position, Vector2 size, TMP_FontAsset font)
    {
        RectTransform border = ImageRect(title ?? "Marco del HUD", transform, Panel);
        border.anchorMin = border.anchorMax = border.pivot = anchor;
        border.anchoredPosition = position;
        border.sizeDelta = size;
        border.localScale = Vector3.one * 0.65f;
        Fit(ImageRect("Borde superior", border, Gold), new Vector2(0, size.y - 1), size);
        Fit(ImageRect("Borde inferior", border, Gold), Vector2.zero, new Vector2(size.x, 1));
        Fit(ImageRect("Borde izquierdo", border, Gold), Vector2.zero, new Vector2(1, size.y));
        Fit(ImageRect("Borde derecho", border, Gold), new Vector2(size.x - 1, 0), size);
        if (title != null)
            Label(title, border, font, new Vector2(8, 53), new Vector2(size.x - 8, 81), 16, Gold);

        return border;
    }

    private static RectTransform ImageRect(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    private static TextMeshProUGUI Label(string title, RectTransform parent, TMP_FontAsset font,
        Vector2 min, Vector2 max, float size, Color color)
    {
        var label = new GameObject(title, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = title;
        Restyle(label, parent, min, max, size, color);
        return label;
    }

    private static void Restyle(TextMeshProUGUI label, RectTransform parent, Vector2 min, Vector2 max, float size, Color color)
    {
        if (label == null)
            return;
        label.transform.SetParent(parent, false);
        label.rectTransform.localScale = Vector3.one;
        label.rectTransform.localRotation = Quaternion.identity;
        Fit(label.rectTransform, min, max);
        label.fontSize = size;
        label.enableAutoSizing = false;
        label.fontStyle = FontStyles.Bold;
        label.margin = Vector4.zero;
        label.characterSpacing = 2f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
    }

    private static void Fit(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
