using System;
using System.Collections.Generic;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Creates and pools interactive objects. Adding a new object type = add an <see cref="ObjectKind"/>,
    /// a Create method on the new ObjectInteraction subclass, and one line in the constructor here.
    /// </summary>
    public sealed class ObjectFactory
    {
        readonly Transform root;
        readonly Dictionary<ObjectKind, ComponentPool<ObjectInteraction>> pools = new Dictionary<ObjectKind, ComponentPool<ObjectInteraction>>();

        public ObjectFactory(Transform parent)
        {
            root = new GameObject("Objects").transform;
            root.SetParent(parent, false);
            Register(ObjectKind.Tnt, () => TNTExplosion.Create(root), 4);
            Register(ObjectKind.Trampoline, () => Trampoline.Create(root), 3);
            Register(ObjectKind.Spikes, () => SpikeHazard.Create(root), 3);
            Register(ObjectKind.BoxingGlove, () => BoxingGlove.Create(root), 2);
            Register(ObjectKind.IndustrialFan, () => IndustrialFan.Create(root), 2);
            Register(ObjectKind.WoodBox, () => SolidObstacle.CreateWoodBox(root), 6);
            Register(ObjectKind.BrickWall, () => SolidObstacle.CreateBrickWall(root), 2);
        }

        void Register(ObjectKind kind, Func<ObjectInteraction> create, int prewarm)
        {
            var pool = new ComponentPool<ObjectInteraction>(() =>
            {
                ObjectInteraction o = create();
                o.Kind = kind;
                return o;
            });
            pool.Prewarm(prewarm);
            pools[kind] = pool;
        }

        /// <summary>Spawns an object standing on the ground at <paramref name="groundPosition"/> (bottom centre).</summary>
        public ObjectInteraction Spawn(ObjectKind kind, Vector2 groundPosition)
        {
            ObjectInteraction o = pools[kind].Get();
            switch (o)
            {
                case IndustrialFan fan:
                    fan.PlaceOnGround(groundPosition);
                    break;
                case SolidObstacle solid:
                    solid.Place(groundPosition);
                    break;
                default:
                    o.transform.SetPositionAndRotation(groundPosition, Quaternion.identity);
                    break;
            }
            o.ResetObject();
            return o;
        }

        public void Despawn(ObjectInteraction o)
        {
            if (o == null) return;
            pools[o.Kind].Release(o);
        }

        public void DespawnAll()
        {
            foreach (var pool in pools.Values) pool.ReleaseAll();
        }
    }
}
