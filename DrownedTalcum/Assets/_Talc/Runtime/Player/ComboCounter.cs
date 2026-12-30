namespace DrownedTalcum
{
    /// <summary>
    /// Счётчик комбо из Punch System (COMBO system, ComboLimit).
    /// 0 -> удар 1, ждём 1.5 с -> удар 2, ждём 0.8 с -> удар 3, пауза 1 с -> 0.
    /// Не успел продолжить: сброс. После третьего удара новый начать нельзя, пока не пройдёт пауза.
    /// </summary>
    public class ComboCounter
    {
        public static readonly float[] Windows = { 1.5f, 0.8f, 1f };

        private float resetAt;

        /// <summary>Сколько ударов серии уже сделано.</summary>
        public int Count { get; private set; }

        /// <summary>Номер удара 0..2 или -1, если бить нельзя.</summary>
        public int TryStrike(float now)
        {
            if (now >= resetAt) Count = 0;
            if (Count >= Windows.Length) return -1;
            int strike = Count;
            Count++;
            resetAt = now + Windows[strike];
            return strike;
        }
    }
}
