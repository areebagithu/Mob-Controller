using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Lightweight zero-allocation motion for environmental props (windmill sails, river shimmer, banners).
    /// </summary>
    public class AmbientPropMotion : MonoBehaviour
    {
        public enum MotionType
        {
            SpinLocalZ,
            SpinLocalY,
            BobVertical
        }

        [SerializeField] private MotionType motionType = MotionType.SpinLocalZ;
        [SerializeField] private float speed = 35f;
        [SerializeField] private float amplitude = 0.08f;

        private Vector3 _baseLocalPos;
        private float _phase;

        public void Configure(MotionType type, float motionSpeed, float bobAmplitude = 0.08f)
        {
            motionType = type;
            speed = motionSpeed;
            amplitude = bobAmplitude;
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _phase = (Mathf.Abs(GetInstanceID()) % 64) * 0.15f;
        }

        private void Update()
        {
            switch (motionType)
            {
                case MotionType.SpinLocalZ:
                    transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self);
                    break;
                case MotionType.SpinLocalY:
                    transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.Self);
                    break;
                case MotionType.BobVertical:
                    float yOffset = Mathf.Sin((Time.time * speed) + _phase) * amplitude;
                    transform.localPosition = new Vector3(_baseLocalPos.x, _baseLocalPos.y + yOffset, _baseLocalPos.z);
                    break;
            }
        }
    }
}
