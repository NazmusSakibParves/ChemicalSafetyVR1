using UnityEngine;

namespace ChemicalSafety.Presentable
{
    /// <summary>
    /// Client 2026-11-30: in Scenarios 6 and 8 the learner no longer glides to the fume hood (it frightened users); the hood is brought closer to the
    /// table instead, so the work under it can be read from the table. The room is shared with Scenarios 9, 10 and 13-18, so the hood moves ONLY while
    /// Scenario 6 / 8 play: <see cref="Apply"/> at the start of the flow, <see cref="Restore"/> at its end. The hood parts (glb, sash and its poke,
    /// light, duct, plate, tube, tint, vents) and the three container slots are plain Transforms collected by the scene builder; the lab keeps world
    /// data from Awake, so it is told about the shift as well (<see cref="Sc06Lab.ShiftHood"/>). Nothing here runs per frame and nothing is allocated.
    /// </summary>
    public sealed class HoodSlide : MonoBehaviour
    {
        [SerializeField] private Transform[] parts;
        [SerializeField] private Sc06Lab lab;
        [Tooltip("Metres the hood moves toward the learner (+Z). The table stands about 1.9 m in front of the hood, so keep it under about 1.5.")]
        [SerializeField] private float forward = 1.5f;

        private bool _applied;

        public bool Applied => _applied;

        public float Forward => forward;

        public void Apply() => Move(true);

        public void Restore() => Move(false);

        private void Move(bool apply)
        {
            if (_applied == apply || parts == null)
                return;
            _applied = apply;
            var d = new Vector3(0f, 0f, apply ? forward : -forward);
            for (var i = 0; i < parts.Length; i++)
                if (parts[i] != null)
                    parts[i].position += d;
            if (lab != null)
                lab.ShiftHood(d);
        }
    }
}
