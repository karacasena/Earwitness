using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// Earwitness > Build Scene: Mixer'ı ve oyun sahnesini sıfırdan kurar.
/// DİKKAT: Tekrar çalıştırılırsa Earwitness.unity içinde elle yapılan değişiklikler silinir.
public static class EarwitnessBuilder
{
    const string ScenePath = "Assets/Scenes/Earwitness.unity";
    const string MixerPath = "Assets/Audio/MainMixer.mixer";

    static AudioMixer mixer;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("Earwitness/Build Scene")]
    public static void BuildMenu()
    {
        if (EditorUtility.DisplayDialog("Earwitness", "Rebuild the scene? Manual changes in Earwitness.unity will be lost.", "Rebuild", "Cancel"))
            Build();
    }

    public static void Build()
    {
        ConfigureClips();
        mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (mixer == null) mixer = CreateMixer();
        BuildScene();
    }

    // ---------------------------------------------------------------- Ses
    static void ConfigureClips()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            bool stereo = path.Contains("/Music/") || path.Contains("room_tone");
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad; // teyp GetData kullandığı için gerekli
            s.compressionFormat = stereo ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            s.quality = 0.9f;
            imp.defaultSampleSettings = s;
            imp.forceToMono = !stereo;
            imp.SaveAndReimport();
        }
    }

    // Unity'de Mixer oluşturmak için açık API yok; editörün iç sınıfı kullanılıyor.
    static AudioMixer CreateMixer()
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        Type ct = typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
        object c = ct.GetMethod("CreateMixerControllerAtPath", F).Invoke(null, new object[] { MixerPath });
        object master = ct.GetProperty("masterGroup", F).GetValue(c, null);
        object snapshot = ct.GetProperty("TargetSnapshot", F).GetValue(c, null);

        var levels = new[] {
            new KeyValuePair<string, float>("Music", -6f), new KeyValuePair<string, float>("Ambience", -4f),
            new KeyValuePair<string, float>("SFX", -2f), new KeyValuePair<string, float>("Foley", 0f),
            new KeyValuePair<string, float>("UI", -6f) };
        var groups = new List<object> { master };
        foreach (var l in levels)
        {
            object g = ct.GetMethod("CreateNewGroup", F).Invoke(c, new object[] { l.Key, false });
            ct.GetMethod("AddChildToParent", F).Invoke(c, new[] { g, master });
            groups.Add(g);
            g.GetType().GetMethod("SetValueForVolume", F).Invoke(g, new[] { c, snapshot, (object)l.Value });
        }
        // Mixer penceresinde bütün gruplar görünsün
        PropertyInfo viewsProp = ct.GetProperty("views", F);
        Type viewType = viewsProp.PropertyType.GetElementType();
        var guids = new GUID[groups.Count];
        for (int i = 0; i < guids.Length; i++)
            guids[i] = (GUID)groups[i].GetType().GetProperty("groupID", F).GetValue(groups[i], null);
        object view = Activator.CreateInstance(viewType);
        viewType.GetField("guids", F).SetValue(view, guids);
        viewType.GetField("name", F).SetValue(view, "View");
        Array views = Array.CreateInstance(viewType, 1);
        views.SetValue(view, 0);
        viewsProp.SetValue(c, views, null);

        EditorUtility.SetDirty((UnityEngine.Object)c);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(MixerPath);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    static AudioClip Clip(string file)
    {
        string folder = file.StartsWith("foley") ? "Foley" : file.StartsWith("sfx") ? "SFX" :
                        file.StartsWith("amb") ? "Ambience" : file.StartsWith("mus") ? "Music" : "UI";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + folder + "/" + file + ".wav");
        if (clip == null) throw new Exception("Ses bulunamadı: " + file);
        return clip;
    }

    static AudioSource Source(GameObject go, string group, bool is3D, float volume, AudioClip clip = null,
                              bool loop = false, bool playOnAwake = false, float maxDistance = 12f)
    {
        var s = go.AddComponent<AudioSource>();
        s.outputAudioMixerGroup = mixer.FindMatchingGroups("Master/" + group)[0];
        s.clip = clip;
        s.loop = loop;
        s.playOnAwake = playOnAwake;
        s.volume = volume;
        s.spatialBlend = is3D ? 1f : 0f;
        s.rolloffMode = is3D ? AudioRolloffMode.Linear : AudioRolloffMode.Logarithmic;
        s.minDistance = 1f;
        s.maxDistance = maxDistance;
        s.dopplerLevel = 0f;
        return s;
    }

    // ---------------------------------------------------------------- Yardımcılar
    static Material Mat(string name, Color color, float emission = 0f, float gloss = 0.15f)
    {
        Material m;
        if (mats.TryGetValue(name, out m) && m != null) return m;
        string path = "Assets/Materials/" + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Glossiness", gloss);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
    {
        return Prim(PrimitiveType.Cube, name, parent, pos, scale, mat, collider);
    }

    static GameObject Empty(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    static void Table(string name, Transform parent, Vector3 pos, float w, float d, float h, Material mat)
    {
        var t = Empty(name, parent, pos).transform;
        Box("Top", t, new Vector3(0, h - 0.03f, 0), new Vector3(w, 0.06f, d), mat);
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                Box("Leg", t, new Vector3(x * (w / 2 - 0.05f), (h - 0.06f) / 2, z * (d / 2 - 0.05f)), new Vector3(0.07f, h - 0.06f, 0.07f), mat);
    }

    static SoundObject Item(string label, string clip, Transform parent, Vector3 pos, Vector3 colliderCenter, Vector3 colliderSize)
    {
        var go = Empty(label, parent, pos);
        var c = go.AddComponent<BoxCollider>();
        c.center = colliderCenter;
        c.size = colliderSize;
        Source(go, clip.StartsWith("foley") ? "Foley" : "SFX", true, 0.9f);
        var o = go.AddComponent<SoundObject>();
        o.displayName = label;
        o.clip = Clip(clip);
        return o;
    }

    // ---------------------------------------------------------------- Sahne
    static void BuildScene()
    {
        mats.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.085f, 0.09f, 0.13f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color(0.015f, 0.018f, 0.03f);

        var wall = Mat("Wall", new Color(0.33f, 0.36f, 0.36f));
        var floor = Mat("Floor", new Color(0.27f, 0.17f, 0.11f), 0, 0.35f);
        var wood = Mat("Wood", new Color(0.38f, 0.22f, 0.12f), 0, 0.3f);
        var darkWood = Mat("DarkWood", new Color(0.2f, 0.11f, 0.07f), 0, 0.3f);
        var metal = Mat("Metal", new Color(0.55f, 0.55f, 0.58f), 0, 0.7f);
        var brass = Mat("Brass", new Color(0.8f, 0.58f, 0.2f), 0, 0.7f);
        var black = Mat("Black", new Color(0.06f, 0.06f, 0.07f), 0, 0.4f);
        var cream = Mat("Cream", new Color(0.85f, 0.8f, 0.65f));
        var red = Mat("Red", new Color(0.6f, 0.1f, 0.09f), 0, 0.4f);
        var glassMat = Mat("Glass", new Color(0.6f, 0.8f, 0.85f), 0.12f, 0.9f);
        var night = Mat("WindowNight", new Color(0.12f, 0.2f, 0.4f), 1.1f);
        var bulbOff = Mat("BulbOff", new Color(0.2f, 0.12f, 0.1f), 0, 0.6f);
        var bulbOn = Mat("BulbOn", new Color(1f, 0.75f, 0.3f), 2f);
        var lampGlow = Mat("LampGlow", new Color(1f, 0.8f, 0.5f), 1.6f);

        var tile = Mat("Tile", new Color(0.5f, 0.55f, 0.55f), 0, 0.6f);
        var carpet = Mat("Carpet", new Color(0.2f, 0.22f, 0.34f), 0, 0.02f);
        var white = Mat("White", new Color(0.78f, 0.8f, 0.8f), 0, 0.6f);
        var yellow = Mat("Yellow", new Color(0.95f, 0.75f, 0.1f), 0, 0.5f);
        var wallKitchen = Mat("WallKitchen", new Color(0.42f, 0.4f, 0.28f));

        /* Ev planı (x sağa, z yukarı)
              z=4  +----------[çıkış]----------+--------------+
                   |  Salon (teyp)             |  Mutfak      |
             z=-4  +---[ ]---------------------[ ]--+---[ ]---+
                   |  Yatak odası        [ ]  Banyo           |
                   |                     +--------------------+ z=-8
            z=-10  +---------------------+                               */
        var room = new GameObject("House").transform;
        Floor("Living room", room, -5.2f, 5.1f, -4.1f, 4.2f, floor, "wood");
        Floor("Kitchen", room, 5.1f, 10.4f, -4.1f, 4.2f, tile, "tile");
        Floor("Bathroom", room, 3.1f, 10.4f, -8.4f, -4.1f, tile, "tile");
        Floor("Bedroom", room, -5.2f, 3.1f, -10.4f, -4.1f, carpet, "carpet");
        Box("Ceiling", room, new Vector3(2.6f, 3.1f, -3.1f), new Vector3(15.6f, 0.2f, 14.6f), wall);

        WallX("North", room, 4.1f, -5.2f, 10.4f, wall, 0f);
        WallX("Middle", room, -4.1f, -5f, 10.2f, wall, -3.2f, 6.9f);
        WallX("SouthBathroom", room, -8.3f, 3.2f, 10.4f, wallKitchen);
        WallX("SouthBedroom", room, -10.3f, -5.2f, 3.2f, wall);
        WallZ("West", room, -5.1f, -10.2f, 4f, wall);
        WallZ("East", room, 10.3f, -8.2f, 4f, wallKitchen);
        WallZ("LivingKitchen", room, 5.1f, -4f, 4f, wall, -1f);
        WallZ("BedroomBathroom", room, 3.1f, -10.2f, -4.2f, wall, -6.2f);
        Box("Rug", room, new Vector3(0, 0.005f, 0), new Vector3(3.4f, 0.01f, 2.6f), red, false);

        // Koridor ve çıkış
        Floor("Exit", room, -0.9f, 0.9f, 4.2f, 7.2f, floor, "wood");
        Box("HallCeiling", room, new Vector3(0, 2.5f, 5.7f), new Vector3(1.8f, 0.2f, 3f), wall);
        Box("HallL", room, new Vector3(-0.9f, 1.2f, 5.7f), new Vector3(0.2f, 2.5f, 3f), wall);
        Box("HallR", room, new Vector3(0.9f, 1.2f, 5.7f), new Vector3(0.2f, 2.5f, 3f), wall);
        Box("HallEnd", room, new Vector3(0, 1.2f, 7.2f), new Vector3(1.8f, 2.5f, 0.1f), lampGlow);
        PointLight("HallLight", room, new Vector3(0, 2f, 6.2f), new Color(1f, 0.85f, 0.6f), 1.6f, 5f).shadows = LightShadows.Hard;

        var hinge = Empty("DoorPivot", room, new Vector3(-0.7f, 0, 4.1f));
        Box("Door", hinge.transform, new Vector3(0.7f, 1.1f, 0), new Vector3(1.38f, 2.18f, 0.08f), wood);
        Prim(PrimitiveType.Sphere, "Knob", hinge.transform, new Vector3(1.25f, 1.05f, -0.08f), Vector3.one * 0.09f, brass, false);
        var doorSource = Source(Empty("DoorAudio", room, new Vector3(0, 1.1f, 4f)), "SFX", true, 1f, Clip("sfx_door_open_01"), maxDistance: 15f);

        var bulbs = new Renderer[5];
        for (int i = 0; i < 5; i++)
            bulbs[i] = Prim(PrimitiveType.Sphere, "Bulb" + (i + 1), room, new Vector3(-0.8f + i * 0.4f, 2.45f, 3.96f), Vector3.one * 0.15f, bulbOff, false).GetComponent<Renderer>();
        var bulbSource = Source(Empty("BulbAudio", room, new Vector3(0, 2.45f, 3.9f)), "SFX", true, 0.8f, Clip("sfx_bulb_on_01"), maxDistance: 15f);

        // Işıklar
        var lamps = new[] {
            CeilingLamp("LampLiving", room, 0f, 0f, new Color(1f, 0.76f, 0.46f), 1.7f, 9.5f, lampGlow, black),
            CeilingLamp("LampKitchen", room, 7.7f, 0f, new Color(0.95f, 0.9f, 0.7f), 1.15f, 7.5f, lampGlow, black),
            CeilingLamp("LampBedroom", room, -1f, -7.2f, new Color(1f, 0.62f, 0.4f), 1.35f, 8f, lampGlow, black),
            CeilingLamp("LampBathroom", room, 6.7f, -6.2f, new Color(0.75f, 0.92f, 1f), 1.1f, 7f, lampGlow, black) };

        // Pencere, yağmur (3D) ve gök gürültüsü alanı
        Box("Window", room, new Vector3(-4.99f, 1.6f, 0), new Vector3(0.02f, 1.3f, 1.8f), night, false);
        Box("WindowBarV", room, new Vector3(-4.96f, 1.6f, 0), new Vector3(0.05f, 1.3f, 0.06f), darkWood, false);
        Box("WindowBarH", room, new Vector3(-4.96f, 1.6f, 0), new Vector3(0.05f, 0.06f, 1.8f), darkWood, false);
        var moon = PointLight("WindowLight", room, new Vector3(-4.4f, 1.7f, 0), new Color(0.45f, 0.6f, 1f), 0.9f, 6f);
        moon.shadows = LightShadows.Hard;
        Occlude(Source(Empty("RainAudio", room, new Vector3(-4.85f, 1.6f, 0)), "Ambience", true, 0.18f, Clip("amb_rain_window_loop_01"), true, true, 9f));
        var zone = Empty("ThunderZone", room, new Vector3(-3.7f, 1f, 0));
        var zc = zone.AddComponent<BoxCollider>();
        zc.isTrigger = true;
        zc.size = new Vector3(2.4f, 2f, 2.8f);
        var tz = zone.AddComponent<ThunderZone>();
        tz.source = Source(Empty("ThunderAudio", room, new Vector3(-4.9f, 2.2f, 0)), "Ambience", true, 1f, Clip("sfx_thunder_strike_01"), maxDistance: 25f);
        tz.flash = moon;

        // Teyp
        Table("TapeTable", room, Vector3.zero, 1.2f, 0.8f, 0.78f, darkWood);
        var tapeGo = Empty("TapeRecorder", room, new Vector3(0, 0.78f, 0));
        var tc = tapeGo.AddComponent<BoxCollider>();
        tc.center = new Vector3(0, 0.12f, 0);
        tc.size = new Vector3(0.75f, 0.3f, 0.5f);
        Box("Body", tapeGo.transform, new Vector3(0, 0.08f, 0), new Vector3(0.7f, 0.16f, 0.45f), metal, false);
        Box("Panel", tapeGo.transform, new Vector3(0, 0.165f, 0), new Vector3(0.64f, 0.01f, 0.4f), black, false);
        Box("PlayButton", tapeGo.transform, new Vector3(0, 0.18f, -0.15f), new Vector3(0.09f, 0.03f, 0.05f), red, false);
        var reels = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var reel = Prim(PrimitiveType.Cylinder, "Reel", tapeGo.transform, new Vector3(i == 0 ? -0.17f : 0.17f, 0.185f, 0.04f), new Vector3(0.26f, 0.012f, 0.26f), cream, false);
            Box("Spoke", reel.transform, new Vector3(0, 1.1f, 0), new Vector3(0.8f, 0.4f, 0.12f), black, false);
            reels[i] = reel.transform;
        }
        var tape = tapeGo.AddComponent<TapeRecorder>();
        var voiceGo = Empty("Voice", tapeGo.transform, new Vector3(0, 0.2f, 0));
        tape.voice = Source(voiceGo, "SFX", true, 1f, maxDistance: 14f);
        tape.lowPass = voiceGo.AddComponent<AudioLowPassFilter>();
        tape.lowPass.cutoffFrequency = 22000f;
        tape.mechanism = Source(Empty("Mechanism", tapeGo.transform, Vector3.zero), "SFX", true, 0.35f);
        tape.hiss = Source(Empty("Hiss", tapeGo.transform, Vector3.zero), "SFX", true, 0.12f, Clip("sfx_tape_hiss_loop_01"), true);
        tape.buttonClip = Clip("sfx_tape_button_01");
        tape.reels = reels;

        // Eşyalar
        var items = new List<SoundObject>();
        Table("EastTable", room, new Vector3(4.3f, 0, 1.4f), 0.9f, 2.6f, 0.8f, wood);

        var keys = Item("Keys", "foley_keys_shake_01", room, new Vector3(4.15f, 0.8f, 2.2f), new Vector3(0, 0.05f, 0), new Vector3(0.4f, 0.16f, 0.4f));
        for (int i = 0; i < 3; i++)
        {
            var k = Box("Key", keys.transform, Vector3.zero, new Vector3(0.035f, 0.012f, 0.2f), brass, false);
            k.transform.localRotation = Quaternion.Euler(0, -35 + i * 35, 0);
            k.transform.localPosition = k.transform.localRotation * new Vector3(0, 0.02f + i * 0.008f, -0.1f);
        }
        Prim(PrimitiveType.Cylinder, "Ring", keys.transform, new Vector3(0, 0.03f, 0.02f), new Vector3(0.11f, 0.01f, 0.11f), metal, false);
        items.Add(keys);

        var glass = Item("Glass", "foley_glass_tap_01", room, new Vector3(9.6f, 0.9f, 0.6f), new Vector3(0, 0.13f, 0), new Vector3(0.28f, 0.28f, 0.28f));
        Prim(PrimitiveType.Cylinder, "Cup", glass.transform, new Vector3(0, 0.12f, 0), new Vector3(0.14f, 0.12f, 0.14f), glassMat, false);
        items.Add(glass);

        var drawer = Item("Drawer", "foley_drawer_open_01", room, new Vector3(2.6f, 0, -8.6f), new Vector3(0, 0.5f, 0), new Vector3(0.8f, 1f, 1.2f));
        Box("Body", drawer.transform, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 1f, 1.2f), wood, false);
        for (int i = 0; i < 3; i++)
        {
            Box("Front", drawer.transform, new Vector3(-0.36f - (i == 2 ? 0.08f : 0f), 0.2f + i * 0.3f, 0), new Vector3(i == 2 ? 0.2f : 0.04f, 0.26f, 1.08f), darkWood, false);
            Prim(PrimitiveType.Sphere, "Handle", drawer.transform, new Vector3(i == 2 ? -0.56f : -0.4f, 0.2f + i * 0.3f, 0), Vector3.one * 0.06f, brass, false);
        }
        items.Add(drawer);

        var clock = Item("Clock", "sfx_clock_tick_loop_01", room, new Vector3(-1.6f, 1.7f, -3.95f), Vector3.zero, new Vector3(0.6f, 0.6f, 0.2f));
        var rim = Prim(PrimitiveType.Cylinder, "Rim", clock.transform, Vector3.zero, new Vector3(0.56f, 0.04f, 0.56f), darkWood, false);
        rim.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var face = Prim(PrimitiveType.Cylinder, "Face", clock.transform, new Vector3(0, 0, 0.02f), new Vector3(0.48f, 0.04f, 0.48f), cream, false);
        face.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Box("HourHand", clock.transform, new Vector3(0, 0.06f, 0.07f), new Vector3(0.025f, 0.13f, 0.01f), black, false);
        Box("MinuteHand", clock.transform, new Vector3(0.08f, 0, 0.07f), new Vector3(0.18f, 0.018f, 0.01f), black, false);
        Occlude(Source(Empty("TickAudio", clock.transform, new Vector3(0, 0, 0.15f)), "SFX", true, 0.13f, Clip("sfx_clock_tick_loop_01"), true, true, 7f));
        items.Add(clock);

        Table("SouthTable", room, new Vector3(1.4f, 0, -3.5f), 1.6f, 0.8f, 0.8f, wood);
        var book = Item("Book", "foley_book_page_01", room, new Vector3(1.4f, 0.8f, -3.35f), new Vector3(0, 0.08f, 0), new Vector3(0.45f, 0.2f, 0.5f));
        Box("Pages", book.transform, new Vector3(0, 0.05f, 0), new Vector3(0.3f, 0.08f, 0.4f), cream, false);
        Box("CoverTop", book.transform, new Vector3(0, 0.1f, 0), new Vector3(0.33f, 0.02f, 0.43f), red, false);
        Box("CoverBottom", book.transform, new Vector3(0, 0.01f, 0), new Vector3(0.33f, 0.02f, 0.43f), red, false);
        Box("Spine", book.transform, new Vector3(-0.16f, 0.055f, 0), new Vector3(0.02f, 0.11f, 0.43f), red, false);
        items.Add(book);

        Table("WestTableN", room, new Vector3(-4.3f, 0, 2.9f), 0.9f, 1.3f, 0.8f, wood);
        var bell = Item("Bell", "sfx_bell_ring_01", room, new Vector3(-4.15f, 0.8f, 2.8f), new Vector3(0, 0.08f, 0), new Vector3(0.35f, 0.25f, 0.35f));
        Prim(PrimitiveType.Cylinder, "Base", bell.transform, new Vector3(0, 0.015f, 0), new Vector3(0.24f, 0.015f, 0.24f), black, false);
        Prim(PrimitiveType.Sphere, "Dome", bell.transform, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.16f, 0.2f), brass, false);
        Prim(PrimitiveType.Sphere, "Button", bell.transform, new Vector3(0, 0.145f, 0), Vector3.one * 0.04f, metal, false);
        items.Add(bell);

        Table("BedroomTable", room, new Vector3(-4.4f, 0, -6f), 0.8f, 1.1f, 0.8f, wood);
        var mbox = Item("Music box", "sfx_musicbox_play_01", room, new Vector3(-4.25f, 0.8f, -6f), new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.32f, 0.45f));
        Box("Box", mbox.transform, new Vector3(0, 0.08f, 0), new Vector3(0.26f, 0.16f, 0.34f), red, false);
        var lid = Box("Lid", mbox.transform, new Vector3(-0.14f, 0.24f, 0), new Vector3(0.02f, 0.22f, 0.34f), red, false);
        lid.transform.localRotation = Quaternion.Euler(0, 0, 12);
        Box("Trim", mbox.transform, new Vector3(0, 0.165f, 0), new Vector3(0.22f, 0.01f, 0.3f), brass, false);
        items.Add(mbox);

        var phone = Item("Telephone", "sfx_phone_ring_01", room, new Vector3(4.15f, 0.8f, 0.8f), new Vector3(0, 0.1f, 0), new Vector3(0.4f, 0.25f, 0.45f));
        Box("Base", phone.transform, new Vector3(0, 0.05f, 0), new Vector3(0.24f, 0.1f, 0.28f), red, false);
        Box("Handset", phone.transform, new Vector3(0, 0.15f, 0), new Vector3(0.07f, 0.05f, 0.36f), black, false);
        Prim(PrimitiveType.Cylinder, "Dial", phone.transform, new Vector3(-0.08f, 0.1f, 0), new Vector3(0.12f, 0.01f, 0.12f), cream, false);
        items.Add(phone);

        // Mutfak
        Box("Counter", room, new Vector3(9.8f, 0.45f, 0.9f), new Vector3(0.8f, 0.9f, 4.2f), white);
        Box("CounterTop", room, new Vector3(9.78f, 0.89f, 0.9f), new Vector3(0.86f, 0.04f, 4.24f), darkWood);
        var pan = Item("Pan", "foley_pan_hit_01", room, new Vector3(9.6f, 0.91f, 2.1f), new Vector3(-0.1f, 0.06f, 0), new Vector3(0.7f, 0.18f, 0.45f));
        Prim(PrimitiveType.Cylinder, "PanBody", pan.transform, new Vector3(0, 0.03f, 0), new Vector3(0.36f, 0.03f, 0.36f), black, false);
        Prim(PrimitiveType.Cylinder, "PanInside", pan.transform, new Vector3(0, 0.055f, 0), new Vector3(0.31f, 0.008f, 0.31f), metal, false);
        Box("PanHandle", pan.transform, new Vector3(-0.29f, 0.045f, 0), new Vector3(0.26f, 0.025f, 0.05f), black, false);
        items.Add(pan);
        Box("Fridge", room, new Vector3(9.8f, 0.95f, -2.2f), new Vector3(0.8f, 1.9f, 0.9f), white);
        Box("FridgeLine", room, new Vector3(9.39f, 1.3f, -2.2f), new Vector3(0.02f, 0.02f, 0.9f), black, false);
        Box("FridgeHandle", room, new Vector3(9.37f, 1.05f, -2.55f), new Vector3(0.04f, 0.35f, 0.04f), metal, false);
        Occlude(Source(Empty("FridgeAudio", room, new Vector3(9.3f, 0.8f, -2.2f)), "Ambience", true, 0.5f, Clip("amb_fridge_hum_loop_01"), true, true, 6f));
        Table("KitchenTable", room, new Vector3(6.9f, 0, 2.5f), 1.3f, 1f, 0.78f, wood);
        Box("Stool", room, new Vector3(6.9f, 0.23f, 1.5f), new Vector3(0.38f, 0.46f, 0.38f), darkWood);

        // Yatak odası
        Box("BedFrame", room, new Vector3(-1.6f, 0.18f, -9.1f), new Vector3(1.8f, 0.36f, 2.2f), darkWood);
        Box("Mattress", room, new Vector3(-1.6f, 0.44f, -9.05f), new Vector3(1.7f, 0.2f, 2.1f), cream);
        Box("Blanket", room, new Vector3(-1.6f, 0.5f, -8.7f), new Vector3(1.76f, 0.14f, 1.4f), red);
        Box("Pillow", room, new Vector3(-1.6f, 0.58f, -9.8f), new Vector3(1.2f, 0.14f, 0.4f), white);

        // Banyo
        Box("BathOuter", room, new Vector3(9.6f, 0.28f, -6.7f), new Vector3(1.2f, 0.56f, 2.6f), white);
        Box("BathWater", room, new Vector3(9.6f, 0.565f, -6.7f), new Vector3(0.96f, 0.01f, 2.3f), glassMat, false);
        var duck = Item("Rubber duck", "foley_duck_squeak_01", room, new Vector3(9.35f, 0.57f, -6.2f), new Vector3(0, 0.1f, 0), new Vector3(0.35f, 0.3f, 0.35f));
        Prim(PrimitiveType.Sphere, "Body", duck.transform, new Vector3(0, 0.05f, 0), new Vector3(0.16f, 0.12f, 0.22f), yellow, false);
        Prim(PrimitiveType.Sphere, "Head", duck.transform, new Vector3(0, 0.15f, 0.06f), Vector3.one * 0.11f, yellow, false);
        Box("Beak", duck.transform, new Vector3(0, 0.145f, 0.125f), new Vector3(0.05f, 0.02f, 0.05f), red, false);
        duck.transform.localRotation = Quaternion.Euler(0, -120, 0);
        items.Add(duck);
        var tap = Item("Tap", "sfx_tap_water_01", room, new Vector3(5.2f, 0, -7.95f), new Vector3(0, 0.6f, 0), new Vector3(0.7f, 1.2f, 0.6f));
        Box("Pedestal", tap.transform, new Vector3(0, 0.4f, 0), new Vector3(0.25f, 0.8f, 0.25f), white, false);
        Box("Basin", tap.transform, new Vector3(0, 0.84f, 0.03f), new Vector3(0.65f, 0.14f, 0.5f), white, false);
        Box("Pipe", tap.transform, new Vector3(0, 1.0f, -0.12f), new Vector3(0.05f, 0.2f, 0.05f), metal, false);
        Box("Spout", tap.transform, new Vector3(0, 1.08f, -0.03f), new Vector3(0.05f, 0.04f, 0.2f), metal, false);
        Box("Mirror", room, new Vector3(5.2f, 1.75f, -8.19f), new Vector3(0.7f, 0.9f, 0.02f), glassMat, false);
        items.Add(tap);
        Occlude(Source(Empty("DripAudio", room, new Vector3(5.2f, 1f, -7.8f)), "SFX", true, 0.2f, Clip("sfx_tap_drip_loop_01"), true, true, 7f));

        // Tekmelenebilen teneke kutu: çarpışma sesi
        var canGo = Prim(PrimitiveType.Cylinder, "TinCan", room, new Vector3(1.7f, 0.12f, 1.9f), new Vector3(0.16f, 0.11f, 0.16f), metal);
        UnityEngine.Object.DestroyImmediate(canGo.GetComponent<Collider>());
        var canCol = canGo.AddComponent<MeshCollider>();
        canCol.convex = true;
        var rb = canGo.AddComponent<Rigidbody>();
        rb.mass = 0.2f;
        rb.angularDrag = 0.6f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Source(canGo, "Foley", true, 0.8f);
        canGo.AddComponent<CollisionSound>().clips = new[] { Clip("foley_can_hit_01"), Clip("foley_can_hit_02"), Clip("foley_can_hit_03") };

        // Oyuncu
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0, 0.05f, -2f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.75f;
        cc.radius = 0.28f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.stepOffset = 0.15f;
        var camGo = Empty("Main Camera", player.transform, new Vector3(0, 1.6f, 0));
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 68f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<AudioListener>();
        var pc = player.AddComponent<PlayerController>();
        pc.cam = cam;
        pc.footSource = Source(Empty("Feet", player.transform, Vector3.zero), "Foley", true, 0.5f);

        var exit = Empty("ExitZone", room, new Vector3(0, 1f, 6.2f));
        var ec = exit.AddComponent<BoxCollider>();
        ec.isTrigger = true;
        ec.size = new Vector3(1.6f, 2f, 1f);
        exit.AddComponent<ExitZone>();

        // Oyun yöneticisi ve 2D sesler
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.objects = items.ToArray();
        gm.tape = tape;
        gm.doorPivot = hinge.transform;
        gm.lamps = lamps;
        gm.bulbs = bulbs;
        gm.bulbOn = bulbOn;
        gm.doorSource = doorSource;
        gm.bulbSource = bulbSource;
        var audio2D = new GameObject("Audio2D").transform;
        gm.music = Source(Empty("Music", audio2D, Vector3.zero), "Music", false, 0.35f, Clip("mus_tension_loop_01"), true, true);
        gm.roomTone = Source(Empty("RoomTone", audio2D, Vector3.zero), "Ambience", false, 0.3f, Clip("amb_room_tone_loop_01"), true, true);
        gm.heartbeat = Source(Empty("Heartbeat", audio2D, Vector3.zero), "SFX", false, 0f, Clip("sfx_heartbeat_loop_01"), true);
        gm.stinger = Source(Empty("Stinger", audio2D, Vector3.zero), "SFX", false, 0.55f);
        gm.uiSource = Source(Empty("UI", audio2D, Vector3.zero), "UI", false, 0.8f);
        gm.correctClip = Clip("sfx_guess_correct_01");
        gm.wrongClip = Clip("sfx_guess_wrong_01");
        gm.winClip = Clip("ui_game_win_01");
        gm.loseClip = Clip("ui_game_lose_01");

        BuildUI(gm);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    // Duvarlar ayrı katmanda: SoundOcclusion yalnızca duvarlara bakar
    static int WallLayer()
    {
        int layer = LayerMask.NameToLayer("Wall");
        if (layer >= 0) return layer;
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue != "") continue;
            layers.GetArrayElementAtIndex(i).stringValue = "Wall";
            tags.ApplyModifiedProperties();
            return i;
        }
        throw new Exception("Boş katman yok");
    }

    static void Occlude(AudioSource source)
    {
        source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
        source.gameObject.AddComponent<SoundOcclusion>().walls = 1 << WallLayer();
    }

    static void Floor(string name, Transform parent, float x0, float x1, float z0, float z1, Material mat, string surface)
    {
        var f = Box("Floor " + name, parent, new Vector3((x0 + x1) / 2, -0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), mat).AddComponent<FloorSurface>();
        f.roomName = name;
        f.footsteps = new AudioClip[4];
        for (int i = 0; i < 4; i++) f.footsteps[i] = Clip("foley_footstep_" + surface + "_0" + (i + 1));
    }

    // x veya z boyunca duvar; "gaps" kapı boşluklarının orta noktaları (küçükten büyüğe)
    static void WallX(string name, Transform parent, float z, float from, float to, Material mat, params float[] gaps)
    {
        Wall(name, parent, from, to, mat, gaps, (a, len, y, h) => { return new[] { new Vector3(a, y, z), new Vector3(len, h, 0.2f) }; });
    }

    static void WallZ(string name, Transform parent, float x, float from, float to, Material mat, params float[] gaps)
    {
        Wall(name, parent, from, to, mat, gaps, (a, len, y, h) => { return new[] { new Vector3(x, y, a), new Vector3(0.2f, h, len) }; });
    }

    static void Wall(string name, Transform parent, float from, float to, Material mat, float[] gaps, Func<float, float, float, float, Vector3[]> place)
    {
        const float half = 0.7f, door = 2.2f, height = 3f;
        float start = from;
        for (int i = 0; i <= gaps.Length; i++)
        {
            float end = i < gaps.Length ? gaps[i] - half : to;
            var v = place((start + end) / 2, end - start, height / 2, height);
            Box("Wall " + name, parent, v[0], v[1], mat).layer = WallLayer();
            if (i == gaps.Length) break;
            v = place(gaps[i], half * 2, (door + height) / 2, height - door);
            Box("Lintel " + name, parent, v[0], v[1], mat).layer = WallLayer();
            start = gaps[i] + half;
        }
    }

    static Light CeilingLamp(string name, Transform parent, float x, float z, Color color, float intensity, float range, Material glow, Material cord)
    {
        var l = PointLight(name, parent, new Vector3(x, 2.3f, z), color, intensity, range);
        l.shadows = LightShadows.Soft;
        Prim(PrimitiveType.Sphere, name + "Bulb", parent, new Vector3(x, 2.5f, z), Vector3.one * 0.18f, glow, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Box(name + "Cord", parent, new Vector3(x, 2.8f, z), new Vector3(0.02f, 0.45f, 0.02f), cord, false);
        return l;
    }

    static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        var l = Empty(name, parent, pos).AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.renderMode = LightRenderMode.ForcePixel;
        return l;
    }

    // ---------------------------------------------------------------- Arayüz
    static void BuildUI(GameManager gm)
    {
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var hud = Panel("HUD", canvasGo.transform, 0f);
        gm.hudPanel = hud;
        var dot = new GameObject("Crosshair", typeof(Image));
        dot.transform.SetParent(hud.transform, false);
        dot.GetComponent<RectTransform>().sizeDelta = new Vector2(6, 6);
        dot.GetComponent<Image>().raycastTarget = false;
        gm.promptText = Label("Prompt", hud.transform, "", 32, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(900, 100));
        gm.statusText = Label("Status", hud.transform, "", 32, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(900, 60));
        gm.roomText = Label("Room", hud.transform, "", 26, new Vector2(0.5f, 1f), new Vector2(0, -95), new Vector2(900, 50));
        gm.messageText = Label("Message", hud.transform, "", 40, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(1500, 80));

        var menu = Panel("Menu", canvasGo.transform, 0.72f);
        gm.menuPanel = menu;
        Label("Title", menu.transform, "EARWITNESS", 120, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 160));
        Label("Help", menu.transform,
            "Listen to the tape. Search the house for the object that made the sound.\nFive correct guesses open the door. Three mistakes end the game.\n\nWASD / Arrow keys  move      Mouse  look      E  listen      F  choose",
            34, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1400, 230));
        UnityEventTools.AddPersistentListener(MakeButton("Start", menu.transform, new Vector2(0, -170), gm).onClick, gm.StartGame);
        UnityEventTools.AddPersistentListener(MakeButton("Quit", menu.transform, new Vector2(0, -280), gm).onClick, gm.Quit);

        var end = Panel("End", canvasGo.transform, 0.93f);
        gm.endPanel = end;
        gm.endTitle = Label("Title", end.transform, "", 110, new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(1500, 160));
        UnityEventTools.AddPersistentListener(MakeButton("Play again", end.transform, new Vector2(0, -80), gm).onClick, gm.Restart);
        UnityEventTools.AddPersistentListener(MakeButton("Quit", end.transform, new Vector2(0, -190), gm).onClick, gm.Quit);
        end.SetActive(false);
        hud.SetActive(false);
    }

    static GameObject Panel(string name, Transform parent, float alpha)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        if (alpha > 0f) go.AddComponent<Image>().color = new Color(0.01f, 0.012f, 0.02f, alpha);
        return go;
    }

    static Text Label(string name, Transform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(name, typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.95f, 0.91f, 0.82f);
        t.raycastTarget = false;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        return t;
    }

    static Button MakeButton(string text, Transform parent, Vector2 pos, GameManager gm)
    {
        var go = new GameObject(text + "Button", typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(360, 84);
        go.GetComponent<Image>().color = new Color(0.45f, 0.27f, 0.12f);
        Label("Label", go.transform, text, 38, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 80));
        var s = go.AddComponent<UIButtonSound>();
        s.source = gm.uiSource;
        s.hover = Clip("ui_button_hover_01");
        s.click = Clip("ui_button_click_01");
        return go.GetComponent<Button>();
    }
}
