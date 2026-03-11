namespace ParcelTrackingAPI.Application.Services;

public static class TrackingNumberGenerator
{
    private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string Generate(Func<string, bool>? existsCheck = null)
    {
        string number;
        do
        {
            var chars = new char[12];
            for (var i = 0; i < chars.Length; i++)
                chars[i] = Chars[Random.Shared.Next(Chars.Length)];
            number = "PKT" + new string(chars);
        } while (existsCheck != null && existsCheck(number));

        return number;
    }
}
