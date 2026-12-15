using System.Text.Json;

namespace Daily.Application;

public static class JsonValues
{
    public static bool IsUnsignedInteger(JsonElement element) =>
        element.ValueKind == JsonValueKind.Number && DigitsOnly(element.GetRawText());

    public static string UnsignedInteger(JsonElement element) => element.GetRawText();

    public static bool DigitsOnly(string raw)
    {
        if (raw.Length == 0)
        {
            return false;
        }

        foreach (var ch in raw)
        {
            if (ch is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }
}
