using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

// 인게임 실행 흐름을 담당합니다. 노래 재생, 적 스폰, 입력, 히트 판정, 임시 UI를 한곳에서 묶습니다.
[DefaultExecutionOrder(-100)]
public sealed class BeatPrototypeController : MonoBehaviour
{
    #region Declarations

    [System.Serializable]
    private sealed class AudioCfg
    {
        // 비워두면 선택한 SongInfo의 음악을 사용합니다.
        public AudioClip music;
        // 비워두면 Assets/Resource/kick.mp3를 타격음으로 읽습니다.
        public AudioClip hit;
        [Range(0f, 1.5f)] public float hitVol = 1f;
    }

    [System.Serializable]
    private sealed class EnemyCfg
    {
        // 3박자 적과 2박자 적의 크기입니다.
        public Vector3 size = new Vector3(0.45f, 0.45f, 0.45f);
        public Vector3 fastSize = new Vector3(0.68f, 0.68f, 0.68f);
        public Vector3 attackSize = new Vector3(0.7f, 0.7f, 0.7f);
        // 적은 이 색상의 Hue를 기준으로 접근할수록 채도만 올립니다.
        public Color color = new Color(1f, 0.22f, 0.16f);
        public Color fastColor = new Color(1f, 0.52f, 0.08f);
        [Range(0f, 1f)] public float startSat = 0.3f;
        [Range(0f, 1f)] public float endSat = 1f;
        public float dist = 7f;
        [Min(1)] public int poolSize = 64;
        [Min(1)] public int attackPoolSize = 32;
    }

    [System.Serializable]
    private sealed class SpawnCfg
    {
        // 선택한 곡의 SongInfo 값으로 시작 시 덮어씁니다.
        public float every = 2f;
        public int[] beats = { 2, 3 };
        [Range(0.05f, 1f)] public float movePart = 0.22f;
        [Range(1f, 4f)] public float movePower = 1.65f;
        [Range(0f, 1f)] public float chainChance = 0.35f;
        [Min(1)] public int chainMin = 2;
        [Min(1)] public int chainMax = 3;
        [Min(1)] public int chainStep = 1;
        [Range(0f, 1f)] public float offbeatChance = 0f;
        [Range(0.1f, 0.9f)] public float offbeatStep = 0.5f;
        [Range(0f, 1f)] public float attackChance = 0.22f;
        public float lookAhead = 0.05f;
    }

    [System.Serializable]
    private sealed class HitCfg
    {
        public float window = 0.22f;
        public float hold = 0.14f;
        public float guardHold = 0.14f;
        public float chordWait = 0.035f;
    }

    [System.Serializable]
    private sealed class SkillCfg
    {
        // 스킬은 방향키 입력을 짧은 시간 동안 모아서 커맨드가 맞는지 확인한다.
        public float maxGap = 0.45f;
        public int maxUses = 2;
    }

    private sealed class LightCue
    {
        public readonly double Dsp;
        public readonly Vector3 Position;

        public LightCue(double dsp, Vector3 position)
        {
            Dsp = dsp;
            Position = position;
        }
    }

    [System.Serializable]
    private sealed class FxCfg
    {
        // 일반 적이 두 번째 접근 지점에서 띄울 노란 빛 이미지입니다.
        public Sprite yellowLight;
        public string yellowRes = "img/yellowLight";
        public string yellowPath = "Assets/Resource/img/yellowLight.png";
        // 2박자 적이 첫 번째 접근 지점에서 띄울 빨간 빛 이미지입니다.
        public Sprite redLight;
        public string redRes = "img/redLight";
        public string redPath = "Assets/Resource/img/redLight.png";
        public float lightPpu = 100f;
        public float lightTime = 0.2f;
        [Range(0f, 1f)] public float lightAlpha = 0.82f;
        public float lightWidth = 1f;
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
        [Min(1)] public int whiffBreak = 2;
    }

    [Header("Grouped Settings")]
    [SerializeField] private AudioCfg audio = new AudioCfg();
    [SerializeField] private EnemyCfg enemy = new EnemyCfg();
    [SerializeField] private SpawnCfg spawn = new SpawnCfg();
    [SerializeField] private HitCfg hit = new HitCfg();
    [SerializeField] private FxCfg fx = new FxCfg();
    [SerializeField] private ComboCfg combo = new ComboCfg();
    [SerializeField] private SkillCfg skill = new SkillCfg();

    // 런타임에서 빠르게 찾기 위한 히트박스 맵과 살아있는 적 목록입니다.
    private readonly Dictionary<BeatDirection, BeatHitbox> hitMap = new Dictionary<BeatDirection, BeatHitbox>();
    private readonly Dictionary<BeatDirection, BeatGuardHitbox> guardMap = new Dictionary<BeatDirection, BeatGuardHitbox>();
    private readonly List<BeatEnemy> live = new List<BeatEnemy>();
    private readonly List<BeatEnemyAttack> liveAttacks = new List<BeatEnemyAttack>();
    private readonly List<BeatEnemy> enemyPool = new List<BeatEnemy>();
    private readonly List<BeatEnemyAttack> attackPool = new List<BeatEnemyAttack>();
    private readonly HashSet<int> enemyArrivalBeats = new HashSet<int>();
    private readonly HashSet<int> attackArrivalBeats = new HashSet<int>();
    private readonly List<LightCue> attackWarningLights = new List<LightCue>();
    private readonly BeatSkillInput[] skillBuffer = new BeatSkillInput[8];

    private SongInfo song;
    private LevelInfo level;
    private AudioSource music;
    private AudioSource sfx;
    private Transform player;
    private BeatCameraShake camFx;
    private BeatPunchScale punchFx;
    private TextMesh uiText;
    private Transform poolRoot;

    private double songDsp;
    private int nextBeat;
    private int spawnBeatStep;
    private int hits;
    private int misses;
    private int blocks;
    private int whiffs;
    private int comboNow;
    private int comboBest;
    private int skillUsesLeft;
    private int skillBufferCount;
    private int skillComboSnapshot;
    private float lastSkillInputAt;
    private bool returningToStart;
    private bool inputPending;
    private bool pendingLeft;
    private bool pendingRight;
    private bool pendingUp;
    private bool pendingGuard;
    private bool skipCombatInputThisFrame;
    private float inputResolveAt;

    // 박자 길이는 선택한 곡의 BPM에서 계산합니다.
    // 그래서 Kanden과 zzz가 서로 다른 BPM이어도 게임 코드는 그대로 쓸 수 있습니다.
    private float BeatSec => 60f / Mathf.Max(1f, song != null ? song.Bpm : 103f);

    #endregion

    #region Unity Lifetime

    private void Start()
    {
        InitSong();
        InitCamera();
        InitFxAssets();
        InitPlayer();
        InitHitboxes();
        InitEnemyPools();
        InitStatus();
        InitAudio();

        spawnBeatStep = Mathf.Max(1, Mathf.RoundToInt(spawn.every / BeatSec));
        nextBeat = 0;
        skillUsesLeft = Mathf.Max(0, skill.maxUses);
        enemyArrivalBeats.Clear();
        attackArrivalBeats.Clear();
        attackWarningLights.Clear();

        SpawnPhrase(nextBeat);
        nextBeat += spawnBeatStep;
        RefreshStatus();
    }

    private void Update()
    {
        if (audio.music == null || player == null)
        {
            return;
        }

        ProcessAttackWarningLights();
        ReadSkillInput();
        ReadInput();
        ScheduleSpawns();
        CheckGameEnd();
    }

    #endregion

    #region Initialization

    private void InitSong()
    {
        // 시작 화면에서 고른 곡은 SongChoice에 저장됩니다.
        // GameScene은 선택한 곡을 쓰고, SampleScene은 zzz 테스트 곡을 강제로 씁니다.
        song = SongChoice.GetForScene(SceneManager.GetActiveScene().name);
        level = SongChoice.GetLevelForScene(SceneManager.GetActiveScene().name);

        // 스폰 예약이 시작되기 전에 곡별 튜닝 값을 복사합니다.
        // BPM은 BeatSec에서 읽고, 아래 값들은 스폰 간격과 이동 느낌을 조절합니다.
        spawn.every = song.SpawnEvery;
        spawn.beats = song.TravelBeats;
        spawn.movePart = song.MovePart;
        spawn.movePower = song.MovePower;
        spawn.chainChance = song.ChainChance * Mathf.Clamp01(level.ChainScale);
        spawn.chainMin = song.ChainMin;
        spawn.chainMax = song.ChainMax;
        spawn.chainStep = song.ChainStep;
        spawn.offbeatChance = level.OffbeatChance;
        spawn.offbeatStep = level.OffbeatStep;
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

    private void InitFxAssets()
    {
        if (fx.yellowLight == null)
        {
            fx.yellowLight = BeatImageAsset.LoadSprite(fx.yellowRes, fx.yellowPath, fx.lightPpu);
        }

        if (fx.yellowLight == null)
        {
            Debug.LogWarning($"Yellow approach light image not found: {fx.yellowPath}");
        }

        if (fx.redLight == null)
        {
            fx.redLight = BeatImageAsset.LoadSprite(fx.redRes, fx.redPath, fx.lightPpu);
        }

        if (fx.redLight == null)
        {
            Debug.LogWarning($"Red approach light image not found: {fx.redPath}");
        }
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
        guardMap.Clear();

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

            GameObject guardObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            guardObj.name = $"{lane.Direction} Guardbox";
            guardObj.transform.SetParent(player, false);
            PlaceHitbox(guardObj.transform, lane.Direction);

            BoxCollider guardCol = guardObj.GetComponent<BoxCollider>();
            guardCol.isTrigger = true;

            Rigidbody guardRb = guardObj.AddComponent<Rigidbody>();
            guardRb.useGravity = false;
            guardRb.isKinematic = true;

            BeatVisualUtility.SetMaterial(guardObj, new Color(0.15f, 0.65f, 1f));

            BeatGuardHitbox guard = guardObj.AddComponent<BeatGuardHitbox>();
            guard.Initialize(this, lane.Direction, hit.guardHold);
            guardMap.Add(lane.Direction, guard);
            guardObj.SetActive(false);
        }
    }

    private void InitEnemyPools()
    {
        // 적은 스폰 순간에 새로 만들지 않고, 시작할 때 미리 만들어 둔 오브젝트를 재사용한다.
        enemyPool.Clear();
        attackPool.Clear();

        GameObject root = new GameObject("Enemy Object Pool");
        poolRoot = root.transform;

        for (int i = 0; i < Mathf.Max(1, enemy.poolSize); i++)
        {
            enemyPool.Add(CreatePooledEnemy(i));
        }

        for (int i = 0; i < Mathf.Max(1, enemy.attackPoolSize); i++)
        {
            attackPool.Add(CreatePooledAttack(i));
        }
    }

    private BeatEnemy CreatePooledEnemy(int index)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = $"Pooled Enemy {index}";
        obj.transform.SetParent(poolRoot, false);
        EnsureEnemyBody(obj);
        BeatVisualUtility.SetMaterial(obj, Color.white);

        BeatEnemy pooledEnemy = obj.AddComponent<BeatEnemy>();
        obj.SetActive(false);
        return pooledEnemy;
    }

    private BeatEnemyAttack CreatePooledAttack(int index)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = $"Pooled Guard Attack {index}";
        obj.transform.SetParent(poolRoot, false);
        EnsureEnemyBody(obj);
        BeatVisualUtility.SetMaterial(obj, Color.white);

        BeatEnemyAttack pooledAttack = obj.AddComponent<BeatEnemyAttack>();
        obj.SetActive(false);
        return pooledAttack;
    }

    private BeatEnemy GetPooledEnemy()
    {
        for (int i = 0; i < enemyPool.Count; i++)
        {
            BeatEnemy pooledEnemy = enemyPool[i];
            if (pooledEnemy != null && !pooledEnemy.gameObject.activeSelf)
            {
                pooledEnemy.gameObject.SetActive(true);
                return pooledEnemy;
            }
        }

        // 풀이 부족하면 스폰을 버리지 않고 풀을 하나 확장해서 바로 사용한다.
        BeatEnemy expandedEnemy = CreatePooledEnemy(enemyPool.Count);
        enemyPool.Add(expandedEnemy);
        expandedEnemy.gameObject.SetActive(true);
        return expandedEnemy;
    }

    private BeatEnemyAttack GetPooledAttack()
    {
        for (int i = 0; i < attackPool.Count; i++)
        {
            BeatEnemyAttack pooledAttack = attackPool[i];
            if (pooledAttack != null && !pooledAttack.gameObject.activeSelf)
            {
                pooledAttack.gameObject.SetActive(true);
                return pooledAttack;
            }
        }

        // 방어 전용 공격도 같은 방식으로 필요할 때 풀을 늘린다.
        BeatEnemyAttack expandedAttack = CreatePooledAttack(attackPool.Count);
        attackPool.Add(expandedAttack);
        expandedAttack.gameObject.SetActive(true);
        return expandedAttack;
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

    private void ReadSkillInput()
    {
        // 스킬 입력은 공격/방어 입력과 같은 방향키를 쓰므로, 먼저 독립 버퍼에 기록한다.
        skipCombatInputThisFrame = false;

        if (Input.GetKey(KeyCode.Space))
        {
            ClearSkillInput();
            return;
        }

        if (skillBufferCount > 0 && Time.time - lastSkillInputAt > Mathf.Max(0.05f, skill.maxGap))
        {
            if (skillBufferCount >= 2)
            {
                FailSkillInput();
            }
            else
            {
                ClearSkillInput();
            }
        }

        int downCount = CountSkillKeyDowns();
        if (downCount > 1)
        {
            if (skillBufferCount >= 2)
            {
                FailSkillInput();
            }
            else
            {
                ClearSkillInput();
            }

            return;
        }

        if (downCount == 1 && TryReadSkillInput(out BeatSkillInput input))
        {
            QueueSkillInput(input);
        }
    }

    private int CountSkillKeyDowns()
    {
        // 한 프레임에 여러 방향키가 눌리면 스킬이 아니라 전투용 동시 입력으로 둔다.
        int count = 0;

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            count++;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            count++;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            count++;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            count++;
        }

        return count;
    }

    private bool TryReadSkillInput(out BeatSkillInput input)
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            input = BeatSkillInput.Left;
            return true;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            input = BeatSkillInput.Down;
            return true;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            input = BeatSkillInput.Right;
            return true;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            input = BeatSkillInput.Up;
            return true;
        }

        input = BeatSkillInput.Left;
        return false;
    }

    private void QueueSkillInput(BeatSkillInput input)
    {
        // 첫 입력은 후보로만 보고, 두 번째 입력부터 실제 스킬 시도처럼 처리한다.
        if (skillBufferCount >= skillBuffer.Length)
        {
            FailSkillInput();
            return;
        }

        int beforeCount = skillBufferCount;
        skillBuffer[skillBufferCount] = input;
        skillBufferCount++;
        lastSkillInputAt = Time.time;

        if (skillBufferCount == 1)
        {
            if (!BeatSkillCatalog.HasPrefix(skillBuffer, skillBufferCount))
            {
                ClearSkillInput();
                return;
            }

            skillComboSnapshot = comboNow;
        }

        BeatSkillDefinition exact = BeatSkillCatalog.FindExact(skillBuffer, skillBufferCount);
        if (exact != null)
        {
            skipCombatInputThisFrame = beforeCount > 0;
            ExecuteSkill(exact);
            return;
        }

        if (!BeatSkillCatalog.HasPrefix(skillBuffer, skillBufferCount))
        {
            if (beforeCount >= 2)
            {
                skipCombatInputThisFrame = true;
                FailSkillInput();
            }
            else
            {
                ClearSkillInput();
            }
            return;
        }

        if (beforeCount > 0)
        {
            skipCombatInputThisFrame = true;
        }
    }

    private void ExecuteSkill(BeatSkillDefinition skillDef)
    {
        // 성공한 스킬은 콤보를 끊지 않고, 남은 사용 횟수만 줄인다.
        if (skillUsesLeft <= 0)
        {
            FailSkillInput();
            return;
        }

        skillUsesLeft--;
        skillBufferCount = 0;
        comboNow = Mathf.Max(comboNow, skillComboSnapshot);
        whiffs = 0;

        if (skillDef == BeatSkillCatalog.ClearEnemies)
        {
            ClearVisibleEnemies();
        }

        if (camFx != null)
        {
            camFx.Shake(fx.shakeTime * 1.3f, fx.shakePower * 1.4f);
        }

        if (punchFx != null)
        {
            punchFx.Punch(fx.punchTime * 1.2f, fx.punchScale + 0.08f);
        }

        RefreshStatus();
    }

    private void ClearVisibleEnemies()
    {
        // 현재 화면에 살아 있는 일반 적만 제거한다. 방어 전용 공격은 방어로 처리해야 한다.
        for (int i = live.Count - 1; i >= 0; i--)
        {
            BeatEnemy target = live[i];
            if (target == null || target.IsConsumed)
            {
                continue;
            }

            BeatImpactBurst.Spawn(target.transform.position, target.CurrentColor, 1.15f);
            target.Consume();
        }

        live.Clear();
    }

    private void FailSkillInput()
    {
        ClearSkillInput();
        comboNow = 0;
        whiffs = 0;
        RefreshStatus();
    }

    private void ClearSkillInput()
    {
        skillBufferCount = 0;
        skillComboSnapshot = 0;
    }

    private void ReadInput()
    {
        if (skipCombatInputThisFrame)
        {
            ClearInputChord();
            return;
        }

        bool leftDown = Input.GetKeyDown(KeyCode.LeftArrow);
        bool rightDown = Input.GetKeyDown(KeyCode.RightArrow);
        bool upDown = Input.GetKeyDown(KeyCode.UpArrow);

        bool leftHeld = Input.GetKey(KeyCode.LeftArrow);
        bool rightHeld = Input.GetKey(KeyCode.RightArrow);
        bool upHeld = Input.GetKey(KeyCode.UpArrow);
        bool guardHeld = Input.GetKey(KeyCode.Space);
        bool guardDown = Input.GetKeyDown(KeyCode.Space);

        if (leftDown || rightDown || upDown || (guardDown && (leftHeld || rightHeld || upHeld)))
        {
            QueueInputChord(leftDown, rightDown, upDown, leftHeld, rightHeld, upHeld, guardHeld);
        }

        if (inputPending && Time.time >= inputResolveAt)
        {
            ResolveInputChord();
        }
    }

    private void AddFireDirection(List<BeatDirection> dirs, BeatDirection dir)
    {
        if (!dirs.Contains(dir))
        {
            dirs.Add(dir);
        }
    }

    private void QueueInputChord(bool leftDown, bool rightDown, bool upDown, bool leftHeld, bool rightHeld, bool upHeld, bool guardHeld)
    {
        // 아주 짧은 시간 동안 방향키 입력을 모아 대각선 입력을 하나의 공격 의도로 처리합니다.
        if (!inputPending)
        {
            pendingLeft = false;
            pendingRight = false;
            pendingUp = false;
            inputPending = true;
            inputResolveAt = Time.time + Mathf.Max(0f, hit.chordWait);
        }

        pendingLeft |= leftDown || leftHeld;
        pendingRight |= rightDown || rightHeld;
        pendingUp |= upDown || upHeld;
        pendingGuard |= guardHeld;

        if (HasPendingCombinedInput())
        {
            ResolveInputChord();
        }
    }

    private bool HasPendingDiagonal()
    {
        return pendingUp && (pendingLeft || pendingRight);
    }

    private bool HasPendingCombinedInput()
    {
        // 대각선 입력뿐 아니라 왼쪽+오른쪽 동시 입력도 하나의 공격 묶음으로 봅니다.
        return HasPendingDiagonal() || (pendingLeft && pendingRight);
    }

    private void ResolveInputChord()
    {
        List<BeatDirection> dirs = new List<BeatDirection>();

        if (pendingUp && pendingRight)
        {
            AddFireDirection(dirs, BeatDirection.Up);
            AddFireDirection(dirs, BeatDirection.Right);
            AddFireDirection(dirs, BeatDirection.UpRight);
        }

        if (pendingUp && pendingLeft)
        {
            AddFireDirection(dirs, BeatDirection.Up);
            AddFireDirection(dirs, BeatDirection.Left);
            AddFireDirection(dirs, BeatDirection.UpLeft);
        }

        if (!HasPendingDiagonal())
        {
            if (pendingLeft)
            {
                AddFireDirection(dirs, BeatDirection.Left);
            }

            if (pendingRight)
            {
                AddFireDirection(dirs, BeatDirection.Right);
            }

            if (pendingUp)
            {
                AddFireDirection(dirs, BeatDirection.Up);
            }
        }

        bool guardInput = pendingGuard;
        ClearInputChord();

        if (dirs.Count > 0)
        {
            if (guardInput)
            {
                GuardMany(dirs);
            }
            else
            {
                FireMany(dirs);
            }
        }
    }

    private void ClearInputChord()
    {
        inputPending = false;
        pendingLeft = false;
        pendingRight = false;
        pendingUp = false;
        pendingGuard = false;
    }

    private void FireMany(List<BeatDirection> dirs)
    {
        bool touchedEnemy = false;

        for (int i = 0; i < dirs.Count; i++)
        {
            if (hitMap.TryGetValue(dirs[i], out BeatHitbox box))
            {
                touchedEnemy |= box.Fire();
            }
        }

        if (!touchedEnemy)
        {
            RegisterWhiff();
            return;
        }

        if (whiffs > 0)
        {
            whiffs = 0;
            RefreshStatus();
        }
    }

    private void GuardMany(List<BeatDirection> dirs)
    {
        // 방어 입력도 공격 입력과 같은 방향 묶음을 사용하지만, 대상은 BeatEnemyAttack뿐이다.
        bool blockedAttack = false;

        for (int i = 0; i < dirs.Count; i++)
        {
            if (guardMap.TryGetValue(dirs[i], out BeatGuardHitbox box))
            {
                blockedAttack |= box.Fire();
            }
        }

        if (blockedAttack)
        {
            whiffs = 0;
            RefreshStatus();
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
        whiffs = 0;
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

    public bool TryBlockAttack(BeatEnemyAttack target, BeatDirection dir)
    {
        if (target == null || target.IsConsumed || target.Direction != dir)
        {
            return false;
        }

        double now = AudioSettings.dspTime;
        if (!target.CanBeBlocked(now, hit.window))
        {
            return false;
        }

        blocks++;
        whiffs = 0;

        Debug.Log($"Block {dir}");

        BlockFx(target.transform.position);
        target.Consume();
        liveAttacks.Remove(target);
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
        whiffs = 0;
        comboNow = 0;
        RefreshStatus();
    }

    public void RegisterAttackMiss(BeatEnemyAttack target)
    {
        if (target != null)
        {
            liveAttacks.Remove(target);
        }

        misses++;
        whiffs = 0;
        comboNow = 0;
        RefreshStatus();
    }

    private void RegisterWhiff()
    {
        whiffs++;

        if (whiffs >= Mathf.Max(1, combo.whiffBreak))
        {
            comboNow = 0;
            whiffs = 0;
        }

        RefreshStatus();
    }

    public void ShowApproachLight(Vector3 worldPosition)
    {
        // 적이 두 번째 박자 지점에 도착했을 때, 해당 x 위치에 화면 세로 빛을 띄웁니다.
        BeatScreenLight.FlashVertical(
            fx.yellowLight,
            worldPosition,
            fx.lightTime,
            fx.lightAlpha,
            fx.lightWidth,
            "Approach Yellow Light");
    }

    public void ShowFastApproachLight(Vector3 worldPosition)
    {
        // 2박자 적이 첫 번째 박자 지점에 도착했을 때, 빨간 세로 빛을 띄웁니다.
        BeatScreenLight.FlashVertical(
            fx.redLight,
            worldPosition,
            fx.lightTime,
            fx.lightAlpha,
            fx.lightWidth,
            "Approach Red Light");
    }

    private void ProcessAttackWarningLights()
    {
        double now = AudioSettings.dspTime;

        for (int i = attackWarningLights.Count - 1; i >= 0; i--)
        {
            LightCue cue = attackWarningLights[i];
            if (now < cue.Dsp)
            {
                continue;
            }

            ShowAttackWarningLight(cue.Position);
            attackWarningLights.RemoveAt(i);
        }
    }

    private void ShowAttackWarningLight(Vector3 worldPosition)
    {
        // 방어 전용 공격의 경고는 한 박자 안에서 확실히 보이도록 일반 빛보다 조금 길게 띄운다.
        BeatScreenLight.FlashVertical(
            fx.redLight,
            worldPosition,
            Mathf.Max(fx.lightTime, BeatSec * 0.6f),
            fx.lightAlpha,
            fx.lightWidth,
            "Guard Attack Red Light");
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

    private void BlockFx(Vector3 pos)
    {
        // 방어 성공은 낮은 피치의 타격음과 작은 화면 흔들림으로 공격과 구분한다.
        if (audio.hit != null && sfx != null)
        {
            sfx.pitch = Random.Range(0.78f, 0.88f);
            sfx.PlayOneShot(audio.hit, audio.hitVol * 0.8f);
        }

        if (camFx != null)
        {
            camFx.Shake(fx.shakeTime * 0.75f, fx.shakePower * 0.7f);
        }

        if (punchFx != null)
        {
            punchFx.Punch(fx.punchTime, fx.punchScale);
        }

        BeatImpactBurst.Spawn(pos, new Color(0.2f, 0.75f, 1f, 1f), 0.9f);
    }

    private void CheckGameEnd()
    {
        // 노래가 끝나고 남은 적까지 모두 처리되면 시작 씬으로 돌아갑니다.
        if (returningToStart || music == null || music.clip == null)
        {
            return;
        }

        if (SongTime(AudioSettings.dspTime) < music.clip.length)
        {
            return;
        }

        if (live.Count > 0 || liveAttacks.Count > 0)
        {
            return;
        }

        returningToStart = true;
        SceneManager.LoadScene(BeatScenes.Start);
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

            SpawnPhrase(nextBeat);
            nextBeat += spawnBeatStep;
        }
    }

    private void SpawnPhrase(float baseBeat)
    {
        float spacing = PickChainSpacing();
        int chainCount = PickChainCount(spacing);
        int travel = PickTravel();

        for (int i = 0; i < chainCount; i++)
        {
            float beat = baseBeat + i * spacing;
            if (music.clip != null && BeatToDsp(beat) - songDsp > music.clip.length)
            {
                break;
            }

            SpawnGroup(beat, travel);
        }
    }

    private void SpawnGroup(float beat, int travel)
    {
        if (player == null)
        {
            return;
        }

        BeatDirection[] dirs = BeatSpawnPatternCatalog.GetRandomPattern(level.AllowMultiPatterns);
        int spawnKind = PickSpawnKind(beat, travel);
        if (spawnKind < 0)
        {
            return;
        }

        bool spawnAttackGroup = spawnKind == 1;

        for (int i = 0; i < dirs.Length; i++)
        {
            if (spawnAttackGroup)
            {
                SpawnAttack(beat, dirs[i]);
            }
            else
            {
                SpawnEnemy(beat, dirs[i], travel);
            }
        }
    }

    private int PickSpawnKind(float beat, int travel)
    {
        // 같은 도착 박자에 공격과 방어가 동시에 필요하지 않도록 도착 박자를 예약한다.
        float enemyArrivalBeat = beat + travel;
        float attackArrivalBeat = beat + 2f;
        bool canSpawnEnemy = !attackArrivalBeats.Contains(BeatKey(enemyArrivalBeat));
        bool canSpawnAttack = !enemyArrivalBeats.Contains(BeatKey(attackArrivalBeat));
        bool useAttack = canSpawnAttack && (!canSpawnEnemy || Random.value < spawn.attackChance);

        if (useAttack)
        {
            attackArrivalBeats.Add(BeatKey(attackArrivalBeat));
            return 1;
        }

        if (canSpawnEnemy)
        {
            enemyArrivalBeats.Add(BeatKey(enemyArrivalBeat));
            return 0;
        }

        return -1;
    }

    private void SpawnEnemy(float beat, BeatDirection dir, int travel)
    {
        BeatLane lane = BeatLaneCatalog.Get(dir);
        Vector3 end = player.position;
        Vector3 start = end + lane.DirectionVector * enemy.dist;
        double startDsp = BeatToDsp(beat);
        double endDsp = BeatToDsp(beat + travel);

        BeatEnemy e = GetPooledEnemy();
        if (e == null)
        {
            return;
        }

        GameObject obj = e.gameObject;
        obj.name = $"{dir} {travel}-Beat Enemy";
        obj.transform.position = start;
        obj.transform.localScale = travel == 2 ? enemy.fastSize : enemy.size;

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

    private void SpawnAttack(float beat, BeatDirection dir)
    {
        // 방어 전용 공격은 빨간 경고 후, 파란 투사체가 한 박자 동안 플레이어에게 날아온다.
        BeatLane lane = BeatLaneCatalog.Get(dir);
        Vector3 end = player.position;
        Vector3 start = end + lane.DirectionVector * enemy.dist;
        Color attackBlue = new Color(0.1f, 0.48f, 1f, 1f);
        double warningDsp = BeatToDsp(beat);
        double launchDsp = BeatToDsp(beat + 1f);
        double arrivalDsp = BeatToDsp(beat + 2f);

        BeatEnemyAttack attack = GetPooledAttack();
        if (attack == null)
        {
            return;
        }

        attackWarningLights.Add(new LightCue(warningDsp, start));

        GameObject obj = attack.gameObject;
        obj.name = $"{dir} Guard Attack";
        obj.transform.position = start;
        obj.transform.localScale = enemy.attackSize;

        attack.Initialize(
            this,
            dir,
            start,
            end,
            launchDsp,
            arrivalDsp,
            hit.window,
            attackBlue);
        liveAttacks.Add(attack);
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

    private float PickChainSpacing()
    {
        bool useOffbeat = Random.value < spawn.offbeatChance;
        if (useOffbeat)
        {
            return Mathf.Clamp(spawn.offbeatStep, 0.1f, 0.9f);
        }

        return Mathf.Max(1, spawn.chainStep);
    }

    private int PickChainCount(float spacing)
    {
        if (Random.value > spawn.chainChance)
        {
            return 1;
        }

        float safeSpacing = Mathf.Max(0.1f, spacing);
        int maxBeforeNextBase = Mathf.Max(1, Mathf.FloorToInt((Mathf.Max(1, spawnBeatStep) - 0.01f) / safeSpacing) + 1);
        int maxCount = Mathf.Clamp(spawn.chainMax, 1, maxBeforeNextBase);
        int minCount = Mathf.Clamp(spawn.chainMin, 1, maxCount);
        return Random.Range(minCount, maxCount + 1);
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

    private double BeatToDsp(float beat)
    {
        return songDsp + song.Offset + beat * BeatSec;
    }

    private int BeatKey(float beat)
    {
        return Mathf.RoundToInt(beat * 1000f);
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

        uiText.text = $"{song.Title} / {level.Title}\nHits {hits}   Blocks {blocks}   Misses {misses}\nCombo {comboNow}   Max {comboBest}\nWhiff {whiffs}/{Mathf.Max(1, combo.whiffBreak)}   Skill {skillUsesLeft}/{Mathf.Max(0, skill.maxUses)}";
    }

    #endregion
}
