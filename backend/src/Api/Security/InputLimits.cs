namespace Api.Security;

public static class InputLimits
{
    public const int MaxBody = 64 * 1024;

    public static bool Text(string? value, int max, bool required = false) =>
        (!required || !string.IsNullOrWhiteSpace(value)) &&
        (value is null || (value.Length <= max && !value.Contains('\0')));

    public static bool Note(string? value) => Text(value, 4000);
    public static bool Username(string? value) => Text(value, 254, required: true);
    public static bool Password(string? value) => Text(value, 1024);
    public static IResult Invalid() => Results.BadRequest(new { message = "Dữ liệu bị thiếu, quá dài hoặc chứa ký tự không hợp lệ." });
}
