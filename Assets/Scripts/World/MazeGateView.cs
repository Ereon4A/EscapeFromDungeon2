using UnityEngine;
using UnityEngine.AI;

namespace EscapeFromDungeon.World
{
    /// <summary>
    /// A stone slab in a passage that slides down from the ceiling to close it and back up to open it.
    /// Closed, it blocks players with its collider and cuts the NavMesh so enemies look for another way.
    /// It never crushes anyone: while a character stands under it, the slab waits.
    /// </summary>
    public class MazeGateView : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _moveDuration = 2.5f;

        private Transform _slab;
        private NavMeshObstacle _obstacle;
        private Vector3 _size;
        private float _closedY;
        private float _openY;
        private float _progress; // 0 = open, 1 = closed
        private bool _wantsOpen = true;

        public int Gate { get; private set; }
        public bool IsOpen => _wantsOpen;
        public bool IsFullyOpen => _progress <= 0f;

        /// <summary>
        /// Sets the gate up around an existing slab child.
        /// <paramref name="size"/> is the slab size in local space; the gate's pivot is on the floor.
        /// </summary>
        public void Initialize(int gate, Transform slab, Vector3 size, bool open)
        {
            Gate = gate;
            _slab = slab;
            _size = size;
            _closedY = size.y / 2f;
            _openY = size.y * 1.5f + 0.05f; // tucked above the ceiling

            _obstacle = gameObject.AddComponent<NavMeshObstacle>();
            _obstacle.shape = NavMeshObstacleShape.Box;
            _obstacle.size = size;
            _obstacle.center = new Vector3(0f, size.y / 2f, 0f);
            _obstacle.carving = true;
            _obstacle.carveOnlyStationary = false;

            _wantsOpen = open;
            _progress = open ? 0f : 1f;
            _obstacle.enabled = !open;
            UpdateSlab();
        }

        public void SetOpen(bool open)
        {
            _wantsOpen = open;

            // Enemies re-route as soon as a gate starts closing; an opening gate frees the way when it is up
            if (!open && _obstacle != null) _obstacle.enabled = true;
        }

        /// <summary>True while a player or enemy stands in the gate's passage.</summary>
        public bool IsOccupied()
        {
            Vector3 center = transform.TransformPoint(new Vector3(0f, _size.y / 2f, 0f));
            Collider[] hits = Physics.OverlapBox(center, _size / 2f, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider hit in hits)
            {
                if (hit.transform == _slab) continue;
                if (hit.GetComponentInParent<CharacterController>() != null) return true;
                if (hit.GetComponentInParent<NavMeshAgent>() != null) return true;
            }
            return false;
        }

        private void Update()
        {
            float target = _wantsOpen ? 0f : 1f;
            if (Mathf.Approximately(_progress, target)) return;

            // Closing waits for the passage to clear, so nobody is crushed or pushed through a wall
            if (!_wantsOpen && IsOccupied()) return;

            _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime / _moveDuration);
            UpdateSlab();

            if (_wantsOpen && _progress <= 0f && _obstacle != null) _obstacle.enabled = false;
        }

        private void UpdateSlab()
        {
            // Ease in and out: heavy stone starts and stops slowly
            float eased = Mathf.SmoothStep(0f, 1f, _progress);
            _slab.localPosition = new Vector3(0f, Mathf.Lerp(_openY, _closedY, eased), 0f);
        }
    }
}
