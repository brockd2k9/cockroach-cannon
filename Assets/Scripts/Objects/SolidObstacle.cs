using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Walls and crates: purely physical. They never end the run; the bounce comes from the physics
    /// materials. A hit is still reported so it shows up in the stats.
    /// </summary>
    public sealed class SolidObstacle : ObjectInteraction
    {
        Rigidbody2D body;
        BoxCollider2D box;
        Vector2 spawnPosition;
        float width = 1f;

        public static SolidObstacle CreateWoodBox(Transform parent)
        {
            var go = new GameObject("WoodBox");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<SolidObstacle>();
            o.displayName = "THUD";
            o.singleUse = true;
            o.width = 1f;
            ObjectVisuals.Sprite(go.transform, "Crate", ProceduralArt.WoodBox, new Vector2(0f, 0.5f), ObjectVisuals.ObjectOrder);
            o.box = go.AddComponent<BoxCollider2D>();
            o.box.size = new Vector2(1f, 1f);
            o.box.offset = new Vector2(0f, 0.5f);
            o.box.sharedMaterial = PhysicsSetup.Box;
            o.body = go.AddComponent<Rigidbody2D>();
            o.body.mass = 1.5f;
            o.body.interpolation = RigidbodyInterpolation2D.Interpolate;
            return o;
        }

        public static SolidObstacle CreateBrickWall(Transform parent)
        {
            var go = new GameObject("BrickWall");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<SolidObstacle>();
            o.displayName = "BONK";
            o.singleUse = true;
            o.width = 0.8f;
            ObjectVisuals.Sprite(go.transform, "Wall", ProceduralArt.BrickWall, Vector2.zero, ObjectVisuals.ObjectOrder);
            o.box = go.AddComponent<BoxCollider2D>();
            o.box.size = new Vector2(0.8f, 3f);
            o.box.offset = new Vector2(0f, 1.5f);
            o.box.sharedMaterial = PhysicsSetup.Wall;
            return o;
        }

        public override float Width => width;
        public bool IsDynamic => body != null;

        public void Place(Vector2 bottomCenter)
        {
            spawnPosition = bottomCenter;
            transform.SetPositionAndRotation(bottomCenter, Quaternion.identity);
            if (body != null)
            {
                body.position = bottomCenter;
                body.rotation = 0f;
            }
        }

        public override void ResetObject()
        {
            base.ResetObject();
            if (body != null)
            {
                body.SetVelocity(Vector2.zero);
                body.angularVelocity = 0f;
                body.position = spawnPosition;
                body.rotation = 0f;
                transform.SetPositionAndRotation(spawnPosition, Quaternion.identity);
            }
        }

        protected override bool Interact(CockroachController roach, Collision2D collision)
        {
            return true; // physics does the rebound; we only count the hit
        }
    }
}
