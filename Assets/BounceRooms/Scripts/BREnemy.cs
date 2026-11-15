using System.Collections.Generic;
using UnityEngine;

namespace BounceRooms
{
    public sealed class BREnemy : MonoBehaviour
    {
        public string characterName;
        public float speed = 2.8f;
        public bool isPizza;
        BRGame game;
        Transform picture;
        AudioSource voice;
        List<Vector3> route = new List<Vector3>();
        Vector3 target;
        float refresh, stunnedUntil, nextVoice;
        int node;
        bool chasing;
        public bool Stunned { get { return Time.time < stunnedUntil; } }

        public void Init(BRGame owner, string label, Texture2D texture, bool pizza, Color color)
        {
            game = owner; characterName = label; isPizza = pizza; target = transform.position;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Billboard";
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = Vector3.up * 1.22f;
            visual.transform.localScale = new Vector3(1.35f, 2.35f, 1);
            visual.GetComponent<Renderer>().sharedMaterial = game.PictureMaterial(texture, color);
            picture = visual.transform;
            game.Sign(label, transform.position + Vector3.up * 2.65f, 0.065f, transform);
            voice = game.MakeSource(gameObject, true);
            voice.maxDistance = pizza ? 44 : 26;
            voice.minDistance = pizza ? 7 : 2;
            nextVoice = Time.time + Random.Range(2, 5);
        }

        public void Hear(Vector3 location, float radius)
        {
            if (Vector3.Distance(transform.position, location) > radius) return;
            target = location; refresh = 0;
        }

        void Update()
        {
            if (game == null || game.Player == null) return;
            Vector3 eye = game.Player.view.transform.position;
            picture.rotation = Quaternion.LookRotation((picture.position - eye).normalized);
            if (!game.Playing) return;
            if (Stunned)
            {
                picture.localScale = new Vector3(1.6f, 0.6f, 1);
                picture.localPosition = Vector3.up * 0.4f;
                return;
            }
            picture.localScale = new Vector3(1.35f, 2.35f, 1);
            picture.localPosition = Vector3.up * (1.22f + Mathf.Sin(Time.time * 7) * 0.035f);
            Vector3 playerPosition = game.Player.transform.position;
            float distance = Vector3.Distance(transform.position, playerPosition);
            Vector3 toEye = eye - (transform.position + Vector3.up * 1.2f);
            bool sees = distance < 17 && !Physics.Raycast(transform.position + Vector3.up * 1.2f,
                toEye.normalized, toEye.magnitude, game.WallMask, QueryTriggerInteraction.Ignore);
            if (sees || game.Stamps == 2) { chasing = true; target = playerPosition; }
            else chasing = false;
            bool atCellCenter = Mathf.Abs(transform.position.x / BRWorld.Cell - Mathf.Round(transform.position.x / BRWorld.Cell)) < 0.05f
                && Mathf.Abs(transform.position.z / BRWorld.Cell - Mathf.Round(transform.position.z / BRWorld.Cell)) < 0.05f;
            if (Time.time > refresh && (node >= route.Count || atCellCenter))
            {
                route = game.World.Path(transform.position, target); node = 0;
                refresh = Time.time + 0.45f;
            }
            if (node < route.Count)
            {
                Vector3 next = route[node]; next.y = transform.position.y;
                transform.position = Vector3.MoveTowards(transform.position, next,
                    speed * (chasing ? 1 : 0.65f) * Mathf.Min(Time.deltaTime, 0.05f));
                if (Vector3.Distance(transform.position, next) < 0.12f) node++;
            }
            if (Time.time > nextVoice && !voice.isPlaying)
            {
                AudioClip clip = game.Clip(isPizza ? (chasing ? "PizzaChase" : "PizzaCue") : characterName + "Chase");
                if (clip != null) { voice.clip = clip; voice.volume = isPizza ? 1f : 0.65f; voice.Play(); }
                else game.Sfx("Keys", transform.position, 0.3f);
                nextVoice = Time.time + Random.Range(9, 14);
            }
            Vector2 delta = new Vector2(playerPosition.x - transform.position.x, playerPosition.z - transform.position.z);
            if (delta.magnitude < 0.85f)
            {
                if (playerPosition.y > 1.45f && playerPosition.y < 2.5f && game.Player.Velocity.y < -0.3f)
                {
                    stunnedUntil = Time.time + 4;
                    voice.Stop(); game.Player.Stomp();
                    game.Sfx("Squeak", transform.position, 0.65f);
                    game.Message("RICOSEU APROBAT. Ai 4 secunde!", 2);
                }
                else if (playerPosition.y < 1.45f) game.Lose(characterName);
            }
        }
    }
}
