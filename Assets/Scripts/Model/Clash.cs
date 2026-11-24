namespace Cardian
{
    public enum ClashState { Running, Success, Failed }

    /// <summary>패링 경합: WASD 나열을 제한 시간 안에 순서대로. 틀리거나 시간이 다 되면 실패.</summary>
    public sealed class Clash
    {
        public static readonly char[] KeySet = { 'W', 'A', 'S', 'D' };

        public readonly char[] Keys;
        public readonly float TimeLimit;
        public int Index { get; private set; }
        public float TimeLeft { get; private set; }
        public ClashState State { get; private set; } = ClashState.Running;

        public Clash(Rng rng, float timeLimit = Stats.ClashTime)
        {
            int n = rng.Range(Stats.ClashMinKeys, Stats.ClashMaxKeys + 1);
            Keys = new char[n];
            for (int i = 0; i < n; i++) Keys[i] = KeySet[rng.Range(0, KeySet.Length)];
            TimeLimit = TimeLeft = timeLimit;
        }

        public Clash(char[] keys, float timeLimit)
        {
            Keys = keys;
            TimeLimit = TimeLeft = timeLimit;
        }

        /// <summary>맞으면 true. 틀리면 즉시 실패.</summary>
        public bool Press(char key)
        {
            if (State != ClashState.Running) return false;
            key = char.ToUpperInvariant(key);
            if (key == Keys[Index])
            {
                Index++;
                if (Index >= Keys.Length) State = ClashState.Success;
                return true;
            }
            State = ClashState.Failed;
            return false;
        }

        public void Tick(float dt)
        {
            if (State != ClashState.Running) return;
            TimeLeft -= dt;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                State = ClashState.Failed;
            }
        }
    }
}
