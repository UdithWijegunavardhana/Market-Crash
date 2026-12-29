using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Strolls around its spot. Hops when it has something to collect.</summary>
    public class FarmAnimal : MonoBehaviour
    {
        private const float StrollRadius = 0.45f;
        private const float StrollSpeed = 0.35f;
        private const float TurnSpeed = 3f;
        private const float MinRest = 1.5f;
        private const float MaxRest = 5f;
        private const float ArriveDistance = 0.03f;
        private const float StepHeight = 0.03f;
        private const float StepSpeed = 12f;
        private const float HopHeight = 0.18f;
        private const float HopSpeed = 6f;
        private const float TapMargin = 1.35f;

        [SerializeField] private Transform body;
        [SerializeField] private float size = 1f;

        private Vector3 target;
        private float restUntil;
        private float phase;

        public bool Invites { get; set; }

        public void Configure(Transform bodyRoot, float bodySize)
        {
            body = bodyRoot;
            size = bodySize;
        }

        public bool IsHit(Ray ray) => new Bounds(transform.position + Vector3.up * size / 2f, Vector3.one * size * TapMargin).IntersectRay(ray);

        private void Start()
        {
            phase = Random.value * Mathf.PI;
            transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Rest();
        }

        private void Update()
        {
            var way = target - transform.localPosition;
            var walking = Time.time > restUntil;
            if (walking && way.magnitude < ArriveDistance)
            {
                Rest();
                var place = Random.insideUnitCircle * StrollRadius;
                target = new Vector3(place.x, 0f, place.y);
            }
            else if (walking)
            {
                transform.localPosition += Vector3.ClampMagnitude(way, StrollSpeed * Time.deltaTime);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(way), TurnSpeed * Time.deltaTime);
            }

            var height = Invites ? HopHeight * Mathf.Abs(Mathf.Sin(Time.time * HopSpeed / 2f + phase)) : walking ? StepHeight * Mathf.Abs(Mathf.Sin(Time.time * StepSpeed)) : 0f;
            body.localPosition = Vector3.up * height;
        }

        private void Rest() => restUntil = Time.time + Random.Range(MinRest, MaxRest);
    }
}
