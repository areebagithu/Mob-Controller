using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Shared base for timed / area lane hazards built from LevelData.HazardSpec.
    /// Every hazard telegraphs before it hurts so players can react.
    /// </summary>
    public abstract class LaneHazard : MonoBehaviour
    {
        protected static readonly Collider[] OverlapBuffer = new Collider[128];

        protected GameManager gameManager;
        protected FeedbackManager feedbackManager;
        protected float width = 2f;
        protected float depth = 1.4f;
        protected float strength = 1f;
        protected float phase;

        protected bool IsLive => gameManager != null && gameManager.IsPlaying;

        public void Setup(GameManager gm, FeedbackManager fb, float w, float d, float str, float ph, Material template)
        {
            gameManager = gm;
            feedbackManager = fb;
            width = Mathf.Max(0.6f, w);
            depth = Mathf.Max(0.6f, d);
            strength = str;
            phase = ph;
            Build(template);
        }

        protected abstract void Build(Material template);

        protected BoxCollider AddTrigger(Vector3 center, Vector3 size)
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = center;
            col.size = size;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
            int layer = LayerMask.NameToLayer("GateTrigger");
            if (layer >= 0) gameObject.layer = layer;
            return col;
        }
    }
}
