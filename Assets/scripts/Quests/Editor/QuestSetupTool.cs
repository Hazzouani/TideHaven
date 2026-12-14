using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-hulp: bouwt het hele quest-systeem in de open scene met één klik.
/// Menu: TideHaven > Quest System > Setup in deze scene
/// Je kunt het opnieuw uitvoeren: de oude QuestCanvas, Townsfolk NPCs en TestVis worden dan vervangen.
/// Dit script draait alleen in de editor, niet in je build.
/// </summary>
public static class QuestSetupTool
{
    const string QuestFolder = "Assets/Quests";
    const string QuestAssetPath = QuestFolder + "/EersteVangst.asset";
    const string TownsfolkFolder = "Assets/3d Models/Townsfolk_Idle_Animatie/Unity_FBX";
    const string ControllerFolder = "Assets/3d Models/Townsfolk_Idle_Animatie/NPC_Controllers";

    // TideHaven-kleuren: diep zeeblauw, zand, goud, zeegroen
    static readonly Color Navy = new Color32(0x0E, 0x2A, 0x3A, 0xC8);
    static readonly Color NavyDark = new Color32(0x0E, 0x2A, 0x3A, 0xEB);
    static readonly Color Sand = new Color32(0xF4, 0xE9, 0xD3, 0xFF);
    static readonly Color Gold = new Color32(0xE8, 0xB4, 0x4A, 0xFF);

    [MenuItem("TideHaven/Quest System/Setup in deze scene")]
    public static void Setup()
    {
        QuestData quest = CreateExampleQuest();
        QuestManager manager = CreateManager(quest);
        TMP_Text prompt = CreateCanvas();
        CreateTownsfolk(quest, prompt);
        CreateTestFish();

        // Oude test-save weg, zodat je de quest weer vanaf het begin kunt spelen.
        if (manager.useSaveFile && System.IO.File.Exists(manager.SavePath)) System.IO.File.Delete(manager.SavePath);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = manager.gameObject;
        Debug.Log("Quest-systeem staat klaar. Druk op Play, praat met Rafi (E), vang vis (F), open het log met J.");
    }

    // ---------- Quest-asset ----------

    static QuestData CreateExampleQuest()
    {
        if (!AssetDatabase.IsValidFolder(QuestFolder)) AssetDatabase.CreateFolder("Assets", "Quests");

        var quest = AssetDatabase.LoadAssetAtPath<QuestData>(QuestAssetPath);
        if (quest == null)
        {
            quest = ScriptableObject.CreateInstance<QuestData>();
            AssetDatabase.CreateAsset(quest, QuestAssetPath);
        }

        quest.questId = "eerste_vangst";
        quest.title = "Eerste vangst";
        quest.description = "Visser Rafi heeft verse vis nodig voor de markt. Vang drie vissen en breng ze naar hem toe.";
        quest.objectivesInOrder = true;
        quest.objectives = new List<QuestObjective>
        {
            new QuestObjective { description = "Vang vissen", type = ObjectiveType.CatchFish, targetId = "", requiredAmount = 3 },
            new QuestObjective { description = "Breng de vis naar Rafi", type = ObjectiveType.TalkToNpc, targetId = "rafi", requiredAmount = 1 }
        };
        quest.rewardCoins = 50;
        quest.rewardXp = 100;
        quest.startAutomatically = false;

        EditorUtility.SetDirty(quest);
        AssetDatabase.SaveAssets();
        return quest;
    }

    // ---------- Manager ----------

    static QuestManager CreateManager(QuestData quest)
    {
        QuestManager manager = Object.FindAnyObjectByType<QuestManager>();
        if (manager == null)
        {
            var go = new GameObject("QuestSystem");
            Undo.RegisterCreatedObjectUndo(go, "Create QuestSystem");
            manager = go.AddComponent<QuestManager>();
        }
        if (manager.GetComponent<PlayerStats>() == null) manager.gameObject.AddComponent<PlayerStats>();

        if (!manager.allQuests.Contains(quest)) manager.allQuests.Add(quest);
        EditorUtility.SetDirty(manager);
        return manager;
    }

    // ---------- UI ----------

    /// <summary>Bouwt de Canvas met tracker, stats, questlog, melding en prompt. Geeft het prompt-label terug.</summary>
    static TMP_Text CreateCanvas()
    {
        DestroyExisting("QuestCanvas");

        var canvasGo = new GameObject("QuestCanvas", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create QuestCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        // --- Tracker rechtsboven ---
        var tracker = Panel("QuestTracker", root, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(420, 190), Navy);
        Accent(tracker);
        var title = Text("Title", tracker, 28, Gold, true, TextAlignmentOptions.TopLeft);
        Place(title.rectTransform, new Vector2(20, -16), new Vector2(-20, -16), 40);
        var objectives = Text("Objectives", tracker, 22, Sand, false, TextAlignmentOptions.TopLeft);
        Fill(objectives.rectTransform, 20, 14, 20, 60);
        title.text = "Quest";
        objectives.text = "• Doel";

        // --- Munten en XP linksboven ---
        var statsPanel = Panel("Stats", root, new Vector2(0, 1), new Vector2(30, -30), new Vector2(300, 50), Navy);
        var stats = Text("StatsText", statsPanel, 22, Sand, true, TextAlignmentOptions.Center);
        Fill(stats.rectTransform, 12, 6, 12, 6);
        stats.text = "0 munten   0 XP";

        var hud = tracker.gameObject.AddComponent<QuestHUD>();
        hud.panel = tracker.gameObject;
        hud.titleLabel = title;
        hud.objectivesLabel = objectives;
        hud.statsLabel = stats;

        // --- Questlog in het midden ---
        var log = Panel("QuestLog", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 660), NavyDark);
        Accent(log);
        var logTitle = Text("Header", log, 38, Gold, true, TextAlignmentOptions.Top);
        Place(logTitle.rectTransform, new Vector2(30, -22), new Vector2(-30, -22), 50);
        logTitle.text = "Questlog";
        var logContent = Text("Content", log, 24, Sand, false, TextAlignmentOptions.TopLeft);
        Fill(logContent.rectTransform, 40, 60, 40, 90);
        logContent.overflowMode = TextOverflowModes.Truncate;
        var logHint = Text("Hint", log, 18, new Color(Sand.r, Sand.g, Sand.b, 0.6f), false, TextAlignmentOptions.Bottom);
        Fill(logHint.rectTransform, 30, 18, 30, 600);
        logHint.text = "Druk op J om te sluiten";
        log.gameObject.SetActive(false);

        var logUI = canvasGo.AddComponent<QuestLogUI>();
        logUI.panel = log.gameObject;
        logUI.contentLabel = logContent;

        // --- Melding bovenin ---
        var note = Panel("QuestNotification", root, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(560, 116), NavyDark);
        Accent(note);
        var group = note.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        var noteHeader = Text("Header", note, 22, Gold, true, TextAlignmentOptions.Top);
        Place(noteHeader.rectTransform, new Vector2(20, -16), new Vector2(-20, -16), 30);
        var noteBody = Text("Body", note, 26, Sand, true, TextAlignmentOptions.Top);
        Fill(noteBody.rectTransform, 20, 10, 20, 48);
        var notifications = note.gameObject.AddComponent<QuestNotificationUI>();
        notifications.group = group;
        notifications.headerLabel = noteHeader;
        notifications.bodyLabel = noteBody;

        // --- Prompt onderin: paneel met tekst, QuestNpc zet het paneel aan/uit ---
        var promptPanel = Panel("TalkPrompt", root, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(640, 56), NavyDark);
        var prompt = Text("Text", promptPanel, 26, Sand, true, TextAlignmentOptions.Center);
        Fill(prompt.rectTransform, 16, 6, 16, 6);
        prompt.text = "Druk op E om te praten";
        promptPanel.gameObject.SetActive(false);

        return prompt;
    }

    // ---------- Townsfolk NPC's en de test-vis ----------

    /// <summary>Eén townsfolk-personage: bestandsnaam, naam in de game en wat hij/zij zegt.</summary>
    struct Townsperson
    {
        public string file, id, displayName;
        public string[] lines;
        public Townsperson(string file, string displayName, params string[] lines)
        {
            this.file = file;
            id = file.ToLower();
            this.displayName = displayName;
            this.lines = lines;
        }
    }

    // Rafi staat bovenaan: hij is de questgever en komt het dichtst bij de speler.
    static readonly Townsperson[] Townsfolk =
    {
        new Townsperson("Rafi", "Visser Rafi", "Ha, een nieuw gezicht! Kun jij een hengel vasthouden?", "Het tij is goed vandaag. De vis bijt."),
        new Townsperson("Nell", "Visser Nell", "Rafi denkt dat hij de beste visser is. Ha!", "Bij de steiger zitten de grootste makrelen."),
        new Townsperson("Mina", "Mina", "Welkom in TideHaven!", "Ruik je dat? Zeelucht en verse broodjes."),
        new Townsperson("Jules", "Jules", "Ik heb vanochtend een zeehond gezien bij de rotsen.", "Pas op, de stenen bij de kade zijn glad."),
        new Townsperson("Tess", "Tess", "Mooie dag om op het strand te zitten.", "Heb jij de kapel op de heuvel al gezien?"),
        new Townsperson("Oren", "Oren", "Ik verzamel schelpen. Deze is mijn mooiste.", "Morgen komt er een schip binnen, zeggen ze."),
        new Townsperson("Inez", "Koopvrouw Inez", "Verse waar! Nou ja, bijna vers.", "Breng me iets moois van de zee, dan doen we zaken."),
        new Townsperson("Bo", "Winkelier Bo", "Mijn winkel is open van zonsopgang tot de vissers thuis zijn.", "Touw, haken, lantaarns... ik heb het allemaal."),
        new Townsperson("Ada", "Bouwvakker Ada", "De oude steiger moet echt gerepareerd worden.", "Niet over de planken struikelen!"),
        new Townsperson("Emil", "Boer Emil", "Mijn appels zijn de zoetste van het eiland.", "Vis is lekker, maar groente moet ook."),
        new Townsperson("Sana", "Agent Sana", "Alles rustig in de haven. Zo wil ik het houden.", "Heb je iets verdachts gezien? Laat het me weten."),
        new Townsperson("Leif", "Wachter Leif", "Ik houd de zee in de gaten vanaf de wachttoren.", "Halt! ...Grapje. Loop maar door."),
    };

    static void CreateTownsfolk(QuestData quest, TMP_Text prompt)
    {
        DestroyExisting("Havenmeester Bram"); // de oude test-capsule
        DestroyExisting("Townsfolk NPCs");
        if (AssetDatabase.LoadAssetAtPath<Material>(QuestFolder + "/Bram.mat") != null)
            AssetDatabase.DeleteAsset(QuestFolder + "/Bram.mat");
        Physics.SyncTransforms(); // zorgt dat de raycasts hieronder de map goed zien

        var parent = new GameObject("Townsfolk NPCs");
        Undo.RegisterCreatedObjectUndo(parent, "Create Townsfolk NPCs");

        GameObject player = GameObject.Find("Player");
        Vector3 center = player != null ? player.transform.position : Vector3.zero;
        Vector3 forward = player != null ? player.transform.forward : Vector3.forward;
        var usedSpots = new List<Vector3>();

        for (int i = 0; i < Townsfolk.Length; i++)
        {
            Townsperson person = Townsfolk[i];
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{TownsfolkFolder}/{person.file}_Idle.fbx");
            if (model == null)
            {
                Debug.LogWarning($"{person.file}_Idle.fbx niet gevonden in {TownsfolkFolder}, overgeslagen.");
                continue;
            }

            // Rafi recht voor de speler, de rest in een kring eromheen.
            Vector3 spot = i == 0 ? FindSpot(center + forward * 4f, usedSpots, center) : FindSpotAround(center, usedSpots);
            usedSpots.Add(spot);

            // Root: hier zitten de collider en QuestNpc op. Het model hangt eronder.
            var npcGo = new GameObject("NPC - " + person.file);
            npcGo.transform.SetParent(parent.transform, false);
            npcGo.transform.position = spot;
            Vector3 look = center - spot;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) npcGo.transform.rotation = Quaternion.LookRotation(look);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, npcGo.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = GetOrCreateController(person.file, model);
            animator.applyRootMotion = false;

            var body = npcGo.AddComponent<CapsuleCollider>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);

            var npc = npcGo.AddComponent<QuestNpc>();
            npc.npcId = person.id;
            npc.displayName = person.displayName;
            npc.lines = person.lines;
            npc.promptLabel = prompt;
            npc.promptRoot = prompt.transform.parent.gameObject;
            npc.promptFormat = "Druk op <color=#E8B44A>E</color> om te praten met {name}";
            if (person.file == "Rafi") npc.questToGive = quest;
        }
    }

    /// <summary>Een eigen Animator Controller per personage, met zijn eigen idle-clip.</summary>
    static RuntimeAnimatorController GetOrCreateController(string file, GameObject model)
    {
        string path = $"{ControllerFolder}/{file}_NPC.controller";
        var existing = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(ControllerFolder))
            AssetDatabase.CreateFolder("Assets/3d Models/Townsfolk_Idle_Animatie", "NPC_Controllers");

        AnimationClip clip = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model)))
        {
            if (asset is AnimationClip c && !c.name.StartsWith("__preview__")) { clip = c; break; }
        }
        if (clip == null)
        {
            Debug.LogWarning($"Geen animatie gevonden in {file}_Idle.fbx.");
            return null;
        }
        return UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
    }

    /// <summary>Zoekt een vrije plek in een kring rond de speler.</summary>
    static Vector3 FindSpotAround(Vector3 center, List<Vector3> used)
    {
        for (float radius = 6f; radius <= 22f; radius += 2.5f)
        {
            for (int step = 0; step < 24; step++)
            {
                float angle = step * 15f + radius * 7f; // elke ring een beetje gedraaid
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                if (TryGround(center + dir * radius, center, used, out Vector3 spot)) return spot;
            }
        }
        return center + Vector3.right * (2f + used.Count); // noodoplossing
    }

    static Vector3 FindSpot(Vector3 wanted, List<Vector3> used, Vector3 center)
    {
        return TryGround(wanted, center, used, out Vector3 spot) ? spot : FindSpotAround(center, used);
    }

    /// <summary>Grond onder deze plek, niet op een dak, niet in het water, niet in een muur en niet te dicht bij een andere NPC.</summary>
    static bool TryGround(Vector3 point, Vector3 center, List<Vector3> used, out Vector3 spot)
    {
        spot = point;
        if (!Physics.Raycast(point + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore))
            return false;

        if (hit.point.y > center.y + 1.5f || hit.point.y < center.y - 4f) return false;   // dak of zee
        if (hit.collider.name.ToLower().Contains("water")) return false;
        if (Vector3.Angle(hit.normal, Vector3.up) > 25f) return false;                      // te steil

        foreach (Vector3 other in used)
            if (Vector3.Distance(other, hit.point) < 3.5f) return false;

        // Past er een persoon? (geen muur, boom of hek in de weg)
        Vector3 bottom = hit.point + Vector3.up * 0.6f;
        Vector3 top = hit.point + Vector3.up * 1.6f;
        if (Physics.CheckCapsule(bottom, top, 0.4f, ~0, QueryTriggerInteraction.Ignore)) return false;

        spot = hit.point;
        return true;
    }

    static void CreateTestFish()
    {
        DestroyExisting("TestVis");
        var fish = new GameObject("TestVis");
        Undo.RegisterCreatedObjectUndo(fish, "Create TestVis");
        var reporter = fish.AddComponent<FishCatchReporter>();
        reporter.fishId = "vis";
        reporter.testKey = KeyCode.F;
    }

    // ---------- Kleine UI-helpers ----------

    static void DestroyExisting(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing == null)
        {
            // Ook uitgeschakelde objecten vinden
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                if (go.name == name && go.transform.parent == null) { existing = go; break; }
        }
        if (existing != null) Undo.DestroyObjectImmediate(existing);
    }

    static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    /// <summary>Dun gouden streepje bovenaan een paneel.</summary>
    static void Accent(RectTransform panel)
    {
        var go = new GameObject("Accent", typeof(RectTransform));
        go.transform.SetParent(panel, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.sizeDelta = new Vector2(0, 4);
        rect.anchoredPosition = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.color = Gold;
        image.raycastTarget = false;
    }

    static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, bool bold, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = alignment;
        text.richText = true;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    /// <summary>Strook bovenin de ouder, met marges links/rechts en een vaste hoogte.</summary>
    static void Place(RectTransform rect, Vector2 topLeft, Vector2 topRight, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.offsetMin = new Vector2(topLeft.x, topLeft.y - height);
        rect.offsetMax = new Vector2(topRight.x, topRight.y);
    }

    /// <summary>Vult de ouder, met marges (links, onder, rechts, boven).</summary>
    static void Fill(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}
