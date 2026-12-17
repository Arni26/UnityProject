using System;
using System.Collections.Generic;
using UnityEngine;

public enum GState { Title, Intro, Play, Dead, Word, Safe, Map, Win, Inventory, Pause, Settings }

public class PState
{
    public bool done, hasLockerKey, lockerOpened, hasCard;
    public int[] safeTargets;
    public int[] seq;
    public string wordAnswer;
    public string[] wordAccepts;
    public string[] wordClues;
    public bool[] known = new bool[4];
}

public partial class Game : MonoBehaviour
{
    public static Game I;
    public const int LWall = 8;
    public const int LEnemy = 9;
    public const int LCrate = 10;
    public const int LHitbox = 11;

    public GState state = GState.Title;
    public Player player;
    public Camera cam;
    public float hp = 100f, maxHp = 100f, hurtFlash;
    public int completed, cur, ammo, grenades, medkits;
    public int kills;
    public float playTime;
    public readonly bool[] hasW = new bool[4];
    public bool dash, armor, heal, hasKey;
    public string prompt = "";
    public readonly HashSet<string> taken = new HashSet<string>();
    readonly Dictionary<string, PState> pst = new Dictionary<string, PState>();
    System.Random rng;

    public AreaDef def;
    Transform root;
    string lastFrom;
    public bool[,] pass;
    int[,] flow;
    float flowT, shakeAmt;
    public readonly List<Interactable> inters = new List<Interactable>();
    readonly List<(Vector2 p, string t)> labels = new List<(Vector2, string)>();
    readonly List<GameObject> crates = new List<GameObject>();
    readonly List<Vector2> plates = new List<Vector2>();

    PState ps;
    bool cardDone, wordDone, safeDone, fusesDone, cratesDone, seqDone;
    int seqProg, fusesHeld, fusesIn, fuseTotal, platesOn, safeDial, safeStep;
    float seqShowUntil, msgUntil, deadT, modalLock, portalLock;
    string msgText = "", wordInput = "", wordErr = "", safeErr = "";
    int introPage;
    GState settingsReturn = GState.Title;
    bool confirmNewGame;
    bool showHitboxes;
    readonly Texture2D[] storyTex = new Texture2D[6];

    static readonly string[] IntroCaptions = {
        "НАЧАЛСЯ АПОКАЛИПСИС.\nВсё случилось внезапно внутри университета КБТУ. Толпы заражённых окружили корпус на Толе би.",
        "Все, кто успел спастись, укрылись в сером подземном бункере (−1 этаж) среди полок с консервами.",
        "Но смельчаки, что вышли из бункера наверх...\nтак и не вернулись.",
        "Сработала аварийная сигнализация. Все выходы КБТУ заблокированы, кроме секретного туннеля — но ключ остался в Секьюрити. 1–2 этажи AB и PF, 2 этаж TB и 4 этаж захвачены.",
        "Ты берёшь одну лишь дубинку и выходишь в тёмный коридор.\nПройди 7 головоломок за новым оружием и навыками. Умрёшь — очнёшься на предыдущем этапе."
    };

    static readonly string[] Rewards = {
        "",
        "ПИСТОЛЕТ (клавиша 2) + 12 патронов!",
        "НАВЫК: ЛЕЧЕНИЕ (клавиша H) + 2 аптечки!",
        "ДРОБОВИК (клавиша 3) + 8 патронов!",
        "НАВЫК: РЫВОК (клавиша Shift)!",
        "АВТОМАТ (клавиша 4) + 30 патронов!",
        "НАВЫК: БРОНЯ (урон от укусов вдвое меньше)!",
        "ГРАНАТЫ (клавиша G) +4 шт. — СЕКЬЮРИТИ ОТКРЫТА!"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        GameSettings.Load();
        GameSettings.ApplyScreen();
        Sheets.Load();
        Sfx.InitOn(gameObject);
        Physics2D.queriesHitTriggers = false;
        Physics2D.queriesStartInColliders = false;
        Application.targetFrameRate = 60;

        for (int i = 0; i < 5; i++) storyTex[i] = Resources.Load<Texture2D>("Story/intro_" + i);
        storyTex[5] = Resources.Load<Texture2D>("Story/ending");

        cam = Camera.main;
        if (cam == null)
        {
            GameObject camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            cam = camObject.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.backgroundColor = new Color(0.06f, 0.06f, 0.07f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0, 0, -10);

        GameObject playerObject = new GameObject("Player");
        player = playerObject.AddComponent<Player>();
        NewRun(GState.Title);
    }

    void NewRun(GState startState)
    {
        rng = new System.Random();
        pst.Clear();
        taken.Clear();
        hp = maxHp;
        completed = 0;
        cur = 0;
        ammo = 0;
        grenades = 0;
        medkits = 0;
        kills = 0;
        playTime = 0f;
        Array.Clear(hasW, 0, hasW.Length);
        hasW[0] = true;
        dash = false;
        armor = false;
        heal = false;
        hasKey = false;
        state = startState;
        introPage = 0;
        menuSaveInfo = null;
        confirmNewGame = false;
        Enter("bunker", null);
    }

    void StartNewGame()
    {
        SaveSystem.Delete();
        NewRun(GState.Intro);
        Sfx.PlayClick();
    }

    void BeginPlay()
    {
        Sfx.PlayDoor();
        state = GState.Play;
        Msg(def.title + "\n" + def.hint, 5.5f);
        SaveGame();
    }

    public void Msg(string t, float dur = 3.5f)
    {
        msgText = t;
        msgUntil = Time.time + dur;
    }

    public void Shake(float amt)
    {
        if (!GameSettings.screenShake) return;
        shakeAmt = Mathf.Max(shakeAmt, amt);
    }

    public float EnemyDamageMultiplier()
    {
        return 1f + 0.15f * completed;
    }

    public void Die()
    {
        if (state != GState.Play) return;
        state = GState.Dead;
        deadT = 2.8f;
        Sfx.SetAlarm(false);
        player.rb.linearVelocity = Vector2.zero;
        player.PlayClip(AnimClip.Fall, 1.3f);
    }

    void Respawn()
    {
        hp = maxHp;
        state = GState.Play;
        if (completed == 0) Enter("bunker", null);
        else Enter("hub", "p" + completed);
        Msg("Тебя укусили... Ты очнулся на предыдущем этапе.", 4.5f);
    }

    void OpenSettings(GState returnTo)
    {
        Sfx.PlayClick();
        settingsReturn = returnTo;
        state = GState.Settings;
    }

    void CloseSettings()
    {
        Sfx.PlayClick();
        GameSettings.Save();
        state = settingsReturn;
    }

    void ExitToMenu()
    {
        SaveGame();
        Sfx.SetAlarm(false);
        NewRun(GState.Title);
    }

    void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void OnApplicationQuit()
    {
        if (state != GState.Title && state != GState.Intro && state != GState.Win) SaveGame();
    }

    void Update()
    {
        if (hurtFlash > 0f) hurtFlash -= Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.F8)) Sfx.ToggleMute();
        if (Input.GetKeyDown(KeyCode.F3)) showHitboxes = !showHitboxes;

        bool inGame = state == GState.Play || state == GState.Map || state == GState.Inventory || state == GState.Word || state == GState.Safe;
        Cursor.visible = state != GState.Play;
        if (inGame) playTime += Time.deltaTime;

        switch (state)
        {
            case GState.Title:
                if (Input.GetKeyDown(KeyCode.Escape)) confirmNewGame = false;
                break;

            case GState.Intro:
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    BeginPlay();
                }
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
                {
                    Sfx.PlayClick();
                    introPage++;
                    if (introPage >= IntroCaptions.Length) BeginPlay();
                }
                break;

            case GState.Dead:
                deadT -= Time.deltaTime;
                if (deadT < 1.5f) player.PlayClip(AnimClip.Dead, 1.5f);
                if (deadT <= 0f) Respawn();
                break;

            case GState.Word:
                if (Input.GetKeyDown(KeyCode.Escape)) state = GState.Play;
                break;

            case GState.Safe:
                if (Time.unscaledTime >= modalLock)
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) state = GState.Play;
                    else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) TurnDial(-1);
                    else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) TurnDial(1);
                    else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) TurnDial(-5);
                    else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) TurnDial(5);
                    else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) TestDial();
                }
                break;

            case GState.Map:
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape))
                {
                    Sfx.PlayClick();
                    state = GState.Play;
                }
                else if (Input.GetKeyDown(KeyCode.I))
                {
                    Sfx.PlayClick();
                    state = GState.Inventory;
                }
                break;

            case GState.Inventory:
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Escape))
                {
                    Sfx.PlayClick();
                    state = GState.Play;
                }
                else if (Input.GetKeyDown(KeyCode.M))
                {
                    Sfx.PlayClick();
                    state = GState.Map;
                }
                break;

            case GState.Pause:
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    Sfx.PlayClick();
                    state = GState.Play;
                }
                break;

            case GState.Settings:
                if (Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
                break;

            case GState.Win:
                if (Input.GetKeyDown(KeyCode.Return)) NewRun(GState.Title);
                break;

            case GState.Play:
                UpdatePlay();
                break;
        }
    }

    void UpdatePlay()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Sfx.PlayClick();
            state = GState.Pause;
            return;
        }
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M))
        {
            Sfx.PlayClick();
            state = GState.Map;
            return;
        }
        if (Input.GetKeyDown(KeyCode.I))
        {
            Sfx.PlayClick();
            state = GState.Inventory;
            return;
        }

        flowT -= Time.deltaTime;
        if (flowT <= 0f)
        {
            flowT = 0.25f;
            RecomputeFlow();
        }

        if (def.needCrates && !cratesDone && plates.Count > 0) CheckPlates();

        if (Input.GetKeyDown(KeyCode.R) && def.puzzle > 0)
        {
            Enter(def.key, lastFrom);
            Msg("Комната сброшена.", 2f);
        }
    }

    void CheckPlates()
    {
        int on = 0;
        foreach (Vector2 plate in plates)
        {
            foreach (GameObject crate in crates)
            {
                if (crate == null) continue;
                Vector2 cratePos = crate.transform.position + new Vector3(0f, 0.45f, 0f);
                if (Vector2.Distance(plate, cratePos) < 0.48f)
                {
                    on++;
                    break;
                }
            }
        }

        if (on > platesOn) Sfx.PlayClick();
        platesOn = on;

        if (on >= plates.Count)
        {
            cratesDone = true;
            Sfx.PlayUnlock();
            Msg("Ящики зафиксированы на плитах!", 3f);
            CheckComplete();
        }
    }

    void LateUpdate()
    {
        if (player == null || cam == null) return;
        shakeAmt = Mathf.MoveTowards(shakeAmt, 0f, Time.deltaTime * 1.4f);
        Vector2 offset = Vector2.zero;
        if (shakeAmt > 0f) offset = UnityEngine.Random.insideUnitCircle * shakeAmt;
        Vector3 p = player.transform.position;
        Vector3 target = new Vector3(p.x + offset.x, p.y + offset.y, -10f);
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
    }
}
