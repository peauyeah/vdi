namespace StringAnagramDiscount.Api.Services;

public interface ISplitStringService
{
    string Transform(string input);
}

public sealed class SplitStringService : ISplitStringService
{
    public string Transform(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Length <= 1)
            return input; 

        int mid = input.Length / 2; 

        string left = Reverse(input.AsSpan(0, mid));
        string result = input.Length % 2 == 0
            ? left + Reverse(input.AsSpan(mid))                                  
            : left + input[mid] + Reverse(input.AsSpan(mid + 1));                

        return result;
    }

    private static string Reverse(ReadOnlySpan<char> chars)
    {
        char[] buffer = new char[chars.Length];
        for (int i = 0; i < chars.Length; i++)
            buffer[i] = chars[chars.Length - 1 - i];
        return new string(buffer);
    }
}
