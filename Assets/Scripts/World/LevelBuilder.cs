using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using EscapeFromDungeon.Players;
using EscapeFromDungeon.Run;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;
using VContainer.Unity;
using NVector2 = System.Numerics.Vector2;
using NVector3 = System.Numerics.Vector3;

namespace EscapeFromDungeon.World
{
    /// <summary>
    /// Builds the current floor in the scene: generates the layout from the floor seed,
    /// makes floor / wall / ceiling meshes and the tree, bakes the NavMesh, grows the glowing roots,
    /// then spawns the exit, chests, decor and enemies, and fits the map camera to the level.
    /// All decisions come from the seed, so every machine builds the same floor.
    /// FloorSync says when to build, because a client has to hear the seed from the host first.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public class LevelBuilder : MonoBehaviour
    {
        [Tooltip("Used when there is no zone set, or no zone covers the floor or sets a config.")]
        [SerializeField] private LevelGenerationConfig _config;

        [Tooltip("Depth zones: each band of floors gets its own look and generation rules. Empty = only the config above.")]
        [SerializeField] private DepthZoneSet _zones;

        [Header("Debug (editor only)")]
        [Tooltip("Play this scene directly and start on this floor instead of 100. 0 = off. " +
                 "Ignored when the run comes from the main menu or a save.")]
        [SerializeField, Range(0, RunState.StartingFloor)] private int _debugStartFloor;

        [Header("Space")]
        [Tooltip("Size of one grid cell in metres.")]
        [SerializeField, Min(0.5f)] private float _cellSize = 2f;
        [SerializeField, Min(1f)] private float _wallHeight = 4f;
        [Tooltip("Metres covered by one repeat of a texture.")]
        [SerializeField, Min(0.1f)] private float _textureSize = 2f;

        [Header("Materials")]
        [SerializeField] private Material _floorMaterial;
        [SerializeField] private Material _wallMaterial;
        [SerializeField] private Material _ceilingMaterial;

        [Header("Prefabs")]
        [SerializeField] private GameObject _exitPrefab;
        [SerializeField] private GameObject _chestPrefab;
        [SerializeField] private GameObject _enemyPrefab;
        [SerializeField] private GameObject[] _decorPrefabs = new GameObject[0];

        [Header("Placement")]
        [SerializeField] private float _playerSpawnHeight = 1f;
        [SerializeField] private float _chestHeight = 0.5f;
        [Tooltip("How far the chest pivot stays from the walls it is pushed against.")]
        [SerializeField, Min(0f)] private float _chestDistanceFromWall = 0.25f;
        [SerializeField] private Vector2 _decorScaleRange = new Vector2(0.3f, 0.6f);

        [Header("Tree and roots")]
        [Tooltip("Glowing material of the roots, e.g. URP Lit with Emission.")]
        [SerializeField] private Material _rootMaterial;
        [Tooltip("Trunk material. Empty = the root material.")]
        [SerializeField] private Material _trunkMaterial;
        [Tooltip("Optional tree model. Empty = a generated trunk.")]
        [SerializeField] private GameObject _treePrefab;
        [SerializeField, Min(0.1f)] private float _trunkRadius = 0.7f;
        [SerializeField, Min(0.01f)] private float _rootMaxRadius = 0.35f;
        [SerializeField, Min(0.005f)] private float _rootMinRadius = 0.04f;
        [Tooltip("1 = roots thin out evenly; higher = thick only near the heart.")]
        [SerializeField, Range(0.5f, 4f)] private float _rootFalloff = 1.5f;
        [Tooltip("How far roots wander inside a cell, as a share of the cell size.")]
        [SerializeField, Range(0f, 0.45f)] private float _rootWander = 0.3f;
        [SerializeField] private Color _heartLightColor = new Color(0.3f, 0.9f, 1f);
        [SerializeField, Min(0f)] private float _heartLightIntensity = 4f;
        [SerializeField, Min(0f)] private float _heartLightRange = 16f;
        [Tooltip("A point light with shadows renders 6 shadow maps, which halves the flashlight's shadow quality.")]
        [SerializeField] private bool _heartLightShadows;

        [Header("Gates")]
        [Tooltip("Gate slab material. Empty = the wall material.")]
        [SerializeField] private Material _gateMaterial;
        [SerializeField, Min(0.05f)] private float _gateThickness = 0.4f;

        [Header("Map")]
        [SerializeField] private Camera _mapCamera;
        [SerializeField, Min(0f)] private float _mapMargin = 4f;

        private const int MaxPlayers = 4;

        private RunState _runState;
        private IObjectResolver _resolver;
        private PlayerHud _hud;
        private LevelSpace _space;
        private IReadOnlyList<Cell> _playerSpawnCells;
        private NavMeshSurface _navMeshSurface;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<MazeGateView> _gateViews = new List<MazeGateView>();
        private readonly List<ChestInteract> _chests = new List<ChestInteract>();
        private Material _gateMaterialInstance;
        private LevelGenerationConfig _activeConfig;

        public LevelLayout Layout { get; private set; }

        /// <summary>The floor seed everything on this floor was built from.</summary>
        public int Seed { get; private set; }

        /// <summary>Open/closed state of the shifting passages; null until the level is built.</summary>
        public MazeGates Gates { get; private set; }

        /// <summary>Depth zone of this floor; null if the floor has none.</summary>
        public DepthZone Zone { get; private set; }

        public ShiftTiming ShiftTiming => new ShiftTiming(_activeConfig.ShiftIntervalMin,
            _activeConfig.ShiftIntervalMax, _activeConfig.ShiftWarningSeconds);

        /// <summary>Chests of this floor, in the same order on every machine.</summary>
        public IReadOnlyList<ChestInteract> Chests => _chests;

        public MazeGateView GateView(int gate) => _gateViews[gate];

        [Inject]
        public void Construct(RunState runState, IObjectResolver resolver, PlayerHud hud)
        {
            _runState = runState;
            _resolver = resolver;
            _hud = hud;
        }

        /// <summary>
        /// Builds the floor the run is on. <paramref name="openGates"/> is the host's current gate state;
        /// null = the state the floor starts with. <paramref name="openChests"/> = chests that are already open.
        /// </summary>
        public void Build(bool[] openGates = null, bool[] openChests = null)
        {
            ApplyDebugStartFloor();
            int floor = _runState.CurrentFloor;
            ApplyZone(floor, out GenerationSettings settings);

            string zoneName = Zone != null ? $" - {Zone.DisplayName}" : "";
            Debug.Log($"Welcome to floor {floor}{zoneName}!");
            _hud.ShowMessage($"Floor {floor}{zoneName}", 4f);

            int seed = _runState.FloorSeed;
            Seed = seed;
            var space = new LevelSpace(_cellSize, _wallHeight);
            _space = space;
            Layout = new LevelGenerator().Generate(seed, settings);

            BuildGeometry(space);
            BuildTree(space); // before the bake, so enemies walk around the trunk
            BakeNavMesh();
            BuildRoots(space, seed); // after the bake: roots are only visual and never block anyone
            BuildGates(space, seed, openGates); // after the bake: closed gates cut the NavMesh with obstacles instead

            // Separate stream for cosmetic choices, so tweaking decor never changes the layout
            var props = new System.Random(unchecked(seed * 31 + 17));

            _playerSpawnCells = PlayerSpawnCells.Pick(Layout, MaxPlayers);
            Spawn(_exitPrefab, space.CellCenter(Layout.Exit), Quaternion.identity);
            PlaceChests(space, openChests);
            PlaceDecor(space, props);
            SpawnEnemies(space); // after the bake, so the NavMeshAgent lands on a NavMesh
            FitMapCamera(space);
        }

        /// <summary>Opens and closes gates, both in the maze state and in the scene.</summary>
        public void ShiftGates(IReadOnlyList<GateChange> changes)
        {
            Gates.Apply(changes);
            foreach (GateChange change in changes) GateView(change.Gate).SetOpen(change.Open);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes)
            {
                if (mesh != null) Destroy(mesh);
            }

            _meshes.Clear();
            if (_gateMaterialInstance != null) Destroy(_gateMaterialInstance);
        }

        /// <summary>
        /// When the scene is played directly the run is untouched (seed 0, floor 100): jump to the debug floor once.
        /// After that the floor has moved on, so descending works as usual.
        /// </summary>
        private void ApplyDebugStartFloor()
        {
#if UNITY_EDITOR
            bool untouchedRun = _runState.RunSeed == 0 && _runState.CurrentFloor == RunState.StartingFloor;
            if (_debugStartFloor <= 0 || !untouchedRun) return;

            _runState.Restore(_runState.RunSeed, _debugStartFloor, new PlayerItems());
            Debug.Log($"Debug start floor: {_debugStartFloor}.", this);
#endif
        }

        /// <summary>
        /// Picks the depth zone of the floor and lets it override the config, materials, lights and atmosphere.
        /// Only scene-local values change, so the next floor starts from the inspector values again.
        /// </summary>
        private void ApplyZone(int floor, out GenerationSettings settings)
        {
            float progress = 0f;
            Zone = _zones != null ? _zones.Find(floor, out progress) : null;
            if (_zones != null && Zone == null) Debug.LogWarning($"No depth zone covers floor {floor}; using the default config.", this);

            _activeConfig = Zone != null && Zone.Config != null ? Zone.Config : _config;
            settings = _activeConfig.ToSettings();
            if (Zone == null) return;

            int extraRooms = DepthZoneTable.Ramp(Zone.ExtraRoomsAtEnd, progress);
            settings.MinRooms += extraRooms;
            settings.MaxRooms += extraRooms;

            if (Zone.FloorMaterial != null) _floorMaterial = Zone.FloorMaterial;
            if (Zone.WallMaterial != null) _wallMaterial = Zone.WallMaterial;
            if (Zone.CeilingMaterial != null) _ceilingMaterial = Zone.CeilingMaterial;
            if (Zone.RootMaterial != null) _rootMaterial = Zone.RootMaterial;
            if (Zone.TrunkMaterial != null) _trunkMaterial = Zone.TrunkMaterial;

            _heartLightColor = Zone.HeartLightColor;
            _heartLightIntensity = Zone.HeartLightIntensity;
            _heartLightRange = Zone.HeartLightRange;
            _rootMaxRadius *= Zone.RootThickness;
            _rootMinRadius *= Zone.RootThickness;

            // RenderSettings belong to the scene, which is reloaded for every floor, so nothing leaks between floors
            if (Zone.OverrideFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Zone.FogColor;
                RenderSettings.fogDensity = Zone.FogDensity;
            }

            if (Zone.OverrideAmbient)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = Zone.AmbientColor;
            }
        }

        private void BuildGates(LevelSpace space, int seed, bool[] openGates)
        {
            Gates = new MazeGates(Layout, seed, _activeConfig.ToGateSettings());
            if (openGates != null) Gates.Restore(openGates);
            if (Gates.Gates.Count == 0) return;

            // One copy of the material, tiled so the stone is not stretched over the slab
            Material source = _gateMaterial != null ? _gateMaterial : _wallMaterial;
            _gateMaterialInstance = new Material(source)
            {
                mainTextureScale = new Vector2(space.CellSize / _textureSize, space.WallHeight / _textureSize)
            };

            var size = new Vector3(space.CellSize, space.WallHeight, _gateThickness);

            foreach (Gate gate in Gates.Gates)
            {
                System.Numerics.Vector3 a = space.CellCenter(gate.DoorA);
                System.Numerics.Vector3 b = space.CellCenter(gate.DoorB);
                Vector3 middle = ToWorld((a + b) / 2f);
                Vector3 along = new Vector3(b.X - a.X, 0f, b.Z - a.Z).normalized;

                var gateObject = new GameObject($"Gate {gate.Index}");
                gateObject.transform.SetParent(transform, false);
                gateObject.transform.SetPositionAndRotation(middle, transform.rotation * Quaternion.LookRotation(along));

                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Slab";
                slab.transform.SetParent(gateObject.transform, false);
                slab.transform.localScale = size;
                slab.GetComponent<MeshRenderer>().sharedMaterial = _gateMaterialInstance;

                var view = gateObject.AddComponent<MazeGateView>();
                view.Initialize(gate.Index, slab.transform, size, Gates.IsOpen(gate.Index));
                _gateViews.Add(view);
            }
        }

        private void BuildGeometry(LevelSpace space)
        {
            LevelMeshes meshes = LevelMeshBuilder.Build(Layout, space, _textureSize);

            CreateSurface("Floor", meshes.Floor, _floorMaterial, ShadowCastingMode.On);
            // One-sided faces: cast shadows from both sides so light does not leak through
            CreateSurface("Walls", meshes.Walls, _wallMaterial, ShadowCastingMode.TwoSided);
            CreateSurface("Ceiling", meshes.Ceiling, _ceilingMaterial, ShadowCastingMode.TwoSided);
        }

        private void BuildTree(LevelSpace space)
        {
            if (!Layout.Tree.HasValue) return;

            Vector3 treePosition = ToWorld(space.CellCenter(Layout.Tree.Value));

            if (_treePrefab != null)
            {
                Instantiate(_treePrefab, treePosition, transform.rotation, transform);
            }
            else
            {
                MeshData trunk = RootMeshBuilder.BuildTrunk(space.CellCenter(Layout.Tree.Value), space.WallHeight,
                    _trunkRadius, _trunkRadius * 0.65f);
                CreateSurface("Trunk", trunk, _trunkMaterial != null ? _trunkMaterial : _rootMaterial,
                    ShadowCastingMode.On, withCollider: true);
            }

            var lightObject = new GameObject("HeartLight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = treePosition + Vector3.up * (space.WallHeight * 0.6f);

            var heartLight = lightObject.AddComponent<Light>();
            heartLight.type = LightType.Point;
            heartLight.color = _heartLightColor;
            heartLight.intensity = _heartLightIntensity;
            heartLight.range = _heartLightRange;
            heartLight.shadows = _heartLightShadows ? LightShadows.Soft : LightShadows.None;
        }

        private void BuildRoots(LevelSpace space, int seed)
        {
            var settings = new RootSettings
            {
                MaxRadius = _rootMaxRadius,
                MinRadius = Mathf.Min(_rootMinRadius, _rootMaxRadius),
                Falloff = _rootFalloff,
                Wander = _rootWander
            };

            RootNetwork roots = RootNetwork.Build(Layout, space, seed, settings);
            CreateSurface("Roots", RootMeshBuilder.BuildRoots(roots), _rootMaterial, ShadowCastingMode.Off, withCollider: false);
        }

        private void CreateSurface(string surfaceName, MeshData data, Material material, ShadowCastingMode shadows,
            bool withCollider = true)
        {
            if (data.Triangles.Count == 0) return;

            var mesh = new Mesh { name = surfaceName };
            if (data.Vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;

            mesh.SetVertices(ToUnity(data.Vertices));
            mesh.SetNormals(ToUnity(data.Normals));
            mesh.SetUVs(0, ToUnity(data.Uvs));
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); // for normal-mapped materials
            _meshes.Add(mesh);

            var surface = new GameObject(surfaceName);
            surface.transform.SetParent(transform, false);

            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = surface.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = shadows;
            if (withCollider) surface.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void BakeNavMesh()
        {
            _navMeshSurface = GetComponent<NavMeshSurface>();
            _navMeshSurface.collectObjects = CollectObjects.Children; // only the level geometry
            _navMeshSurface.BuildNavMesh();
        }

        /// <summary>Where player number <paramref name="index"/> starts: side by side in the start room.</summary>
        public Vector3 PlayerSpawnPoint(int index) =>
            ToWorld(_space.CellCenter(_playerSpawnCells[index % _playerSpawnCells.Count], _playerSpawnHeight));

        private void PlaceChests(LevelSpace space, bool[] openChests)
        {
            if (_chestPrefab == null) return;

            float push = Mathf.Max(0f, space.CellSize / 2f - _chestDistanceFromWall);

            foreach (LevelSpot spot in Layout.Chests)
            {
                NVector3 position = space.CellCenter(spot.Cell, _chestHeight);
                NVector2 pull = LevelSpace.WallPull(Layout, spot.Cell);
                Quaternion rotation = Quaternion.identity;

                if (pull != NVector2.Zero)
                {
                    // The model is authored backwards: its +Z points into the wall, so the lock faces the room
                    rotation = Quaternion.LookRotation(new Vector3(pull.X, 0f, pull.Y).normalized);
                    position += new NVector3(pull.X * push, 0f, pull.Y * push); // each component is -1, 0 or 1
                }

                var chest = Spawn(_chestPrefab, position, rotation).GetComponent<ChestInteract>();
                chest.Index = _chests.Count;
                if (openChests != null && openChests[chest.Index]) chest.Open(silent: true);
                _chests.Add(chest);
            }
        }

        private void PlaceDecor(LevelSpace space, System.Random random)
        {
            if (_decorPrefabs == null || _decorPrefabs.Length == 0) return;

            foreach (LevelSpot spot in Layout.Decor)
            {
                GameObject prefab = _decorPrefabs[random.Next(_decorPrefabs.Length)];
                if (prefab == null) continue;

                // Keep the prefab's own rotation so it stands upright, then spin it around world Y
                GameObject decor = Instantiate(prefab, ToWorld(space.CellCenter(spot.Cell)), prefab.transform.rotation, transform);
                decor.transform.Rotate(0f, Range(random, 0f, 360f), 0f, Space.World);
                decor.transform.localScale *= Range(random, _decorScaleRange.x, _decorScaleRange.y);
            }
        }

        private void SpawnEnemies(LevelSpace space)
        {
            if (_enemyPrefab == null) return;

            foreach (LevelSpot spot in Layout.Enemies)
            {
                Spawn(_enemyPrefab, space.CellCenter(spot.Cell), Quaternion.identity);
            }
        }

        private void FitMapCamera(LevelSpace space)
        {
            if (_mapCamera == null) return;

            MapFrame frame = space.FitMap(Layout.Min, Layout.Max, _mapCamera.aspect, _mapMargin);
            Vector3 center = ToWorld(new NVector3(frame.CenterX, 0f, frame.CenterZ));

            _mapCamera.transform.position = new Vector3(center.x, _mapCamera.transform.position.y, center.z);
            _mapCamera.orthographicSize = frame.OrthographicSize;
        }

        /// <summary>Spawns a prefab that needs injection (exit, chests, enemies).</summary>
        private GameObject Spawn(GameObject prefab, NVector3 levelPosition, Quaternion rotation)
        {
            if (prefab == null) return null;
            return _resolver.Instantiate(prefab, ToWorld(levelPosition), transform.rotation * rotation);
        }

        private Vector3 ToWorld(NVector3 levelPosition) =>
            transform.TransformPoint(new Vector3(levelPosition.X, levelPosition.Y, levelPosition.Z));

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);

        private static List<Vector3> ToUnity(List<NVector3> source)
        {
            var result = new List<Vector3>(source.Count);
            foreach (NVector3 v in source) result.Add(new Vector3(v.X, v.Y, v.Z));
            return result;
        }

        private static List<Vector2> ToUnity(List<NVector2> source)
        {
            var result = new List<Vector2>(source.Count);
            foreach (NVector2 v in source) result.Add(new Vector2(v.X, v.Y));
            return result;
        }
    }
}
