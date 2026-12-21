using System.Collections.Generic;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Builds the suburban world around the camera and streams interactive objects in fixed-length chunks.
    /// - Ground: one wide static collider that hops forward with the camera (no seams for the
    ///   cockroach to catch on) plus tiled grass/dirt sprites.
    /// - Scenery: recycled parallax layers (clouds, houses, trees, fences, bushes).
    /// - Objects: chunk-by-chunk random placement from pooled objects; chunks behind the camera are recycled.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class WorldGenerator : MonoBehaviour
    {
        sealed class Chunk
        {
            public float startX;
            public readonly List<ObjectInteraction> objects = new List<ObjectInteraction>();
        }

        public const float GroundY = 0f;
        const float GroundColliderWidth = 600f;
        const float GroundHop = 100f;
        const float TileWidth = 2f;

        static Collider2D groundCollider;

        public static bool IsGround(Collider2D c) => c != null && c == groundCollider;

        public ObjectFactory Factory { get; private set; }
        public int ActiveObjectCount
        {
            get
            {
                int n = manual.Count;
                for (int i = 0; i < chunks.Count; i++) n += chunks[i].objects.Count;
                return n;
            }
        }

        GameConfig cfg;
        Camera cam;
        Transform groundBody;
        SpriteRenderer grass, dirt;
        ParallaxLayer[] layers;
        Transform sun;
        readonly List<Chunk> chunks = new List<Chunk>();
        readonly Stack<Chunk> freeChunks = new Stack<Chunk>();
        readonly List<ObjectInteraction> manual = new List<ObjectInteraction>();
        float nextChunkX;
        System.Random rng;

        public void Init(GameConfig config, Camera camera)
        {
            cfg = config;
            cam = camera;
            Factory = new ObjectFactory(transform);
            BuildGround();
            BuildScenery();
        }

        void BuildGround()
        {
            var g = new GameObject("Ground");
            g.transform.SetParent(transform, false);
            groundBody = g.transform;
            var box = g.AddComponent<BoxCollider2D>();
            box.size = new Vector2(GroundColliderWidth, 20f);
            box.offset = new Vector2(0f, GroundY - 10f);
            box.sharedMaterial = PhysicsSetup.Ground;
            groundCollider = box;

            grass = MakeTiled("Grass", ProceduralArt.GroundGrass, GroundY + 0.08f, 44f / 64f, 5);
            dirt = MakeTiled("Dirt", ProceduralArt.GroundDirt, GroundY - 0.55f, 40f, 4);
        }

        SpriteRenderer MakeTiled(string name, Sprite sprite, float topY, float height, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, topY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(140f, height);
            sr.sortingOrder = order;
            return sr;
        }

        void BuildScenery()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            var sunSr = sunGo.AddComponent<SpriteRenderer>();
            sunSr.sprite = ProceduralArt.Sun;
            sunSr.sortingOrder = -120;
            sun = sunGo.transform;

            layers = new[]
            {
                MakeLayer("Clouds", 0.85f, new[] { ProceduralArt.Cloud(0), ProceduralArt.Cloud(1), ProceduralArt.Cloud(2) },
                    7, -110, 4f, 12f, 9.5f, 2f, 0.7f, 1.3f, Color.white),
                MakeLayer("Houses", 0.55f, new[] { ProceduralArt.House(0), ProceduralArt.House(1), ProceduralArt.House(2), ProceduralArt.House(3) },
                    10, -80, 1.5f, 6f, -0.3f, 0f, 0.85f, 1.05f, new Color(0.9f, 0.93f, 1f)),
                MakeLayer("Trees", 0.3f, new[] { ProceduralArt.Tree(0), ProceduralArt.Tree(1), ProceduralArt.Tree(2) },
                    12, -60, 2f, 9f, -0.2f, 0f, 0.75f, 1.1f, Color.white),
                MakeLayer("Fences", 0f, new[] { ProceduralArt.Fence, ProceduralArt.Fence, ProceduralArt.Bush },
                    16, -20, 0f, 7f, -0.05f, 0f, 0.8f, 1f, Color.white),
            };
        }

        ParallaxLayer MakeLayer(string name, float parallax, Sprite[] sprites, int count, int order,
            float minGap, float maxGap, float y, float yJitter, float minScale, float maxScale, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var layer = go.AddComponent<ParallaxLayer>();
            layer.parallax = parallax;
            layer.minGap = minGap;
            layer.maxGap = maxGap;
            layer.baseY = y;
            layer.yJitter = yJitter;
            layer.minScale = minScale;
            layer.maxScale = maxScale;
            layer.Init(cam, sprites, count, order, name.GetHashCode(), tint);
            return layer;
        }

        /// <summary>Clears every object and regenerates from the cannon with a new layout.</summary>
        public void ResetWorld(int seed)
        {
            for (int i = chunks.Count - 1; i >= 0; i--) RecycleChunk(chunks[i]);
            chunks.Clear();
            for (int i = 0; i < manual.Count; i++) Factory.Despawn(manual[i]);
            manual.Clear();
            Factory.DespawnAll();
            rng = new System.Random(seed);
            nextChunkX = cfg.safeZone;
            groundBody.position = Vector3.zero;
            SnapGroundVisuals(true);
            foreach (var layer in layers) layer.ResetLayer();
        }

        /// <summary>Manually place an object (tests, debugging, hand-made layouts).</summary>
        public ObjectInteraction SpawnObject(ObjectKind kind, Vector2 groundPosition)
        {
            ObjectInteraction o = Factory.Spawn(kind, groundPosition);
            manual.Add(o);
            return o;
        }

        void Update()
        {
            if (cam == null || rng == null) return;
            float camX = cam.transform.position.x;
            float halfW = cam.orthographicSize * cam.aspect;

            if (cfg.spawnRandomObstacles)
            {
                while (nextChunkX < camX + halfW + cfg.spawnAhead) SpawnChunk();
            }
            else
            {
                nextChunkX = Mathf.Max(nextChunkX, camX + halfW + cfg.spawnAhead);
            }

            float despawnLine = camX - halfW - cfg.despawnBehind;
            for (int i = chunks.Count - 1; i >= 0; i--)
            {
                if (chunks[i].startX + cfg.chunkLength < despawnLine)
                {
                    RecycleChunk(chunks[i]);
                    chunks.RemoveAt(i);
                }
            }
        }

        void FixedUpdate()
        {
            if (cam == null) return;
            float camX = cam.transform.position.x;
            if (Mathf.Abs(camX - groundBody.position.x) > GroundHop)
                groundBody.position = new Vector3(Mathf.Round(camX / GroundHop) * GroundHop, 0f, 0f);
        }

        void LateUpdate()
        {
            SnapGroundVisuals(false);
            if (cam != null)
            {
                float half = cam.orthographicSize;
                Vector3 c = cam.transform.position;
                sun.position = new Vector3(c.x + half * cam.aspect * 0.62f, c.y + half * 0.62f, 0f);
            }
        }

        void SnapGroundVisuals(bool force)
        {
            if (cam == null) return;
            float x = Mathf.Round(cam.transform.position.x / TileWidth) * TileWidth;
            float halfVisible = cam.orthographicSize * cam.aspect + 10f;
            float width = Mathf.Max(140f, halfVisible * 2f);
            if (force || Mathf.Abs(grass.size.x - width) > 1f)
            {
                width = Mathf.Ceil(width / TileWidth) * TileWidth;
                grass.size = new Vector2(width, grass.size.y);
                dirt.size = new Vector2(width, dirt.size.y);
            }
            grass.transform.position = new Vector3(x, grass.transform.position.y, 0f);
            dirt.transform.position = new Vector3(x, dirt.transform.position.y, 0f);
        }

        float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void SpawnChunk()
        {
            Chunk chunk = freeChunks.Count > 0 ? freeChunks.Pop() : new Chunk();
            chunk.startX = nextChunkX;
            chunk.objects.Clear();
            nextChunkX += cfg.chunkLength;

            int count = rng.Next(cfg.minObjectsPerChunk, cfg.maxObjectsPerChunk + 1);
            float slot = cfg.chunkLength / Mathf.Max(1, count);
            float distance = chunk.startX;
            for (int i = 0; i < count; i++)
            {
                // one object per slot keeps them spread out and never overlapping
                float x = chunk.startX + slot * i + Range(cfg.minObjectGap * 0.5f, Mathf.Max(cfg.minObjectGap * 0.5f, slot - cfg.minObjectGap * 0.5f));
                ObjectKind kind = PickKind(distance);
                SpawnKind(chunk, kind, x);
            }
            chunks.Add(chunk);
        }

        void SpawnKind(Chunk chunk, ObjectKind kind, float x)
        {
            var pos = new Vector2(x, GroundY);
            if (kind == ObjectKind.WoodBox)
            {
                int stack = rng.Next(1, 4);
                for (int s = 0; s < stack; s++)
                    chunk.objects.Add(Factory.Spawn(ObjectKind.WoodBox, pos + new Vector2(0f, s * 1.0f)));
                // the occasional TNT crate on top of a box pile
                if (rng.NextDouble() < 0.3) chunk.objects.Add(Factory.Spawn(ObjectKind.Tnt, pos + new Vector2(0f, stack * 1.0f)));
                return;
            }
            chunk.objects.Add(Factory.Spawn(kind, pos));
        }

        ObjectKind PickKind(float distance)
        {
            float spikes = distance < 45f ? 0f : cfg.spikesWeight + cfg.spikesWeightPer100m * (distance / 100f);
            float total = cfg.tntWeight + cfg.trampolineWeight + spikes + cfg.gloveWeight + cfg.fanWeight + cfg.woodBoxWeight + cfg.brickWallWeight;
            float r = Range(0f, total);
            if ((r -= cfg.tntWeight) < 0f) return ObjectKind.Tnt;
            if ((r -= cfg.trampolineWeight) < 0f) return ObjectKind.Trampoline;
            if ((r -= spikes) < 0f) return ObjectKind.Spikes;
            if ((r -= cfg.gloveWeight) < 0f) return ObjectKind.BoxingGlove;
            if ((r -= cfg.fanWeight) < 0f) return ObjectKind.IndustrialFan;
            if ((r -= cfg.woodBoxWeight) < 0f) return ObjectKind.WoodBox;
            return ObjectKind.BrickWall;
        }

        void RecycleChunk(Chunk chunk)
        {
            for (int i = 0; i < chunk.objects.Count; i++) Factory.Despawn(chunk.objects[i]);
            chunk.objects.Clear();
            freeChunks.Push(chunk);
        }
    }
}
