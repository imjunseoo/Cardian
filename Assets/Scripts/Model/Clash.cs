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
        /// <summary>무리(돌 하나 = 키 3개). null = 보통 경합(하나라도 틀리면 끝).</summary>
        public readonly int[] GroupStart;
        /// <summary>무리마다 성공했는가(끝난 뒤). 무리 경합에서 틀리면 그 무리만 실패하고 다음 무리로 넘어간다.</summary>
        public readonly bool[] GroupOk;
        public int GroupCount => GroupStart?.Length ?? 1;
        public int GroupOf(int keyIndex)
        {
            if (GroupStart == null) return 0;
            int g = 0;
            for (int i = 0; i < GroupStart.Length; i++) if (keyIndex >= GroupStart[i]) g = i;
            return g;
        }
        int GroupEnd(int g) => GroupStart == null ? Keys.Length : (g + 1 < GroupStart.Length ? GroupStart[g + 1] : Keys.Length);
        /// <summary>바로 전 입력이 틀려 무리가 끊겼는가(연출용, 다음 Press에서 지워짐).</summary>
        public bool LastMiss { get; private set; }

        /// <summary>돌 n개 묶음: 무리마다 키 keysPer개, 시간은 합.</summary>
        public static Clash Stones(Rng rng, int stones, int keysPer, float timeLimit)
        {
            var keys = new char[stones * keysPer];
            for (int i = 0; i < keys.Length; i++) keys[i] = KeySet[rng.Range(0, KeySet.Length)];
            var starts = new int[stones];
            for (int i = 0; i < stones; i++) starts[i] = i * keysPer;
            return new Clash(keys, timeLimit, starts);
        }

        Clash(char[] keys, float timeLimit, int[] groupStart)
        {
            Keys = keys; TimeLimit = TimeLeft = timeLimit;
            GroupStart = groupStart; GroupOk = new bool[groupStart.Length];
        }

        public Clash(Rng rng, float timeLimit = Stats.ClashTime, int keys = 0)
        {
            int n = keys > 0 ? keys : rng.Range(Stats.ClashMinKeys, Stats.ClashMaxKeys + 1);
            Keys = new char[n];
            for (int i = 0; i < n; i++) Keys[i] = KeySet[rng.Range(0, KeySet.Length)];
            TimeLimit = TimeLeft = timeLimit;
            GroupOk = new bool[1];
        }

        public Clash(char[] keys, float timeLimit)
        {
            Keys = keys;
            TimeLimit = TimeLeft = timeLimit;
            GroupOk = new bool[1];
        }

        /// <summary>맞으면 true. 틀리면 즉시 실패.</summary>
        public bool Press(char key)
        {
            if (State != ClashState.Running) return false;
            key = char.ToUpperInvariant(key);
            LastMiss = false;
            int g = GroupOf(Index);
            if (key == Keys[Index])
            {
                Index++;
                if (Index == GroupEnd(g)) GroupOk[g] = true;
                if (Index >= Keys.Length) Finish();
                return true;
            }
            if (GroupStart == null) { State = ClashState.Failed; return false; }
            // 무리 경합: 이 돌만 놓치고 다음 돌로(06 6절 확정)
            GroupOk[g] = false;
            LastMiss = true;
            Index = GroupEnd(g);
            if (Index >= Keys.Length) Finish();
            return false;
        }

        public void Tick(float dt)
        {
            if (State != ClashState.Running) return;
            TimeLeft -= dt;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Index = Keys.Length; // 남은 무리는 모두 실패
                Finish();
            }
        }

        void Finish()
        {
            bool all = true, any = false;
            foreach (var ok in GroupOk) { all &= ok; any |= ok; }
            State = all ? ClashState.Success : ClashState.Failed;
            AnyOk = any;
        }

        /// <summary>완벽 패링: 보통 경합(돌 묶음 아님)을 시간의 반 이상 남기고 성공.</summary>
        public bool Perfect => State == ClashState.Success && GroupStart == null && TimeLeft >= TimeLimit * Stats.PerfectLeft;

        /// <summary>무리 가운데 하나라도 성공했는가(보통 경합에선 Success와 같다).</summary>
        public bool AnyOk { get; private set; }
    }
}
