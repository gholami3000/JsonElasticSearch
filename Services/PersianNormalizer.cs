namespace JsonElasticSearch.Services;

public interface IPersianNormalizer
{
    string Normalize(string text);
}

public class PersianNormalizer : IPersianNormalizer
{
    public string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // Replace Arabic Yeh with Persian Yeh
        text = text.Replace('ي', 'ی');
        
        // Replace Arabic Kaf with Persian Kaf
        text = text.Replace('ك', 'ک');

        // Normalize whitespace: Replace all whitespace characters with a single space
        // and trim leading/trailing spaces.
        // We use a regex-like approach or simple loop for efficiency.
        
        return NormalizeWhitespace(text);
    }

    private string NormalizeWhitespace(string text)
    {
        var result = new System.Text.StringBuilder(text.Length);
        bool lastWasWhitespace = false;

        // Trim the string first to avoid leading/trailing whitespace issues
        string trimmed = text.Trim();

        foreach (char c in trimmed)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasWhitespace)
                {
                    result.Append(' ');
                    lastWasWhitespace = true;
                }
            }
            else
            {
                result.Append(c);
                lastWasWhitespace = false;
            }
        }

        return result.ToString();
    }
}
