using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

// Main in-game runtime controller. It owns song playback, spawning, input, hit results, and temporary UI.
[DefaultExecutionOrder(-100)]
public sealed class BeatPrototypeController : MonoBehaviour
{
    #region Declarations

    [System.Serializable]
    private sealed class AudioCfg
    {
        // Optional manual override. When empty, the selected song config is used.
        public AudioClip music;
        // Shared hit sound. Loaded from Assets/Resource/kick.mp3 in editor if empty.
        public AudioClip hit;
        [Range(0f, 1.5f)] public float hitVol = 1f;
    }

    [System.Serializable]
    private sealed class EnemyCfg
    {
        // 3-beat and 2-beat enemy visual sizes.
        public Vector3 size = new Vector3(0.45f, 0.45f, 0.45f);
        public Vector3 fastSize = new Vector3(0.68f, 0.68f, 0.68f);
        // Hue sources. BeatEnemy raises saturation while moving.
        public Color color = new Color(1f, 0.22f, 0.16f);
        public Color fastColor = new Color(1f, 0.52f, 0.08f);
        [Range(0f, 1f)] public float startSat = 0.3f;
        [Range(0f, 1f)] public float endSat = 1f;
        public float dist = 7f;
    }

    [System.Serializable]
    private sealed class SpawnCfg
    {
        // These values are overwritten by the selected SongInfo at runtime.
        public float every = 2f;
        public int[] beats = { 2, 3 };
        [Range(0.05f, 1f)] public float movePart = 0.22f;
        [Range(1f, 4f)] public float movePower = 1.65f;
        public float lookAhead = 0.05f;
    }

    [System.Serializable]
    private sealed class HitCfg
    {
        public float window = 0.22f;
        public float hold = 0.14f;
    }

    [System.Serializable]
    private sealed class FxCfg
    {
        public float shakeTime = 0.11f;
        public float shakePower = 0.16f;
        public float punchTime = 0.11f;
        public float punchScale = 1.16f;
    }

    [System.Serializable]
    private sealed class ComboCfg
    {
        [Range(0f, 0.04f)] public float fxBonus = 0.01f;
        [Min(0)] public int fxCap = 30;
    }

    [Header("Grouped Settings")]
    [SerializeField] private AudioCfg audio = new AudioCfg();
    [SerializeField] private EnemyCfg enemy = new EnemyCfg();
    [SerializeField] private SpawnCfg spawn = new SpawnCfg();
    [SerializeField] private HitCfg hit = new HitCfg();
    [SerializeField] private FxCfg fx = new FxCfg();
    [SerializeField] private ComboCfg combo = new ComboCfg();

    // Runtime lookup tables and active objects.
    private readonly Dictionary<BeatDirection, BeatHitbox> hitMap = new Dictionary<BeatDirection, BeatHitbox>();
    private readonly List<BeatEnemy> live = new List<BeatEnemy>();

    private SongInfo song;
    private AudioSource music;
    private AudioSource sfx;
    private Transform player;
    private BeatCameraShake camFx;
    private BeatPunchScale punchFx;
    private TextMesh uiText;

    private double songDsp;
    private int nextBeat;
    private int spawnBeatStep;
    private int hits;
    private int misses;
    private int comboNow;
    private int comboBest;

    // Beat length is calculated from the selected song's BPM.
    // Kanden and zzz can therefore use different timing without changing gameplay code.
    private float BeatSec => 60f / Mathf.Max(1f, song != null ? song.Bpm : 103f);

    #endregion

    #region Unity Lifetime

    private void Start()
    {
        InitSong();
        InitCamera();
        InitPlayer();
        InitHitboxes();
        InitStatus();
        InitAudio();

        spawnBeatStep = Mathf.Max(1, Mathf.RoundToInt(spawn.every / BeatSec));
        nextBeat = 0;

        SpawnGroup(nextBeat);
        nextBeat += spawnBeatStep;
        RefreshStatus();
    }

    private void Update()
    {
        if (audio.music == null || player == null)
        {
            return;
        }

        ReadInput();
        ScheduleSpawns();
    }

    #endregion

    #region Initialization

    private void InitSong()
    {
        // SongChoice is set by the start-screen UI.
        // GameScene uses that selected song; SampleScene is forced to the zzz test song.
        song = SongChoice.GetForScene(SceneManager.GetActiveScene().name);

        // Copy song-specific tuning before spawn scheduling starts.
        // BPM is read through BeatSec, while these values control spawn rate and movement feel.
        spawn.every = song.SpawnEvery;
        spawn.beats = song.TravelBeats;
        spawn.movePart = song.MovePart;
        spawn.movePower = song.MovePower;
    }

    private void InitAudio()
    {
        if (audio.music == null)
        {
            audio.music = LoadClip(song.ResourceName, song.AssetPath);
        }

        if (audio.hit == null)
        {
            audio.hit = LoadClip("kick", "Assets/Resource/kick.mp3");
        }

        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.volume = 1f;
        music.clip = audio.music;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        sfx.volume = 1f;

        if (audio.music == null)
        {
            Debug.LogWarning($"Song clip not found: {song.Title}");
            songDsp = AudioSettings.dspTime;
            return;
        }

        audio.music.LoadAudioData();
        songDsp = AudioSettings.dspTime + 0.1d;
        music.PlayScheduled(songDsp);
    }

    private void InitPlayer()
    {
        GameObject obj = GameObject.Find("Player");
        if (obj == null)
        {
            obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "Player";
            obj.transform.position = new Vector3(0f, -3.14f, 0f);
        }

        player = obj.transform;
        player.position = new Vector3(player.position.x, player.position.y, 0f);

        if (obj.GetComponent<BoxCollider>() == null)
        {
            obj.AddComponent<BoxCollider>();
        }

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = obj.AddComponent<Rigidbody>();
        }

        rb.useGravity = false;
        rb.isKinematic = true;

        punchFx = obj.GetComponent<BeatPunchScale>();
        if (punchFx == null)
        {
            punchFx = obj.AddComponent<BeatPunchScale>();
        }

        BeatVisualUtility.SetMaterial(obj, new Color(0.15f, 0.85f, 1f));
    }

    private void InitCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject obj = new GameObject("Main Camera");
            obj.tag = "MainCamera";
            cam = obj.AddComponent<Camera>();
            obj.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f);

        camFx = cam.GetComponent<BeatCameraShake>();
        if (camFx == null)
        {
            camFx = cam.gameObject.AddComponent<BeatCameraShake>();
        }
    }

    private void InitHitboxes()
    {
        hitMap.Clear();

        for (int i = 0; i < BeatLaneCatalog.All.Length; i++)
        {
            BeatLane lane = BeatLaneCatalog.All[i];
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = $"{lane.Direction} Hitbox";
            obj.transform.SetParent(player, false);
            PlaceHitbox(obj.transform, lane.Direction);

            BoxCollider col = obj.GetComponent<BoxCollider>();
            col.isTrigger = true;

            Rigidbody rb = obj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            BeatVisualUtility.SetMaterial(obj, new Color(1f, 0.9f, 0.1f));

            BeatHitbox box = obj.AddComponent<BeatHitbox>();
            box.Initialize(this, lane.Direction, hit.hold);
            hitMap.Add(lane.Direction, box);
            obj.SetActive(false);
        }
    }

    private void InitStatus()
    {
        GameObject obj = new GameObject("Beat Status");
        obj.transform.position = player.position + new Vector3(0f, 1.35f, 0f);

        uiText = obj.AddComponent<TextMesh>();
        uiText.anchor = TextAnchor.MiddleCenter;
        uiText.alignment = TextAlignment.Center;
        uiText.characterSize = 0.22f;
        uiText.color = Color.white;
    }

    #endregion

    #region Input and Hit Flow

    private void ReadInput()
    {
        bool leftDown = Input.GetKeyDown(KeyCode.LeftArrow);
        bool rightDown = Input.GetKeyDown(KeyCode.RightArrow);
        bool upDown = Input.GetKeyDown(KeyCode.UpArrow);

        bool leftHeld = Input.GetKey(KeyCode.LeftArrow);
        bool rightHeld = Input.GetKey(KeyCode.RightArrow);
        bool upHeld = Input.GetKey(KeyCode.UpArrow);

        bool upRight = upHeld && rightHeld && (upDown || rightDown);
        bool upLeft = upHeld && leftHeld && (upDown || leftDown);

        if (upRight && !upLeft)
        {
            Fire(BeatDirection.UpRight);
            return;
        }

        if (upLeft && !upRight)
        {
            Fire(BeatDirection.UpLeft);
            return;
        }

        if (upRight && upLeft)
        {
            if (rightDown && !leftDown)
            {
                Fire(BeatDirection.UpRight);
            }
            else if (leftDown && !rightDown)
            {
                Fire(BeatDirection.UpLeft);
            }

            return;
        }

        if (leftDown && !upHeld)
        {
            Fire(BeatDirection.Left);
        }

        if (rightDown && !upHeld)
        {
            Fire(BeatDirection.Right);
        }

        if (upDown && !leftHeld && !rightHeld)
        {
            Fire(BeatDirection.Up);
        }
    }

    private void Fire(BeatDirection dir)
    {
        if (hitMap.TryGetValue(dir, out BeatHitbox box))
        {
            box.Fire();
        }
    }

    public bool TryHitEnemy(BeatEnemy target, BeatDirection dir)
    {
        if (target == null || target.IsConsumed || target.Direction != dir)
        {
            return false;
        }

        double now = AudioSettings.dspTime;
        if (!target.CanBeHit(now, hit.window))
        {
            return false;
        }

        hits++;
        comboNow++;
        comboBest = Mathf.Max(comboBest, comboNow);

        float timingMs = (float)((now - target.ArrivalDsp) * 1000.0);
        Debug.Log($"Hit {dir} ({timingMs:+0;-0;0} ms), combo {comboNow}");

        HitFx(target);
        target.Consume();
        live.Remove(target);
        RefreshStatus();
        return true;
    }

    public void RegisterMiss(BeatEnemy target)
    {
        if (target != null)
        {
            live.Remove(target);
        }

        misses++;
        comboNow = 0;
        RefreshStatus();
    }

    private void HitFx(BeatEnemy target)
    {
        float beatBoost = target.TravelBeats <= 2 ? 1.25f : 1f;
        int capped = Mathf.Min(comboNow, Mathf.Max(0, combo.fxCap));
        float comboBoost = 1f + capped * combo.fxBonus;
        float power = beatBoost * comboBoost;

        if (audio.hit != null && sfx != null)
        {
            sfx.pitch = Random.Range(0.96f, 1.04f);
            sfx.PlayOneShot(audio.hit, audio.hitVol);
        }

        if (camFx != null)
        {
            camFx.Shake(fx.shakeTime, fx.shakePower * power);
        }

        if (punchFx != null)
        {
            punchFx.Punch(fx.punchTime, fx.punchScale + (power - 1f) * 0.1f);
        }

        BeatImpactBurst.Spawn(target.transform.position, target.CurrentColor, power);
    }

    #endregion

    #region Spawning

    private void ScheduleSpawns()
    {
        double now = AudioSettings.dspTime;

        while (now >= BeatToDsp(nextBeat) - spawn.lookAhead)
        {
            if (music.clip != null && SongTime(now) > music.clip.length)
            {
                break;
            }

            SpawnGroup(nextBeat);
            nextBeat += spawnBeatStep;
        }
    }

    private void SpawnGroup(int beat)
    {
        if (player == null)
        {
            return;
        }

        BeatDirection[] dirs = BeatSpawnPatternCatalog.GetRandomPattern();
        int travel = PickTravel();

        for (int i = 0; i < dirs.Length; i++)
        {
            SpawnOne(beat, dirs[i], travel);
        }
    }

    private void SpawnOne(int beat, BeatDirection dir, int travel)
    {
        BeatLane lane = BeatLaneCatalog.Get(dir);
        Vector3 end = player.position;
        Vector3 start = end + lane.DirectionVector * enemy.dist;
        double startDsp = BeatToDsp(beat);
        double endDsp = BeatToDsp(beat + travel);

        BeatEnemy e = CreateEnemy(start);
        GameObject obj = e.gameObject;
        obj.name = $"{dir} {travel}-Beat Enemy";
        obj.transform.position = start;
        obj.transform.localScale = travel == 2 ? enemy.fastSize : enemy.size;
        EnsureEnemyBody(obj);

        Color hue = travel == 2 ? enemy.fastColor : enemy.color;
        e.Initialize(
            this,
            dir,
            start,
            end,
            startDsp,
            endDsp,
            BeatSec,
            travel,
            spawn.movePart,
            spawn.movePower,
            hue,
            enemy.startSat,
            enemy.endSat,
            hit.window);
        live.Add(e);
    }

    private BeatEnemy CreateEnemy(Vector3 pos)
    {
        // Enemy prefab was removed per request; enemies are created directly for now.
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.transform.position = pos;
        BeatVisualUtility.SetMaterial(obj, Color.white);
        return obj.AddComponent<BeatEnemy>();
    }

    private static void EnsureEnemyBody(GameObject obj)
    {
        BoxCollider col = obj.GetComponent<BoxCollider>();
        if (col == null)
        {
            col = obj.AddComponent<BoxCollider>();
        }

        col.isTrigger = true;

        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = obj.AddComponent<Rigidbody>();
        }

        rb.useGravity = false;
        rb.isKinematic = true;
    }

    private int PickTravel()
    {
        if (spawn.beats == null || spawn.beats.Length == 0)
        {
            return 3;
        }

        return Mathf.Max(1, spawn.beats[Random.Range(0, spawn.beats.Length)]);
    }

    #endregion

    #region Helpers

    private void PlaceHitbox(Transform box, BeatDirection dir)
    {
        box.localRotation = Quaternion.identity;

        switch (dir)
        {
            case BeatDirection.Left:
                box.localPosition = new Vector3(-0.65f, 0f, 0f);
                box.localScale = new Vector3(1.55f, 1.25f, 0.6f);
                break;
            case BeatDirection.Right:
                box.localPosition = new Vector3(0.65f, 0f, 0f);
                box.localScale = new Vector3(1.55f, 1.25f, 0.6f);
                break;
            case BeatDirection.Up:
                box.localPosition = new Vector3(0f, 0.65f, 0f);
                box.localScale = new Vector3(1.25f, 1.55f, 0.6f);
                break;
            case BeatDirection.UpLeft:
                box.localPosition = new Vector3(-0.7f, 0.7f, 0f);
                box.localScale = new Vector3(1.4f, 1.4f, 0.6f);
                break;
            case BeatDirection.UpRight:
                box.localPosition = new Vector3(0.7f, 0.7f, 0f);
                box.localScale = new Vector3(1.4f, 1.4f, 0.6f);
                break;
        }
    }

    private AudioClip LoadClip(string resourceName, string editorPath)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourceName);

#if UNITY_EDITOR
        if (clip == null)
        {
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(editorPath);
        }
#endif

        return clip;
    }

    private double BeatToDsp(int beat)
    {
        return songDsp + song.Offset + beat * BeatSec;
    }

    private double SongTime(double now)
    {
        return now - songDsp;
    }

    private void RefreshStatus()
    {
        if (uiText == null)
        {
            return;
        }

        uiText.text = $"{song.Title}\nHits {hits}   Misses {misses}\nCombo {comboNow}   Max {comboBest}";
    }

    #endregion
}
