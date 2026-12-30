using System;
using System.Collections.Generic;
using UnityEngine;

namespace DrownedTalcum
{
    /// <summary>Активные модификаторы. Один стек висит на игроке, второй на оружии.</summary>
    public class ModifierStack : MonoBehaviour
    {
        public class Entry
        {
            public ModifierData data;
            public float timeLeft;
            public bool Timed => data.duration > 0f;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<StatChange> changes = new List<StatChange>();

        public event Action Changed;

        public IReadOnlyList<Entry> Entries => entries;
        public IReadOnlyList<StatChange> Changes => changes;

        public bool Has(ModifierData data) => Find(data) >= 0;

        /// <summary>Повторное применение не складывается, а обновляет таймер.</summary>
        public void Apply(ModifierData data)
        {
            if (data == null) return;
            int index = Find(data);
            if (index >= 0) entries[index].timeLeft = data.duration;
            else entries.Add(new Entry { data = data, timeLeft = data.duration });
            Rebuild();
        }

        public void Remove(ModifierData data)
        {
            int index = Find(data);
            if (index < 0) return;
            entries.RemoveAt(index);
            Rebuild();
        }

        public void Clear()
        {
            if (entries.Count == 0) return;
            entries.Clear();
            Rebuild();
        }

        private void Update()
        {
            bool expired = false;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!entries[i].Timed) continue;
                entries[i].timeLeft -= Time.deltaTime;
                if (entries[i].timeLeft > 0f) continue;
                entries.RemoveAt(i);
                expired = true;
            }
            if (expired) Rebuild();
        }

        private int Find(ModifierData data)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].data == data) return i;
            return -1;
        }

        private void Rebuild()
        {
            changes.Clear();
            foreach (Entry entry in entries) changes.AddRange(entry.data.changes);
            Changed?.Invoke();
        }
    }
}
