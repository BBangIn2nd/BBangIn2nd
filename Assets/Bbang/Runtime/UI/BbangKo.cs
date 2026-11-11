namespace Bbang.UI {
    /// <summary>한국어 조사 붙이기: 받침 유무에 따라 이/가, 을/를, 은/는, 와/과를 고릅니다.</summary>
    public static class BbangKo {
        public static bool HasBatchim(string word) {
            if (string.IsNullOrEmpty(word)) return false;
            char last = word[word.Length - 1];
            if (last < 0xAC00 || last > 0xD7A3) return false;
            return (last - 0xAC00) % 28 != 0;
        }

        public static string Josa(string word, string withBatchim, string withoutBatchim) =>
            (word ?? "") + (HasBatchim(word) ? withBatchim : withoutBatchim);

        /// <summary>조사만 돌려줍니다(「이름」처럼 낱말 뒤에 괄호가 붙을 때).</summary>
        public static string Particle(string word, string withBatchim, string withoutBatchim) =>
            HasBatchim(word) ? withBatchim : withoutBatchim;

        public static string IGa(string word) => Josa(word, "이", "가");
        public static string EulReul(string word) => Josa(word, "을", "를");
        public static string EunNeun(string word) => Josa(word, "은", "는");
    }
}
