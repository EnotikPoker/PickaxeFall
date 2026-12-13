using System.Collections.Generic;
using UnityEngine;

namespace PickaxeFall
{
    public class MiningEffects : MonoBehaviour
    {
        class Chip { public Transform transform; public SpriteRenderer renderer; public Vector2 velocity; public float life, spin; public bool tool; }
        readonly List<Chip> chips = new();
        GameSettings settings;
        bool silent;
        public bool Muted => settings.Volume < 0.001f;
        public int LastShatterPieces { get; private set; }
        public int ActiveToolFragments { get { int n = 0; foreach (var chip in chips) if (chip.tool && chip.life > 0) n++; return n; } }

        public void Initialize(GameSettings options, bool simulation = false)
        {
            settings = options; silent = simulation;
            if (silent) return;

            for (int i = 0; i < 320; i++)
            {
                var chip = new GameObject("Pooled chip"); chip.transform.SetParent(transform);
                var renderer = chip.AddComponent<SpriteRenderer>(); renderer.sprite = PixelArt.Square; renderer.sortingOrder = 15;
                chip.SetActive(false); chips.Add(new Chip { transform = chip.transform, renderer = renderer });
            }
        }

        public void ToggleSound()
        {
            settings.SetVolume(Muted ? 0.8f : 0); settings.Save();
        }

        public void Impact(Vector2 point, Color color, int count, bool reward = false, bool sound = true)
        {
            if (silent) return;
            if (settings.ReducedEffects) count = Mathf.Max(1, count / 2);
            int emitted = 0;
            foreach (var chip in chips)
            {
                if (chip.life > 0) continue;
                chip.life = Random.Range(0.22f, 0.55f);
                chip.tool = false; chip.spin = Random.Range(-180, 180);
                chip.transform.gameObject.SetActive(true); chip.transform.position = point;
                chip.transform.localScale = Vector3.one * Random.Range(0.055f, 0.13f);
                chip.renderer.color = color;
                chip.velocity = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(1, 3));
                if (++emitted >= count) break;
            }

        }

        public void Shatter(Sprite sprite, Transform tool, Vector2 velocity)
        {
            if (silent) return;
            LastShatterPieces = 0;
            Color32[] pixels = sprite.texture.GetPixels32();
            int width = sprite.texture.width, height = sprite.texture.height;
            int step = settings.ReducedEffects ? 3 : 2;
            for (int y = 0; y < height; y += step) for (int x = 0; x < width; x += step)
            {
                Color sum = Color.clear; int count = 0; Vector2 center = Vector2.zero;
                for (int dy = 0; dy < 2 && y + dy < height; dy++) for (int dx = 0; dx < 2 && x + dx < width; dx++)
                {
                    Color pixel = pixels[(y + dy) * width + x + dx];
                    if (pixel.a < 0.5f) continue;
                    sum += pixel; center += new Vector2(x + dx + 0.5f, y + dy + 0.5f); count++;
                }
                if (count == 0) continue;
                Chip piece = null;
                foreach (var chip in chips) if (chip.life <= 0) { piece = chip; break; }
                if (piece == null) break;
                Color color = sum / count; color.a = 1;
                Vector2 local = (center / count - sprite.pivot) / sprite.pixelsPerUnit;
                piece.transform.position = tool.TransformPoint(local);
                piece.transform.rotation = tool.rotation;
                piece.transform.localScale = Vector3.one * (2f / sprite.pixelsPerUnit * tool.lossyScale.x);
                piece.renderer.color = color; piece.life = Random.Range(0.8f, 1.1f);
                piece.velocity = velocity * 0.15f + Random.insideUnitCircle * 2.8f + Vector2.up * 1.6f;
                piece.spin = Random.Range(-420, 420); piece.tool = true;
                piece.transform.gameObject.SetActive(true); LastShatterPieces++;
            }
            GetComponentInParent<GameController>()?.Audio?.Play("shatter");
        }

        public void Clear()
        {
            foreach (var chip in chips) { chip.life = 0; chip.tool = false; chip.transform.gameObject.SetActive(false); }
            LastShatterPieces = 0;
        }

        public void Explosion(Vector2 point, float radius)
        {
            if(!silent) Haptics.Pulse(settings,true);
            GetComponentInParent<GameController>()?.Audio?.Play("explosion");
            Impact(point, new Color32(255, 192, 78, 255), 30, true);
            foreach (var chip in chips)
            {
                if (chip.life <= 0) continue;
                if (((Vector2)chip.transform.position - point).sqrMagnitude > 0.01f) continue;
                chip.velocity *= radius * 1.3f;
                chip.transform.localScale *= 1.6f;
            }
        }

        void Update()
        {
            foreach (var chip in chips)
            {
                if (chip.life <= 0) continue;
                chip.life -= Time.deltaTime;
                if (chip.life <= 0) { chip.transform.gameObject.SetActive(false); continue; }
                chip.velocity += Vector2.down * (8 * Time.deltaTime);
                chip.transform.position += (Vector3)(chip.velocity * Time.deltaTime);
                chip.transform.Rotate(0, 0, chip.spin * Time.deltaTime);
            }
        }

    }
}
