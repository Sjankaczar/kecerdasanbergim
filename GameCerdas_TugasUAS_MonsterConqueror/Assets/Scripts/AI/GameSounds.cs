using UnityEngine;

namespace MonsterConqueror.AI
{
    public enum Cue { Step, Attack, Damage, Monster, Pickup, Level, Recruit, Click, Heal }
    public sealed class GameSounds : MonoBehaviour
    {
        static GameSounds instance;
        AudioSource source;
        CharacterController controller;
        float stepAt;
        readonly AudioClip[] clips = new AudioClip[9];

        void Awake()
        {
            instance = this;
            controller = GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            float[] hz = { 95, 380, 170, 85, 880, 523, 392, 720, 659 };
            float[] durations = { .09f,.16f,.19f,.31f,.1f,.42f,.72f,.04f,.34f };
            var rng = new System.Random(14);
            const int rate = 22050;
            for (int i=0;i<clips.Length;i++)
            {
                var pcm = new float[(int)(rate * durations[i])];
                float phase = 0;
                for (int j=0;j<pcm.Length;j++)
                {
                    float t = (float)j / pcm.Length;
                    bool chord = i == 5 || i == 6 || i == (int)Cue.Heal;
                    float pitch = chord ? (t < .33f ? 1 : t < .66f ? 1.25f : 1.5f) :
                        i == 4 ? 1 + t*.5f : 1 - .6f*t;
                    phase += 2*Mathf.PI*hz[i]*pitch/rate;
                    float noise = (float)rng.NextDouble()*2-1;
                    float wave = Mathf.Sin(phase);
                    if (i < 4) wave = Mathf.Lerp(wave, noise, i == 1 ? .8f : .24f);
                    pcm[j] = wave * Mathf.Min(1,j/80f) * (1-t) * (i == 0 ? .09f : .23f);
                }
                clips[i] = AudioClip.Create(((Cue)i).ToString(),pcm.Length,1,rate,false);
                clips[i].SetData(pcm,0);
            }
        }
        public static void Play(Cue cue)
        {
            if (instance) instance.source.PlayOneShot(instance.clips[(int)cue]);
        }
        void Update()
        {
            if (!controller.enabled || !controller.isGrounded || Time.time < stepAt) return;
            float speed = Vector3.ProjectOnPlane(controller.velocity,Vector3.up).magnitude;
            if (speed < .2f) return;
            Play(Cue.Step);
            stepAt = Time.time + Mathf.Clamp(1.3f/speed,.2f,.46f);
        }
        void OnDestroy()
        {
            foreach (var clip in clips) Destroy(clip);
            if (instance == this) instance = null;
        }
    }
}
