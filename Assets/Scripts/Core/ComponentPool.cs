using System;
using System.Collections.Generic;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Minimal allocation-free (after warm-up) pool for components whose GameObjects are toggled active/inactive.
    /// </summary>
    public sealed class ComponentPool<T> where T : Component
    {
        readonly Func<T> factory;
        readonly Stack<T> free = new Stack<T>();
        readonly List<T> active = new List<T>();

        public ComponentPool(Func<T> factory)
        {
            this.factory = factory;
        }

        public IReadOnlyList<T> Active => active;
        public int CountInactive => free.Count;

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T item = factory();
                item.gameObject.SetActive(false);
                free.Push(item);
            }
        }

        public T Get()
        {
            T item = free.Count > 0 ? free.Pop() : factory();
            item.gameObject.SetActive(true);
            active.Add(item);
            return item;
        }

        public bool Release(T item)
        {
            if (item == null || !active.Remove(item)) return false;
            item.gameObject.SetActive(false);
            free.Push(item);
            return true;
        }

        public void ReleaseAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                T item = active[i];
                if (item == null) continue;
                item.gameObject.SetActive(false);
                free.Push(item);
            }
            active.Clear();
        }
    }
}
