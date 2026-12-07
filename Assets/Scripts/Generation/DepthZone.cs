using UnityEngine;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// A band of floors with its own look and generation rules, e.g. floors 100-76 "Heartwood".
    /// Empty fields fall back to what the LevelBuilder has set.
    /// </summary>
    [CreateAssetMenu(fileName = "DepthZone", menuName = "Escape From Dungeon/Depth Zone")]
    public class DepthZone : ScriptableObject
    {
        [SerializeField] private string _displayName = "Zone";

        [Header("Floors (count down toward the surface)")]
        [Tooltip("Deepest floor of the zone, where the players enter it.")]
        [SerializeField] private int _fromFloor = 100;
        [Tooltip("Shallowest floor of the zone.")]
        [SerializeField] private int _toFloor = 76;

        [Header("Generation")]
        [Tooltip("Empty = the LevelBuilder's config.")]
        [SerializeField] private LevelGenerationConfig _config;
        [Tooltip("Rooms added on top of the config, growing from 0 on the first floor of the zone to this on its last.")]
        [SerializeField, Min(0)] private int _extraRoomsAtEnd;

        [Header("Materials (empty = the LevelBuilder's)")]
        [SerializeField] private Material _floorMaterial;
        [SerializeField] private Material _wallMaterial;
        [SerializeField] private Material _ceilingMaterial;
        [SerializeField] private Material _rootMaterial;
        [SerializeField] private Material _trunkMaterial;

        [Header("Atmosphere")]
        [SerializeField] private bool _overrideFog;
        [SerializeField] private Color _fogColor = new Color(0.02f, 0.05f, 0.06f);
        [SerializeField, Range(0f, 0.3f)] private float _fogDensity = 0.04f;
        [SerializeField] private bool _overrideAmbient;
        [SerializeField] private Color _ambientColor = new Color(0.05f, 0.08f, 0.1f);

        [Header("Heart and roots")]
        [SerializeField] private Color _heartLightColor = new Color(0.3f, 0.9f, 1f);
        [SerializeField, Min(0f)] private float _heartLightIntensity = 4f;
        [SerializeField, Min(0f)] private float _heartLightRange = 16f;
        [Tooltip("Multiplies the root thickness: lower = the tree's reach is weaker here.")]
        [SerializeField, Range(0.2f, 2f)] private float _rootThickness = 1f;

        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;
        public FloorRange Floors => new FloorRange(_fromFloor, _toFloor);
        public LevelGenerationConfig Config => _config;
        public int ExtraRoomsAtEnd => _extraRoomsAtEnd;

        public Material FloorMaterial => _floorMaterial;
        public Material WallMaterial => _wallMaterial;
        public Material CeilingMaterial => _ceilingMaterial;
        public Material RootMaterial => _rootMaterial;
        public Material TrunkMaterial => _trunkMaterial;

        public bool OverrideFog => _overrideFog;
        public Color FogColor => _fogColor;
        public float FogDensity => _fogDensity;
        public bool OverrideAmbient => _overrideAmbient;
        public Color AmbientColor => _ambientColor;

        public Color HeartLightColor => _heartLightColor;
        public float HeartLightIntensity => _heartLightIntensity;
        public float HeartLightRange => _heartLightRange;
        public float RootThickness => _rootThickness;
    }
}
