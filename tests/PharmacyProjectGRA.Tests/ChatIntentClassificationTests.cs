using System.Reflection;
using PharmacyProjectGRA.Application.DTOs.Chat;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Enums;
using PharmacyProjectGRA.Infrastructure.Services;

namespace PharmacyProjectGRA.Tests;

public sealed class ChatIntentClassificationTests
{
    [Theory]
    [InlineData("ما تأثير شرب الدواء اكتر من العدد الموصوف من قبل الدكتور")]
    [InlineData("ما عم احكي عن ابحث عن دوا بدي استشارة طبية")]
    [InlineData("ما أضرار زيادة جرعة الدواء؟")]
    [InlineData("ما مادته الفعالة؟")]
    [InlineData("هل له بديل؟")]
    public void Medical_questions_are_not_misclassified_as_inventory_search(string message) =>
        Assert.Equal(ChatIntentTypes.Unknown, DetectIntent(message));

    [Theory]
    [InlineData("ابحث عن دوا بانادول")]
    [InlineData("وين موجود بانادول")]
    [InlineData("Panadol 500")]
    public void Explicit_inventory_queries_remain_medicine_search(string message) =>
        Assert.Equal(ChatIntentTypes.MedicineSearch, DetectIntent(message));

    [Theory]
    [InlineData("ما مادته الفعالة؟")]
    [InlineData("هل له بديل؟")]
    [InlineData("ما عياره؟")]
    public void Medicine_followups_keep_the_last_explicit_user_medicine(string message)
    {
        var messages = new List<ChatMessage>
        {
            new()
            {
                SenderType = ChatSenderType.User,
                Content = "احكيلي عن Panadol 500.",
                SentAtUtc = DateTime.UtcNow.AddMinutes(-3)
            },
            new()
            {
                SenderType = ChatSenderType.System,
                Content = "• الاسم التجاري: Panatol 500 • المادة الفعالة: paracetamol 500mg",
                SentAtUtc = DateTime.UtcNow.AddMinutes(-2)
            },
            new()
            {
                SenderType = ChatSenderType.System,
                Content = "• الاسم التجاري: Activent • المادة الفعالة: ipratropium",
                SentAtUtc = DateTime.UtcNow.AddMinutes(-1)
            }
        };

        var rewritten = ResolveFollowUp(message, messages);

        Assert.Contains("Panatol 500", rewritten, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Activent", rewritten, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(message, rewritten, StringComparison.Ordinal);
    }

    private static string DetectIntent(string message)
    {
        var method = typeof(ChatBotService).GetMethod(
            "DetectIntent",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Chat intent detector was not found.");

        return (string)(method.Invoke(
            null,
            [message, new SendChatMessageRequest { Message = message }])
            ?? ChatIntentTypes.Unknown);
    }

    private static string ResolveFollowUp(
        string message,
        IEnumerable<ChatMessage> messages)
    {
        var method = typeof(ChatBotService).GetMethod(
            "ResolveFollowUpMessage",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Chat follow-up resolver was not found.");

        return (string)(method.Invoke(null, [message, messages]) ?? message);
    }
}
