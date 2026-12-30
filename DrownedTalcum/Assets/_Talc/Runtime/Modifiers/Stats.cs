using System;
using System.Collections.Generic;

namespace DrownedTalcum
{
    public enum StatId
    {
        Damage = 0,
        FireRate = 1,
        MagazineSize = 2,
        ReloadTime = 3,
        Spread = 4,
        Recoil = 5,
        Range = 6,
        MoveSpeed = 100,
        JumpHeight = 101
    }

    public enum StatOp { Add = 0, Multiply = 1 }

    [Serializable]
    public struct StatChange
    {
        public StatId stat;
        public StatOp op;
        public float value;

        public StatChange(StatId stat, StatOp op, float value)
        {
            this.stat = stat;
            this.op = op;
            this.value = value;
        }
    }

    /// <summary>
    /// Единственное место, где считаются модификаторы.
    /// Порядок: сначала все сложения, потом все умножения. Порядок подбора предметов не влияет на итог.
    /// </summary>
    public static class StatMath
    {
        public static float Evaluate(float baseValue, StatId stat,
            IReadOnlyList<StatChange> first, IReadOnlyList<StatChange> second = null)
        {
            float add = 0f;
            float multiply = 1f;
            Collect(stat, first, ref add, ref multiply);
            Collect(stat, second, ref add, ref multiply);
            return Math.Max(0f, (baseValue + add) * multiply);
        }

        private static void Collect(StatId stat, IReadOnlyList<StatChange> changes, ref float add, ref float multiply)
        {
            if (changes == null) return;
            for (int i = 0; i < changes.Count; i++)
            {
                if (changes[i].stat != stat) continue;
                if (changes[i].op == StatOp.Add) add += changes[i].value;
                else multiply *= changes[i].value;
            }
        }
    }
}
