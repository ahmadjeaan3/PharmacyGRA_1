using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Auth;

public sealed class ForgotPasswordResponse
{
    public string Message { get; init; } =
        "إذا كان البريد مرتبطًا بحساب نشط فستصل تعليمات استعادة كلمة المرور.";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DevelopmentToken { get; init; }
}
