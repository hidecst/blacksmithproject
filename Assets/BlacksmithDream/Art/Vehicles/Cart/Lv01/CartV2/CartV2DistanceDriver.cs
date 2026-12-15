using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BlacksmithDream.SideGrip
{
    // Only the new visual Animator is driven here. The game owns the player and cart transforms.
    [DefaultExecutionOrder(400)]
    [DisallowMultipleComponent]
    public sealed class CartV2DistanceDriver : MonoBehaviour
    {
        public Animator rider;
        public AnimationClip idle;
        public AnimationClip run;
        public Transform riderOrigin;
        [Min(0.01f)] public float metresPerCycle = 2.50f;
        [Min(0.01f)] public float blendSeconds = 0.085f;
        [Min(0.1f)] public float teleportMetres = 3.5f;
        public bool Ready => graph.IsValid() && isActiveAndEnabled;

        PlayableGraph graph;
        AnimationClipPlayable atRest, running;
        AnimationMixerPlayable mixer;
        Transform playerRoot;
        Vector3 previous;
        float phase, seconds, weight;
        bool sampled;
        Renderer sourceBody;
        bool wasOff;

        public void Bind(Transform root, Renderer originalBody)
        {
            if (!Ready || !root || !originalBody || originalBody.transform.IsChildOf(rider.transform)) return;
            if (root == playerRoot && sourceBody == originalBody) return;
            Unbind();
            sourceBody = originalBody;
            wasOff = originalBody.forceRenderingOff;
            originalBody.forceRenderingOff = true;
            playerRoot = root;
            ResetDistance();
        }

        public void Unbind()
        {
            if (sourceBody) sourceBody.forceRenderingOff = wasOff;
            sourceBody = null;
            playerRoot = null;
            sampled = false;
        }

        public void ResetDistance()
        {
            sampled = false;
            phase = seconds = weight = 0f;
            if (graph.IsValid()) Pose();
        }

        void OnEnable()
        {
            if (!rider || !riderOrigin || !idle || !run || idle.length <= 0f || run.length <= 0f)
            {
                Debug.LogError("Cart V2 requires its own Animator, origin and two clips.", this);
                return;
            }
            rider.applyRootMotion = false;
            rider.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Blacksmith side grip");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Rider", rider);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            atRest = AnimationClipPlayable.Create(graph, idle);
            running = AnimationClipPlayable.Create(graph, run);
            atRest.SetSpeed(0d);
            running.SetSpeed(0d);
            graph.Connect(atRest, 0, mixer, 0);
            graph.Connect(running, 0, mixer, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
            ResetDistance();
        }

        void LateUpdate()
        {
            if (!Ready) return;
            Vector3 current = playerRoot ? playerRoot.position : riderOrigin.position;
            Vector3 d = current - previous;
            previous = current;
            d.y = 0f;
            float dist = sampled ? d.magnitude : 0f;
            sampled = true;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (dist > teleportMetres) { ResetDistance(); return; }
            seconds = Mathf.Repeat(seconds + dt, idle.length);
            bool moving = dist > 0.02f * dt;
            if (moving) phase = Mathf.Repeat(phase + dist / Mathf.Max(0.01f, metresPerCycle), 1f);
            weight = Mathf.MoveTowards(weight, moving ? 1f : 0f, dt / Mathf.Max(0.01f, blendSeconds));
            Pose();
        }

        void Pose()
        {
            atRest.SetTime(seconds);
            running.SetTime(phase * run.length);
            float t = weight * weight * (3f - 2f * weight);
            mixer.SetInputWeight(0, 1f - t);
            mixer.SetInputWeight(1, t);
            graph.Evaluate(0f);
        }

        void OnDisable()
        {
            Unbind();
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
