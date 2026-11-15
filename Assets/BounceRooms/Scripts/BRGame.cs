using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BounceRooms
{
    public sealed class BRGame : MonoBehaviour
    {
        public float masterVolume = 0.8f;
        public bool Playing { get; private set; }
        public int Stamps { get; private set; }
        public BRPlayer Player { get; private set; }
        public BRWorld World { get; private set; }
        public int WallMask { get { return 1 << 8; } }
        readonly List<BREnemy> enemies = new List<BREnemy>();
        readonly List<GameObject> stamps = new List<GameObject>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> effectPool = new List<AudioSource>();
        Material baseLit, baseUnlit, basePicture;
        AudioSource hum, heartbeat;
        Font font;
        string message = "", outcome = "";
        float messageUntil, startedAt, elapsed, pauseStarted, heartbeatAt;
        bool started, finished, paused;

        void Start()
        {
            // The starter scene intentionally contains only this root component.
            baseLit = Resources.Load<Material>("BounceRooms/Materials/BaseLit");
            baseUnlit = Resources.Load<Material>("BounceRooms/Materials/BaseUnlit");
            basePicture = Resources.Load<Material>("BounceRooms/Materials/BasePicture");
            if (baseLit == null || baseUnlit == null || basePicture == null)
            {
                Debug.LogError("Run Tools > BounceRooms > 1. Create scene first.");
                enabled = false; return;
            }
            font = TecuciPrologue.TPText.Font;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            QualitySettings.shadows = ShadowQuality.Disable;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.08f, 0.075f, 0.03f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.ambientLight = new Color(0.43f, 0.42f, 0.29f);
            var sun = new GameObject("Dim ambient light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 0.32f;
            sun.transform.rotation = Quaternion.Euler(50, 25, 0); sun.shadows = LightShadows.None;
            World = new BRWorld(); World.Build(this);
            var playerObject = new GameObject("Player");
            playerObject.transform.position = World.Position(3, 4) + Vector3.up * 0.05f;
            playerObject.transform.rotation = Quaternion.Euler(0, 180, 0);
            playerObject.AddComponent<CharacterController>();
            Player = playerObject.AddComponent<BRPlayer>(); Player.Init(this);
            foreach (Vector3 p in World.StampLocations)
            {
                var stamp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stamp.name = "Stamp - press E"; Destroy(stamp.GetComponent<Collider>());
                stamp.transform.position = p + Vector3.up * 1.05f;
                stamp.transform.localScale = new Vector3(0.55f, 0.18f, 0.55f);
                stamp.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(0.2f, 1, 0.62f), true);
                stamps.Add(stamp);
            }
            for (int i = 0; i < 3; i++)
            {
                var e = new GameObject("Follower " + i).AddComponent<BREnemy>();
                e.transform.position = World.EnemyLocations[i];
                string label = i == 0 ? "Pizza" : i == 1 ? "Nitoiu" : "Personaj3";
                Texture2D texture = Resources.Load<Texture2D>("BounceRooms/Textures/" + label);
                e.Init(this, label, texture, i == 0, i == 1 ? Color.magenta : Color.cyan);
                e.speed = 2.55f + i * 0.2f;
                e.gameObject.SetActive(false); enemies.Add(e);
            }
            hum = MakeSource(gameObject, false); hum.clip = Clip("Hum"); hum.loop = true; hum.volume = 0.16f;
            heartbeat = MakeSource(gameObject, false); heartbeat.clip = Clip("Heartbeat"); heartbeat.volume = 0.25f;
            for (int i = 0; i < 12; i++)
            {
                var obj = new GameObject("SFX pool " + i); obj.transform.SetParent(transform);
                effectPool.Add(MakeSource(obj, true));
            }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            // Audio and pointer lock deliberately start only after a user click.
            AudioListener.volume = masterVolume;
        }

        void StartOrResume()
        {
            if (!started) { started = true; startedAt = Time.time; hum.Play(); }
            if (paused) { startedAt += Time.time - pauseStarted; paused = false; }
            Playing = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            Message("Ia cele doua stampile. Revino la ghiseu cu E.", 5);
        }

        void Pause()
        {
            if (paused) return;
            paused = true; pauseStarted = Time.time; Playing = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            foreach (AudioSource source in effectPool) source.Stop();
        }

        void Update()
        {
            if (Player == null) return;
            if (BRInput.Key(KeyCode.R, true) && finished) Restart();
            if (finished) return;
            if (BRInput.Key(KeyCode.Escape, true) && Playing) { Pause(); return; }
            if (!Playing)
            {
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) { Pause(); return; }
            elapsed = Time.time - startedAt;
            if (Player.transform.position.y < -5) { Lose("mocheta"); return; }
            // First enemy awakens after a short tutorial, even before pickup.
            if (elapsed > 18 && !enemies[0].gameObject.activeSelf) enemies[0].gameObject.SetActive(true);
            foreach (var stamp in stamps)
            {
                if (!stamp.activeSelf) continue;
                stamp.transform.Rotate(0, 65 * Time.deltaTime, 0);
                if (Vector3.Distance(Player.transform.position + Vector3.up, stamp.transform.position) < 2.2f
                    && BRInput.Key(KeyCode.E, true))
                {
                    stamp.SetActive(false); Stamps++;
                    Sfx("Stamp", Player.transform.position, 0.65f);
                    Noise(stamp.transform.position, 60);
                    enemies[0].gameObject.SetActive(true);
                    enemies[1].gameObject.SetActive(true);
                    if (Stamps == 2)
                    {
                        enemies[2].gameObject.SetActive(true);
                        Sfx("Alarm", Player.transform.position, 0.4f);
                        Message("DOSAR COMPLET. INAPOI LA GHISEU!", 5);
                    }
                    else Message("1/2. Ceva te-a auzit...", 3);
                    break;
                }
            }
            if (BRInput.Key(KeyCode.E, true) &&
                Vector3.Distance(Player.transform.position, World.Reception) < 3.3f)
            {
                if (Stamps == 2) Win();
                else Message("XSlayder: Doua stampile. Apoi discutam. [text provizoriu]", 4);
            }
            float nearest = 100;
            foreach (BREnemy enemy in enemies)
                if (enemy.gameObject.activeSelf && !enemy.Stunned)
                    nearest = Mathf.Min(nearest, Vector3.Distance(enemy.transform.position, Player.transform.position));
            if (nearest < 10 && Time.time > heartbeatAt)
            {
                heartbeat.volume = Mathf.Lerp(0.4f, 0.08f, nearest / 10);
                heartbeat.Play(); heartbeatAt = Time.time + Mathf.Lerp(0.6f, 1.4f, nearest / 10);
            }
        }

        public void Noise(Vector3 position, float radius)
        {
            foreach (BREnemy e in enemies) if (e.gameObject.activeSelf) e.Hear(position, radius);
        }
        public void Message(string text, float duration)
        {
            message = text; messageUntil = Time.time + duration;
        }
        public void Lose(string who)
        {
            if (!Playing) return;
            outcome = "CERERE RESPINSA\nTe-a prins " + who + "."; Finish();
            Sfx("Caught", Player.transform.position, 0.6f);
        }
        void Win()
        {
            outcome = "DOSAR ACCEPTAT!\n... va lipseste copia.\nREVENITI MAINE."; Finish();
            Sfx("Door", Player.transform.position, 0.6f);
        }
        void Finish()
        {
            Playing = false; finished = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            hum.Stop(); heartbeat.Stop();
            foreach (BREnemy enemy in enemies) foreach (AudioSource a in enemy.GetComponents<AudioSource>()) a.Stop();
        }
        void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        void OnApplicationFocus(bool focus) { if (!focus && Playing) Pause(); }

        public AudioClip Clip(string name)
        {
            AudioClip clip;
            if (!clips.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("BounceRooms/Audio/" + name); clips[name] = clip;
            }
            return clip;
        }
        public AudioSource MakeSource(GameObject obj, bool spatial)
        {
            var source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = spatial ? 1 : 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 2; source.maxDistance = 22;
            source.dopplerLevel = 0;
            return source;
        }
        public void Sfx(string name, Vector3 position, float volume = 0.5f, float pitch = 1)
        {
            AudioClip clip = Clip(name); if (clip == null) return;
            foreach (AudioSource source in effectPool)
            {
                if (source.isPlaying) continue;
                source.transform.position = position; source.clip = clip;
                source.volume = volume; source.pitch = pitch; source.Play(); return;
            }
        }
        public Material MakeMaterial(Color color, bool unlit = false)
        {
            var material = new Material(unlit ? baseUnlit : baseLit);
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            return material;
        }
        public Material PictureMaterial(Texture2D texture, Color fallback)
        {
            Material material = texture != null ? new Material(basePicture) : MakeMaterial(fallback, true);
            if (texture != null)
            {
                material.mainTexture = texture;
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            }
            return material;
        }
        public GameObject Box(string label, Vector3 position, Vector3 scale, Material material, int layer = 0)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label; box.transform.position = position; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material; box.layer = layer;
            box.isStatic = true; return box;
        }
        public void Sign(string text, Vector3 position, float size, Transform parent = null)
        {
            var sign = new GameObject("Sign " + text);
            sign.transform.position = position;
            if (parent != null) sign.transform.SetParent(parent, true);
            sign.transform.rotation = Quaternion.Euler(0, 180, 0);
            var tm = sign.AddComponent<TextMesh>(); tm.text = text;
            tm.font = font; tm.fontSize = 48; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.9f, 0.95f, 0.65f);
            sign.GetComponent<Renderer>().sharedMaterial = font.material;
        }

        void OnGUI()
        {
            if (Player == null) return;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.skin.font = font;
            var label = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            var center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 26 };
            var title = new GUIStyle(center) { fontSize = 44, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(24, 16, 600, 35), "STAI, STAI!  /  STAMPILE " + Stamps + "/2", label);
            GUI.Label(new Rect(w - 150, 16, 145, 35), elapsed.ToString("0.0") + " s", label);
            if (Playing)
            {
                GUI.Label(new Rect(w / 2 - 10, h / 2 - 18, 20, 36), "+", center);
                GUI.Label(new Rect(24, h - 62, w - 48, 55),
                    "WASD + mouse | Tine / elibereaza SPACE: salt | SHIFT: frana | E: interactiune | ESC: pauza", label);
                if (Player.Charge > 0)
                {
                    GUI.Box(new Rect(w / 2 - 155, h - 108, 310, 25), "");
                    GUI.DrawTexture(new Rect(w / 2 - 150, h - 103, 300 * Player.Charge, 15), Texture2D.whiteTexture);
                }
                if (Time.time < messageUntil)
                    GUI.Label(new Rect(w / 2 - 450, 80, 900, 80), message, center);
                foreach (var stamp in stamps)
                    if (stamp.activeSelf && Vector3.Distance(Player.transform.position + Vector3.up, stamp.transform.position) < 2.2f)
                        GUI.Label(new Rect(w / 2 - 180, h / 2 + 35, 360, 50), "[E] Ia stampila", center);
            }
            else
            {
                GUI.Box(new Rect(w / 2 - 400, h / 2 - 240, 800, 480), "");
                GUI.Label(new Rect(w / 2 - 375, h / 2 - 210, 750, 150),
                    finished ? outcome : "STAI, STAI!\nBACKROOMS DE BLOC", title);
                GUI.Label(new Rect(w / 2 - 350, h / 2 - 25, 700, 120), finished ?
                    "Timp: " + elapsed.ToString("0.0") + " s.\nR pentru inca o incercare." :
                    "Doua stampile. Un ghiseu. Trei urmaritori.\nRicoșeaza din pereti. Aterizeaza pe urmaritori ca sa scapi.\nCastile te ajuta sa auzi cine vine.", center);
                GUI.Label(new Rect(w / 2 - 300, h / 2 + 92, 130, 35), "Volum", label);
                masterVolume = GUI.HorizontalSlider(new Rect(w / 2 - 140, h / 2 + 103, 360, 22), masterVolume, 0, 1);
                AudioListener.volume = masterVolume;
                var button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
                if (GUI.Button(new Rect(w / 2 - 200, h / 2 + 150, 400, 55),
                    finished ? "JOACA DIN NOU" : started ? "CONTINUA" : "INTRA IN CLADIRE", button))
                {
                    if (finished) Restart(); else StartOrResume();
                }
            }
            GUI.matrix = old;
        }
    }
}
