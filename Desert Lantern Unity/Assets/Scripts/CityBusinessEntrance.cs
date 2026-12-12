using UnityEngine;

namespace DesertLantern
{
    /// <summary>Reusable, locally animated entrance shared by regional commercial shells.</summary>
    public sealed class CityBusinessEntrance : MonoBehaviour
    {
        public string BusinessId { get; private set; }
        public string BusinessName { get; private set; }
        public Transform DoorPivot { get; private set; }
        public Vector3 PromptPosition => transform.position;
        private bool open;
        private float visitorOpenUntil;
        private float angle;

        public void Configure(string id, string name, Transform doorPivot)
        {
            BusinessId = id;
            BusinessName = name;
            DoorPivot = doorPivot;
        }

        public bool IsNear(Vector3 position, float range = 2.35f) =>
            Vector2.Distance(new Vector2(position.x, position.z), new Vector2(transform.position.x, transform.position.z)) <= range;

        public void Toggle()
        {
            open = !open;
        }

        public void OpenForTraffic(float seconds = 3.2f)
        {
            visitorOpenUntil = Mathf.Max(visitorOpenUntil, Time.time + Mathf.Max(.2f, seconds));
        }

        private void Update()
        {
            if (DoorPivot == null) return;
            bool shouldOpen = open || Time.time < visitorOpenUntil;
            angle = Mathf.MoveTowards(angle, shouldOpen ? 94 : 0, Time.deltaTime * 235f);
            DoorPivot.localRotation = Quaternion.Euler(0, angle, 0);
        }
    }
}
