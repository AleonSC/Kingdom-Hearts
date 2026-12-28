using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds the arena when play starts, sends in the waves and handles retry.</summary>
[DefaultExecutionOrder(-100)]
public class Game : MonoBehaviour
{
    public const float HalfSize = 17;          // the arena is a square, 34 m a side
    public const int CharacterLayer = 8;       // characters don't block each other, only the arena does

    public static Game Instance { get; private set; }

    [Header("Waves")]
    public int firstWave = 3;
    public int mostGrunts = 8;
    public int mostAttackers = 2;              // enemies that may attack at the same time
    public float restBetweenWaves = 2.5f;

    public Player Player { get; private set; }
    public CombatCamera Camera { get; private set; }
    public IReadOnlyList<Enemy> Enemies => enemies;
    public int Wave { get; private set; }
    public bool Over { get; private set; }

    // Replaced, never changed in place, so a loop over Enemies survives an enemy dying inside it.
    List<Enemy> enemies = new List<Enemy>();
    float rest = 1.5f;

    void Awake()
    {
        Instance = this;
        Physics.IgnoreLayerCollision(CharacterLayer, CharacterLayer, true);
        gameObject.AddComponent<Fx>();
        BuildArena();

        var hero = new GameObject("Player") { layer = CharacterLayer };
        hero.transform.position = new Vector3(0, 0, -6);
        Player = hero.AddComponent<Player>();

        var view = UnityEngine.Camera.main;
        if (view == null) view = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener)).GetComponent<UnityEngine.Camera>();
        view.fieldOfView = 58;
        Camera = view.gameObject.AddComponent<CombatCamera>();
        Camera.Follow(Player);
        gameObject.AddComponent<Hud>();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void BuildArena()
    {
        var arena = new GameObject("Arena").transform;
        const float s = HalfSize;
        Block(arena, "Floor", new Vector3(0, -.5f, 0), new Vector3(s * 2 + 2, 1, s * 2 + 2), Fx.Material("Floor"));
        foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            var along = new Vector3(Mathf.Abs(side.z), 0, Mathf.Abs(side.x)) * (s * 2 + 2);
            var across = new Vector3(Mathf.Abs(side.x), 0, Mathf.Abs(side.z));
            Block(arena, "Wall", side * (s + .5f) + Vector3.up * .6f, along + across + Vector3.up * 1.2f, Fx.Material("Wall"));
            // Invisible and tall, so nobody is knocked out of the arena.
            var stop = new GameObject("Barrier").AddComponent<BoxCollider>();
            stop.transform.SetParent(arena);
            stop.transform.position = side * (s + .5f) + Vector3.up * 15;
            stop.size = along + across + Vector3.up * 30;
        }
    }

    static void Block(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent);
        b.transform.position = at;
        b.transform.localScale = size;
        b.GetComponent<Renderer>().sharedMaterial = material;
    }

    void Update()
    {
        GameInput.UpdateCursor();
        if (GameInput.Retry) { Fx.SlowMotion = 1; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
        if (Over || enemies.Count > 0) return;
        rest -= Time.deltaTime;
        if (rest <= 0) NextWave();
    }

    void NextWave()
    {
        Wave++;
        rest = restBetweenWaves;
        int grunts = Mathf.Min(firstWave + Wave - 1, mostGrunts), brutes = Mathf.Min(Wave / 2, 3);
        var all = new List<Enemy>();
        float turn = Random.value * 360;
        for (int i = 0; i < grunts + brutes; i++)
        {
            // In a loose ring round the player, kept inside the walls.
            var at = Player.transform.position + Quaternion.Euler(0, turn + i * 360f / (grunts + brutes), 0) * Vector3.forward * Random.Range(7f, 10f);
            float edge = HalfSize - 1.5f;
            at = new Vector3(Mathf.Clamp(at.x, -edge, edge), .05f, Mathf.Clamp(at.z, -edge, edge));
            all.Add(Enemy.Spawn(i < grunts ? Enemy.Grunt : Enemy.Brute, at));
        }
        enemies = all;
        Fx.Sound("wave");
    }

    /// <summary>Enemies take turns, so the player is never hit from all sides at once.</summary>
    public bool MayAttack(Enemy asking)
    {
        int busy = 0;
        foreach (var e in enemies) if (e != asking && e.Attacking) busy++;
        return busy < mostAttackers;
    }

    public void EnemyGone(Enemy e)
    {
        enemies = new List<Enemy>(enemies);
        enemies.Remove(e);
    }

    public void PlayerDied() => Over = true;
}
