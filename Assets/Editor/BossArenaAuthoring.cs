using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BossArenaAuthoring
{
    const string Art = "Assets/Animation/Boss-naga/";
    const string Parts = Art + "Boss-Parts-PNG/";
    const string HeadArt = Art + "Boss-Head-Anims/";
    const string AnimationOutput = "Assets/Animation/Boss";
    const string PrefabPath = "Assets/Prefabs/Enemies/Boss.prefab";
    const string ArenaPath = "Assets/Scenes/" + BossArena.SceneName + ".unity";
    const string NextAreaPath = "Assets/Scenes/NextArea.unity";
    const string SamplePath = "Assets/Scenes/SampleScene.unity";
    const string NextAreaName = "NextArea";
    const float Ppu = 100f;
    const float PondWidth = 4f;
    const float PondDepth = 3f;
    const float BankTop = 0.66f;
    const float RoomHalfWidth = 27f;

    // The scene builder is used for the initial scene and is deliberately separate
    // from refreshing animation bindings on the tuned prefab.
    public static void CreateInitialArena()
    {
        if (File.Exists(ArenaPath) || File.Exists(PrefabPath))
            throw new InvalidOperationException("The initial boss scene or prefab already exists.");

        if (!AssetDatabase.IsValidFolder(AnimationOutput))
            AssetDatabase.CreateFolder("Assets/Animation", "Boss");

        Material bossMaterial = MaterialAsset("Assets/Materials/BossHitFlash.mat",
            Shader.Find("Fish The Abyss/2D/Enemy Hit Flash"));
        bossMaterial.SetFloat("_PointSample", 1f);
        bossMaterial.SetFloat("_UseSceneLighting", 0f);
        EditorUtility.SetDirty(bossMaterial);
        Material composite = MaterialAsset("Assets/Materials/BossPixelComposite.mat",
            Shader.Find("Fish The Abyss/2D/Boss Pixel Composite"));
        Scene staging = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(staging);
        GameObject prefab;
        try
        {
            prefab = CreateBoss(bossMaterial);
        }
        finally
        {
            EditorSceneManager.CloseScene(staging, true);
        }
        BuildArena(prefab, composite);
        AssetDatabase.SaveAssets();
        AddToBuild();
        Debug.Log("BossArena and Boss prefab saved.");
    }

    public static void AddNextAreaGate()
    {
        Scene next = EditorSceneManager.OpenScene(NextAreaPath, OpenSceneMode.Single);
        if (next.GetRootGameObjects().Any(go => go.name == "BossArena Gate"))
            return;

        BruteFishingSpawn bruteSpawn = Root(next, "Cave Pond").GetComponentInChildren<BruteFishingSpawn>();
        GameObject gate = new GameObject("BossArena Gate");
        Vector3 spawn = Root(next, "PlayerSpawn").transform.position;
        gate.transform.position = new Vector3(spawn.x - 1.65f, spawn.y + 0.18f);
        SpriteRenderer arch = MakeArch(gate.transform, "Cave Arch");
        SpriteRenderer sealedArch = MakeArch(gate.transform, "Sealed");
        sealedArch.color = new Color(0.42f, 0.50f, 0.60f, 1f);
        GameObject opening = Portal("Enter BossArena (E)", gate.transform, Vector2.zero, BossArena.SceneName);
        opening.SetActive(false);
        BruteVictoryGate unlock = gate.AddComponent<BruteVictoryGate>();
        Set(unlock, "fishingSpawn", bruteSpawn);
        Set(unlock, "openPortal", opening);
        Set(unlock, "lockedVisual", sealedArch.gameObject);
        arch.sortingOrder = 2;
        sealedArch.sortingOrder = 3;
        EditorSceneManager.SaveScene(next);
        Debug.Log("NextArea BossArena gate saved.");
    }

    [MenuItem("Tools/Fish The Abyss/Refresh Boss Animation Bindings")]
    public static void RefreshBossAnimationBindings()
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            BindAnimations(prefab.GetComponentInChildren<BossHead>(true),
                prefab.GetComponentInChildren<BossLaser>(true));
            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    static GameObject CreateBoss(Material bossMaterial)
    {
        var root = new GameObject("Boss");
        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        Boss boss = root.AddComponent<Boss>();
        Set(root.GetComponent<KnockbackReceiver>(), "knockbackMultiplier", 0f);
        BoxCollider2D probe = AddBox(root, new Vector2(1.1f, 0.7f), true);
        probe.enabled = true;

        Transform rig = Child(root.transform, "Body Rig");
        AddKinematicBody(rig.gameObject);
        BossHurtbox bodyHurt = rig.gameObject.AddComponent<BossHurtbox>();
        Set(bodyHurt, "boss", boss);
        JObject data = (JObject)JObject.Parse(File.ReadAllText(Parts + "Boss-Parts-pivots.json"))["parts"];
        Vector2 neck = Pivot(data, "Head");
        var byName = new Dictionary<string, Transform>();
        var bodyRenderers = new List<SpriteRenderer>();
        var headRenderers = new List<SpriteRenderer>();
        var hurt = new List<Collider2D>();
        var tail = new List<BossAttackTrigger>();
        var segments = new Transform[23];

        for (int i = 0; i < segments.Length; i++)
        {
            string name = $"Seg_{i:00}";
            Transform segment = MakePart(data, name, rig, neck, 10 + i, bossMaterial, byName, bodyRenderers);
            segments[22 - i] = segment;
            Vector2 size = PartSize(data, name) * 0.72f;
            hurt.Add(PartCollider(data, name, segment.gameObject, size));
            if (i < 6)
            {
                Vector2 center = CenterFromPivot(data, name);
                tail.Add(DamageTrigger(segment, "Slam", size * 1.3f, center, boss, 0.10f));
            }
        }

        Transform tailFan = MakePart(data, "Tail Fan", byName["Seg_00"], Pivot(data, "Seg_00"),
            0, bossMaterial, byName, bodyRenderers);
        tail.Add(DamageTrigger(tailFan, "Slam", new Vector2(0.74f, 0.9f),
            CenterFromPivot(data, "Tail Fan"), boss, 0.10f));
        foreach (string name in new[] { "Sail Left", "Sail Right", "Pectoral Fin" })
        {
            string parent = NearestSegment(data, name);
            int order = name == "Pectoral Fin" ? 34 : name == "Sail Left" ? 1 : 2;
            MakePart(data, name, byName[parent], Pivot(data, parent), order, bossMaterial, byName, bodyRenderers);
        }

        Transform headPivot = MakePart(data, "Head", rig, neck, 43, bossMaterial, byName, headRenderers);
        MakePart(data, "Jaw", headPivot, neck, 42, bossMaterial, byName, headRenderers);
        AddKinematicBody(headPivot.gameObject);
        BossHurtbox headHurt = headPivot.gameObject.AddComponent<BossHurtbox>();
        Set(headHurt, "boss", boss);
        hurt.Add(PartCollider(data, "Head", headPivot.gameObject, new Vector2(1.12f, 0.62f)));
        Transform mouth = Child(headPivot, "Mouth");
        mouth.localPosition = new Vector2(1.02f, -0.23f);
        BossAttackTrigger bite = DamageTrigger(headPivot, "Chomp", new Vector2(1.47f, 0.72f),
            new Vector2(1.1f, -0.14f), boss, 0.08f);

        Transform animatorRoot = Child(headPivot, "Head Animations");
        Animator animator = animatorRoot.gameObject.AddComponent<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Transform clipArt = Child(animatorRoot, "Clip Sprite");
        SpriteRenderer clip = clipArt.gameObject.AddComponent<SpriteRenderer>();
        clip.sharedMaterial = bossMaterial;
        clip.sortingOrder = 44;
        clip.gameObject.layer = BossPixelCamera.ArtLayer;
        clip.enabled = false;
        headRenderers.Add(clip);

        BossHead head = animatorRoot.gameObject.AddComponent<BossHead>();
        Set(head, "animator", animator);
        Set(head, "head", headRenderers[0]);
        Set(head, "jaw", headRenderers[1]);
        Set(head, "clipRenderer", clip);

        BossChain chain = rig.gameObject.AddComponent<BossChain>();
        Set(chain, "head", headPivot);
        SetArray(chain, "segments", segments);
        BossLaser laser = MakeLaser(root.transform, boss, bossMaterial);
        BindAnimations(head, laser);

        Set(boss, "rig", rig);
        Set(boss, "chain", chain);
        Set(boss, "head", head);
        Set(boss, "mouth", mouth);
        Set(boss, "headHurtbox", headHurt);
        Set(boss, "bodyHurtbox", bodyHurt);
        Set(boss, "knockbackProbe", probe);
        SetArray(boss, "hurtColliders", hurt);
        SetArray(boss, "bodySprites", bodyRenderers);
        SetArray(boss, "headSprites", headRenderers);
        Set(boss, "biteTrigger", bite);
        SetArray(boss, "tailTriggers", tail);
        Set(boss, "laser", laser);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static BossLaser MakeLaser(Transform parent, Boss boss, Material material)
    {
        Transform root = Child(parent, "Water Laser");
        BossLaser laser = root.gameObject.AddComponent<BossLaser>();
        foreach (string part in new[] { "charge", "muzzle", "beam", "impact" })
        {
            SpriteRenderer renderer = Child(root, char.ToUpperInvariant(part[0]) + part.Substring(1))
                .gameObject.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = material;
            renderer.gameObject.layer = BossPixelCamera.ArtLayer;
            renderer.sortingOrder = part == "beam" ? 45 : 46;
            renderer.enabled = false;
            if (part == "beam")
                renderer.drawMode = SpriteDrawMode.Tiled;
            if (part == "charge" || part == "muzzle")
                renderer.transform.localPosition = Vector2.right * 0.64f;
            Set(laser, part, renderer);
        }
        Set(laser, "beamTrigger", DamageTrigger(root, "Beam Damage", Vector2.one, Vector2.zero, boss, 0.10f));
        Set(laser, "maxLength", 64f);
        return laser;
    }

    static void BindAnimations(BossHead head, BossLaser laser)
    {
        string controllerPath = AnimationOutput + "/BossHead.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idle = EnsureState(stateMachine, "Static");
        stateMachine.defaultState = idle;
        Animator animator = head.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        EditorUtility.SetDirty(animator);
        string headMetadata = HeadArt + "Boss-Head-Anims.json";
        if (File.Exists(headMetadata))
        {
            JObject alignment = JObject.Parse(File.ReadAllText(headMetadata));
            Vector2 canvas = ReadVector(alignment["canvas"]);
            Vector2 neck = ReadVector(alignment["neck_pivot_local"]);
            Transform clipSprite = head.transform.Find("Clip Sprite");
            clipSprite.localPosition = ToWorld(canvas * 0.5f - neck);
            EditorUtility.SetDirty(clipSprite);
        }
        else
        {
            Debug.LogWarning("Boss-Head-Anims.json is missing. The head clip alignment needs the neck pivot from this file.");
        }

        foreach ((string state, int count, float rate) in new[] { ("Bite", 10, 10f), ("Spit", 12, 10f), ("Death", 12, 8f) })
        {
            string tag = state.ToLowerInvariant();
            Sprite[] frames = Frames(HeadArt + "Boss-Head-Anims-" + tag + ".png", count, 320, 300,
                state == "Bite" || state == "Spit");
            AnimatorState target = EnsureState(stateMachine, state);
            target.motion = frames.Length > 0 ? WriteClip(state, frames, rate) : null;
            EditorUtility.SetDirty(target);
            Set(head, tag + "Frames", frames.Length);
        }

        foreach ((string name, string tag, int count) in new[]
        {
            ("chargeFrames", "charge", 6), ("muzzleFrames", "muzzle", 4),
            ("loopFrames", "beamloop", 8), ("fadeFrames", "beamfade", 3), ("impactFrames", "impact", 6)
        })
        {
            SetArray(laser, name, Frames(Art + "Boss-Spit-Laser-" + tag + ".png", count, 128, 112));
        }
    }

    static Sprite[] Frames(string path, int count, int width, int height, bool allowOneMissingFrame = false)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(sprite => int.TryParse(sprite.name.Split('_').Last(), out int index) ? index : int.MaxValue)
            .ToArray();
        bool validCount = sprites.Length == count || allowOneMissingFrame && sprites.Length == count - 1;
        bool matches = validCount && sprites.Select((sprite, i) =>
            sprite.rect.width == width && sprite.rect.height == height && sprite.name.EndsWith("_" + i)).All(value => value);
        if (matches)
            return sprites;

        string expected = allowOneMissingFrame ? $"{count} or {count - 1}" : count.ToString();
        Debug.LogWarning($"{Path.GetFileName(path)} has {sprites.Length} imported slices. Expected {expected} numbered {width}×{height} slices. Binding left empty.");
        return Array.Empty<Sprite>();
    }

    static AnimatorState EnsureState(AnimatorStateMachine machine, string name)
    {
        AnimatorState existing = machine.states.Select(child => child.state).FirstOrDefault(state => state.name == name);
        return existing != null ? existing : machine.AddState(name);
    }

    static AnimationClip WriteClip(string name, Sprite[] sprites, float rate)
    {
        string path = AnimationOutput + "/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.frameRate = rate;
        var keys = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / rate, value = sprites[i] };
        var binding = EditorCurveBinding.PPtrCurve("Clip Sprite", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static Transform MakePart(JObject data, string name, Transform parent, Vector2 parentPivot, int order,
        Material material, Dictionary<string, Transform> pieces, List<SpriteRenderer> renderers)
    {
        Transform pivot = Child(parent, name);
        pivot.localPosition = ToWorld(Pivot(data, name) - parentPivot);
        string spritePath = Parts + name.Replace(' ', '_') + ".png";
        JToken part = data[name];
        Vector2 cel = new Vector2((float)part["cel_x"], (float)part["cel_y"]);
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(spritePath).OfType<Sprite>()
            .OrderBy(sprite => sprite.name).ToArray();
        if (sprites.Length == 0)
            throw new InvalidOperationException(spritePath + " has no imported sprites.");

        foreach (Sprite sprite in sprites)
        {
            Transform artwork = Child(pivot, sprites.Length == 1 ? "Sprite" : sprite.name);
            Vector2 topLeft = new Vector2(sprite.rect.x, (float)part["h"] - sprite.rect.yMax);
            Vector2 spritePivot = new Vector2(sprite.pivot.x, sprite.rect.height - sprite.pivot.y);
            artwork.localPosition = ToWorld(cel + topLeft + spritePivot - Pivot(data, name));
            artwork.gameObject.layer = BossPixelCamera.ArtLayer;
            SpriteRenderer renderer = artwork.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderers.Add(renderer);
        }
        pieces.Add(name, pivot);
        return pivot;
    }

    static Vector2 ReadVector(JToken pair) => new Vector2((float)pair[0], (float)pair[1]);

    static Vector2 Pivot(JObject data, string name) => ReadVector(data[name]["pivot_canvas"]);

    static Vector2 PartSize(JObject data, string name) =>
        new Vector2((float)data[name]["w"], (float)data[name]["h"]) / Ppu;

    static Vector2 CenterFromPivot(JObject data, string name)
    {
        JToken part = data[name];
        return ToWorld(new Vector2((float)part["cel_x"], (float)part["cel_y"]) - Pivot(data, name)) +
            Vector2.Scale(PartSize(data, name), new Vector2(0.5f, -0.5f));
    }

    static Vector2 ToWorld(Vector2 pixels) => new Vector2(pixels.x, -pixels.y) / Ppu;

    static string NearestSegment(JObject data, string name)
    {
        Vector2 pivot = Pivot(data, name);
        return Enumerable.Range(0, 23).Select(i => $"Seg_{i:00}")
            .OrderBy(segment => (Pivot(data, segment) - pivot).sqrMagnitude).First();
    }

    static Collider2D PartCollider(JObject data, string name, GameObject target, Vector2 size)
    {
        BoxCollider2D box = AddBox(target, size, true);
        box.offset = CenterFromPivot(data, name);
        box.enabled = false;
        return box;
    }

    static BossAttackTrigger DamageTrigger(
        Transform parent, string name, Vector2 size, Vector2 offset, Boss boss, float hitStopSeconds = 0f)
    {
        Transform trigger = Child(parent, name);
        trigger.gameObject.layer = LayerMask.NameToLayer("BruteAttack");
        BoxCollider2D box = AddBox(trigger.gameObject, size, true);
        box.offset = offset;
        box.enabled = false;
        BossAttackTrigger damage = trigger.gameObject.AddComponent<BossAttackTrigger>();
        Set(damage, "boss", boss);
        Set(damage, "hitStopSeconds", hitStopSeconds);
        return damage;
    }

    static void AddKinematicBody(GameObject target)
    {
        Rigidbody2D body = target.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.useFullKinematicContacts = true;
    }

    static void BuildArena(GameObject bossPrefab, Material compositeMaterial)
    {
        Scene next = EditorSceneManager.OpenScene(NextAreaPath, OpenSceneMode.Single);
        Scene sample = EditorSceneManager.OpenScene(SamplePath, OpenSceneMode.Additive);
        Scene arena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(arena);

        GameObject pond = Object.Instantiate(Root(next, "Cave Pond"));
        SceneManager.MoveGameObjectToScene(pond, arena);
        pond.name = "Cave Pond";
        pond.transform.position = new Vector3(0f, -0.24f, 5f);
        pond.transform.localScale = new Vector3(PondWidth, PondDepth, 1f);
        SpriteRenderer water = pond.GetComponent<SpriteRenderer>();
        water.color = new Color(1f, 1f, 1f, 0.78f);
        float pondHalfWidth = water.bounds.extents.x;
        float pondCenter = RoomHalfWidth - pondHalfWidth;
        pond.transform.position += Vector3.right * pondCenter;
        SetPondBox(pond.transform, "water", new Vector2(0f, -0.94f), new Vector2(4.89f, 2.05f));
        SetPondBox(pond.transform, "colider-left", new Vector2(-2.8f, -0.86f), new Vector2(0.8f, 2.32f));
        SetPondBox(pond.transform, "colider-right", new Vector2(2.8f, -0.86f), new Vector2(0.8f, 2.32f));
        SetPondBox(pond.transform, "colider-bottom", new Vector2(0f, -2.10f), new Vector2(6.4f, 0.34f));
        Transform leftSpot = pond.transform.Find("canFishLeft");
        Object.DestroyImmediate(leftSpot.GetComponentInChildren<BruteFishingSpawn>().gameObject);
        leftSpot.localPosition = new Vector3(-2.68f, 0.52f);
        leftSpot.localScale = Vector3.one;
        leftSpot.GetComponent<BoxCollider2D>().size = new Vector2(0.52f, 0.57f);
        Transform rightSpot = Object.Instantiate(leftSpot.gameObject, pond.transform).transform;
        rightSpot.name = "canFishRight";
        rightSpot.localPosition = new Vector3(2.68f, 0.52f);
        Transform bossSpawnPoint = Child(pond.transform, "Boss Spawn Point");
        bossSpawnPoint.position = new Vector3(pondCenter, 0.85f, 0f);

        GameObject cave = new GameObject("Cave Chamber");
        SpriteRenderer floorArt = Root(next, "NextArea_Ground").GetComponent<SpriteRenderer>();
        SpriteRenderer wallArt = Root(next, "walls").GetComponent<SpriteRenderer>();
        SpriteRenderer backdrop = Root(next, "NextArea_Background (1)").GetComponent<SpriteRenderer>();
        Material caveMaterial = floorArt.sharedMaterial;
        Sprite ceiling = WorldSprite("ceilling", 0);
        Sprite ledge = WorldSprite("platform", 0);
        var background = new List<Transform>();
        for (int i = -1; i <= 1; i++)
        {
            SpriteRenderer wall = MakeTile(cave.transform, "Cave Backdrop", backdrop.sprite, backdrop.sharedMaterial,
                new Vector2(22f * i, 3.4f), new Vector2(22.08f, 24f), 0);
            wall.flipX = i != 0;
            wall.color = new Color(0.69f, 0.77f, 0.90f);
            background.Add(wall.transform);
        }

        float bankWidth = 2f * pondCenter;
        const int bankTiles = 6;
        float tileWidth = bankWidth / bankTiles;
        for (int i = 0; i < bankTiles; i++)
            MakeTile(cave.transform, "Bank Ground", floorArt.sprite, caveMaterial,
                new Vector2(-RoomHalfWidth + (i + 0.5f) * tileWidth, BankTop - 0.41f),
                new Vector2(tileWidth, 0.82f), 4);
        float bankSection = bankWidth * 0.5f;
        Solid(cave.transform, "Left Bank", new Vector2(-RoomHalfWidth + 0.5f * bankSection, BankTop - 0.55f),
            new Vector2(bankSection, 1.1f));
        Solid(cave.transform, "Left Bank Extension", new Vector2(-RoomHalfWidth + 1.5f * bankSection, BankTop - 0.55f),
            new Vector2(bankSection, 1.1f));

        foreach (int side in new[] { -1, 1 })
        {
            Solid(cave.transform, side < 0 ? "Left Wall" : "Right Wall",
                new Vector2(side * 27.65f, 3f), new Vector2(1.3f, 19f));
            for (int i = 0; i < 12; i++)
                MakeTile(cave.transform, "Wall Tile", wallArt.sprite, caveMaterial,
                    new Vector2(side * 27.31f, -6.07f + i * 1.68f), new Vector2(1.22f, 1.68f), 4);

            foreach ((float x, float y) in new[] { (6.7f, 1.48f), (2.2f, 1.12f) })
            {
                float ledgeX = pondCenter + side * x;
                SpriteRenderer slab = MakeTile(cave.transform, "Dodge Ledge", ledge, caveMaterial,
                    new Vector2(ledgeX, y), new Vector2(2.6f, 0.56f), 4);
                slab.flipX = side < 0;
                Solid(cave.transform, "Ledge Collider", new Vector2(ledgeX, y + 0.14f), new Vector2(2.5f, 0.24f));
            }
        }

        Solid(cave.transform, "Ceiling", new Vector2(0f, 13.1f), new Vector2(56f, 1.2f));
        for (int i = -9; i <= 9; i++)
        {
            SpriteRenderer tile = MakeTile(cave.transform, "Ceiling Tile", ceiling, caveMaterial,
                new Vector2(i * 3f, 13.08f), new Vector2(3f, 1.9f), 4);
            tile.flipX = i % 2 == 0;
        }
        Solid(cave.transform, "Foundation", new Vector2(0f, -7.05f), new Vector2(55f, 1.1f));

        GameObject light = Object.Instantiate(Root(sample, "Global Light 2D"));
        SceneManager.MoveGameObjectToScene(light, arena);
        light.name = "Global Light 2D";
        GameObject cameraRoot = Object.Instantiate(Root(next, "Main Camera"));
        SceneManager.MoveGameObjectToScene(cameraRoot, arena);
        cameraRoot.name = "Main Camera";
        Camera camera = cameraRoot.GetComponent<Camera>();
        GameObject spawn = new GameObject("PlayerSpawn");
        spawn.transform.position = new Vector3(-24f, 1.55f, 0f);
        camera.transform.position = spawn.transform.position + new Vector3(2f, 0.24f, -10f);

        GameObject mc = Object.Instantiate(Root(sample, "MC"));
        SceneManager.MoveGameObjectToScene(mc, arena);
        mc.name = "MC (Direct Play)";
        mc.transform.position = spawn.transform.position;
        CharMovement character = mc.GetComponent<CharMovement>();
        GameObject fishingEnemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/enemy-lizzard.prefab");
        Set(character, "followCamera", camera);
        Set(character, "enemyTemplate", fishingEnemy);
        Set(character, "enemy2Template", (Object)null);
        Set(character, "enemySpawnPointLeftSecond", (Object)null);
        Set(character, "enemySpawnPointRightSecond", (Object)null);

        GameObject leftSpawn = new GameObject("Left Fishing Landing");
        leftSpawn.transform.position = new Vector2(pondCenter - 11.8f, 1.25f);
        GameObject rightSpawn = new GameObject("Right Fishing Landing");
        rightSpawn.transform.position = new Vector2(pondCenter + 11.8f, 1.25f);
        Set(character, "enemySpawnPointLeft", leftSpawn.transform);
        Set(character, "enemySpawnPointRight", rightSpawn.transform);

        var entrance = new GameObject("Entrance Arch");
        entrance.transform.position = new Vector2(-25.3f, 1.6f);
        MakeArch(entrance.transform, "Cave Arch");
        GameObject exit = Portal("Return to NextArea (E)", entrance.transform, Vector2.zero, NextAreaName);

        GameObject barrier = Solid(cave.transform, "Fight Barrier", new Vector2(-19.4f, 6.57f), new Vector2(0.62f, 11.83f));
        for (int i = 0; i < 8; i++)
        {
            SpriteRenderer tile = MakeTile(barrier.transform, "Gate Stone", wallArt.sprite, caveMaterial,
                new Vector2(0f, -5.18f + i * 1.48f), new Vector2(0.9f, 1.48f), 4);
            tile.color = new Color(0.54f, 0.69f, 0.75f);
        }
        barrier.SetActive(false);

        BossArena encounter = new GameObject("Boss Encounter").AddComponent<BossArena>();
        Set(encounter, "bossPrefab", bossPrefab.GetComponent<Boss>());
        Set(encounter, "bossSpawnPoint", bossSpawnPoint);
        Set(encounter, "arenaCamera", camera);
        Set(encounter, "barrier", barrier);
        Set(encounter, "returnPortal", exit);
        Set(encounter, "leftFishingSpawn", leftSpawn.transform);
        Set(encounter, "rightFishingSpawn", rightSpawn.transform);
        Set(encounter, "fishingEnemyTemplate", fishingEnemy);
        Set(encounter, "swimBounds", new Rect(pondCenter - 8.5f, -0.7f, 17f, 2.2f));
        Rect headReach = new Rect(pondCenter - 13f, -0.7f, 26f, 6.8f);
        headReach.xMax = Mathf.Min(headReach.xMax, RoomHalfWidth - 2f);
        Set(encounter, "headReach", headReach);
        SetArray(encounter, "parallaxBackgrounds", background);
        AddPixelCamera(camera, compositeMaterial);

        EditorSceneManager.SaveScene(arena, ArenaPath);
        EditorSceneManager.CloseScene(next, true);
        EditorSceneManager.CloseScene(sample, true);
    }

    static void AddPixelCamera(Camera main, Material material)
    {
        var pass = new GameObject("Boss Pixel Camera");
        Camera camera = pass.AddComponent<Camera>();
        camera.CopyFrom(main);
        camera.depth = main.depth - 1;
        camera.backgroundColor = Color.clear;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.cullingMask = 1 << BossPixelCamera.ArtLayer;
        camera.allowHDR = camera.allowMSAA = false;
        camera.enabled = false;
        pass.transform.position = main.transform.position;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Boss Pixel Composite";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 2;
        renderer.enabled = false;

        BossPixelCamera setup = main.gameObject.AddComponent<BossPixelCamera>();
        Set(setup, "sourceCamera", main);
        Set(setup, "bossCamera", camera);
        Set(setup, "composite", renderer);
    }

    static void SetPondBox(Transform pond, string name, Vector2 offset, Vector2 size)
    {
        BoxCollider2D collider = pond.Find(name).GetComponent<BoxCollider2D>();
        collider.offset = offset;
        collider.size = size;
    }

    static SpriteRenderer MakeArch(Transform parent, string name)
    {
        var arch = Child(parent, name).gameObject;
        var renderer = arch.AddComponent<SpriteRenderer>();
        renderer.sprite = WorldSprite("Cave-LoadingZone-Arch", 0);
        renderer.sortingOrder = 2;
        arch.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
        return renderer;
    }

    static GameObject Portal(string name, Transform parent, Vector2 position, string destination)
    {
        Transform door = Child(parent, name);
        door.localPosition = position;
        AddBox(door.gameObject, new Vector2(1.45f, 2.6f), true);
        SceneLoadingPortal portal = door.gameObject.AddComponent<SceneLoadingPortal>();
        Set(portal, "destinationScene", destination);
        return door.gameObject;
    }

    static GameObject Solid(Transform parent, string name, Vector2 position, Vector2 size)
    {
        Transform solid = Child(parent, name);
        solid.localPosition = position;
        AddBox(solid.gameObject, size, false);
        return solid.gameObject;
    }

    static SpriteRenderer MakeTile(Transform parent, string name, Sprite sprite, Material material,
        Vector2 position, Vector2 size, int order)
    {
        Transform transform = Child(parent, name);
        transform.localPosition = position;
        Vector3 sourceSize = sprite.bounds.size;
        transform.localScale = new Vector3(size.x / sourceSize.x, size.y / sourceSize.y, 1f);
        SpriteRenderer renderer = transform.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        return renderer;
    }

    static Sprite WorldSprite(string name, int index) => AssetDatabase.LoadAllAssetsAtPath(
        "Assets/Animation/WORLD/" + name + ".png").OfType<Sprite>().Single(sprite => sprite.name == name + "_" + index);

    static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().Single(go => go.name == name);

    static void AddToBuild()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (!scenes.Any(scene => scene.path == ArenaPath))
            EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(ArenaPath, true)).ToArray();
    }

    static Transform Child(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static BoxCollider2D AddBox(GameObject target, Vector2 size, bool isTrigger)
    {
        BoxCollider2D box = target.AddComponent<BoxCollider2D>();
        box.size = size;
        box.isTrigger = isTrigger;
        return box;
    }

    static Material MaterialAsset(string path, Shader shader)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        var material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void Set(Object target, string field, Object value)
    {
        var properties = new SerializedObject(target);
        properties.FindProperty(field).objectReferenceValue = value;
        properties.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Set(Object target, string field, float value)
    {
        var properties = new SerializedObject(target);
        if (properties.FindProperty(field).propertyType == SerializedPropertyType.Integer)
            properties.FindProperty(field).intValue = (int)value;
        else
            properties.FindProperty(field).floatValue = value;
        properties.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Set(Object target, string field, string value)
    {
        var properties = new SerializedObject(target);
        properties.FindProperty(field).stringValue = value;
        properties.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Set(Object target, string field, Rect value)
    {
        var properties = new SerializedObject(target);
        properties.FindProperty(field).rectValue = value;
        properties.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray<T>(Object target, string field, IEnumerable<T> values) where T : Object
    {
        var properties = new SerializedObject(target);
        SerializedProperty array = properties.FindProperty(field);
        var items = values.ToArray();
        array.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        properties.ApplyModifiedPropertiesWithoutUndo();
    }
}
