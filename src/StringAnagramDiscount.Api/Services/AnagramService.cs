namespace StringAnagramDiscount.Api.Services;

public interface IAnagramService
{
    bool IsAnagram(string first, string second);
    IReadOnlyList<int> CheckPairs(IReadOnlyList<string> firstWords, IReadOnlyList<string> secondWords);
}

public sealed class AnagramService : IAnagramService
{
    public bool IsAnagram(string first, string second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        string a = first.ToLowerInvariant();
        string b = second.ToLowerInvariant();

        if (a.Length != b.Length)
            return false; 

        var freq = new Dictionary<char, int>();
        foreach (char c in a)
            freq[c] = freq.GetValueOrDefault(c) + 1;
        foreach (char c in b)
        {
            if (!freq.TryGetValue(c, out int remaining) || remaining == 0)
                return false;
            freq[c] = remaining - 1;
        }
        return true; // semua frekuensi habis & panjang sama ⇒ sama
    }

    public IReadOnlyList<int> CheckPairs(IReadOnlyList<string> firstWords, IReadOnlyList<string> secondWords)
    {
        ArgumentNullException.ThrowIfNull(firstWords);
        ArgumentNullException.ThrowIfNull(secondWords);

        if (firstWords.Count != secondWords.Count)
            throw new ArgumentException(
                $"Jumlah firstWords ({firstWords.Count}) harus sama dengan secondWords ({secondWords.Count}).", 
                nameof(secondWords));

        var results = new List<int>(firstWords.Count);
        for (int i = 0; i < firstWords.Count; i++)
        {
            if (firstWords[i] is null || secondWords[i] is null)
                throw new ArgumentException($"Kata pada pasangan ke-{i + 1} tidak boleh null.");
            results.Add(IsAnagram(firstWords[i], secondWords[i]) ? 1 : 0); 
        }
        return results;
    }
}
