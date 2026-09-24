using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Chat;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Chat;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Enums;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public partial class ChatBotService(
    PharmacyDbContext context,
    IUserFeaturesService userFeaturesService,
    ISmartPharmacyBotClient smartPharmacyBotClient) : IChatBotService
{
    private const string DefaultSessionTitle = "محادثة جديدة";

    public async Task<IReadOnlyList<ChatSessionSummaryDto>> GetMySessionsAsync(Guid userId, int take = 20, CancellationToken cancellationToken = default)
    {
        var normalizedTake = take < 1 ? 20 : Math.Min(take, 50);
        var sessions = await context.ChatSessions
            .AsNoTracking()
            .Include(x => x.Messages)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.LastActivityAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return sessions
            .Select(MapSessionSummary)
            .ToList();
    }

    public async Task<ChatSessionDetailsDto> StartSessionAsync(Guid userId, StartChatSessionRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureUserExistsAsync(userId, cancellationToken);

        var now = DateTime.UtcNow;
        var session = new ChatSession
        {
            UserId = userId,
            Title = NormalizeTitle(request.Title) ?? DefaultSessionTitle,
            LastActivityAtUtc = now
        };

        var welcomeMessage = new ChatMessage
        {
            ChatSession = session,
            SenderType = ChatSenderType.System,
            Content = BuildWelcomeMessage(),
            SentAtUtc = now
        };

        session.Messages.Add(welcomeMessage);
        await context.ChatSessions.AddAsync(session, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return MapSessionDetails(session);
    }

    public async Task<ChatSessionDetailsDto> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetOwnedSessionAsync(userId, sessionId, true, cancellationToken);
        return MapSessionDetails(session);
    }

    public async Task<ChatBotReplyDto> SendMessageAsync(Guid userId, Guid sessionId, SendChatMessageRequest request, CancellationToken cancellationToken = default)
    {
        var session = await GetOwnedSessionForWriteAsync(userId, sessionId, cancellationToken);
        if (session.EndedAtUtc.HasValue)
        {
            throw new InvalidOperationException("This chat session has already ended. Start a new session to continue.");
        }

        var now = DateTime.UtcNow;
        var sanitizedMessage = SanitizeMessage(request.Message);
        var effectiveRequest = EnrichRequestWithLocation(request, sanitizedMessage);
        var userMessage = new ChatMessage
        {
            ChatSessionId = session.Id,
            SenderType = ChatSenderType.User,
            Content = sanitizedMessage,
            SentAtUtc = now,
            CreatedAtUtc = now
        };

        // The conversational assistant is Gemini-first. Platform operations remain
        // available through their dedicated screens/API endpoints, while every
        // normal chat question follows one consistent AI conversation path.
        var response = DetectIntent(sanitizedMessage, effectiveRequest) == ChatIntentTypes.EndSession
            ? BuildEndSessionResponse()
            : await BuildSmartPharmacyResponseAsync(
                session.Id,
                sanitizedMessage,
                cancellationToken);

        var botTimestamp = DateTime.UtcNow;
        var botMessage = new ChatMessage
        {
            ChatSessionId = session.Id,
            SenderType = ChatSenderType.System,
            Content = response.ReplyMessage,
            SentAtUtc = botTimestamp,
            CreatedAtUtc = botTimestamp
        };

        await context.ChatMessages.AddRangeAsync([userMessage, botMessage], cancellationToken);

        session.LastActivityAtUtc = botTimestamp;
        if (string.Equals(session.Title, DefaultSessionTitle, StringComparison.OrdinalIgnoreCase))
        {
            session.Title = BuildSessionTitle(sanitizedMessage, response.DetectedIntent);
        }

        if (response.ShouldEndSession)
        {
            session.EndedAtUtc = botTimestamp;
        }

        await context.SaveChangesAsync(cancellationToken);

        return new ChatBotReplyDto
        {
            SessionId = session.Id,
            DetectedIntent = response.DetectedIntent,
            ReplyMessage = response.ReplyMessage,
            RequiresLocation = response.RequiresLocation,
            SessionEnded = response.ShouldEndSession || session.EndedAtUtc.HasValue,
            NewMessages = [MapMessage(userMessage), MapMessage(botMessage)],
            NearbyPharmacies = response.NearbyPharmacies,
            MedicineResults = response.MedicineResults,
            HealthCard = response.HealthCard,
            LocationContext = response.LocationContext,
            SuggestedActions = response.SuggestedActions,
            AiEngine = response.AiEngine,
            AiRetrievalConfidence = response.AiRetrievalConfidence,
            RequiresPharmacist = response.RequiresPharmacist,
            AiSources = response.AiSources
        };
    }

    public async Task<ChatSessionDetailsDto> EndSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await GetOwnedSessionForWriteAsync(userId, sessionId, cancellationToken);
        if (!session.EndedAtUtc.HasValue)
        {
            var now = DateTime.UtcNow;
            session.EndedAtUtc = now;
            session.LastActivityAtUtc = now;

            await context.ChatMessages.AddAsync(new ChatMessage
            {
                ChatSessionId = session.Id,
                SenderType = ChatSenderType.System,
                Content = "تم إنهاء المحادثة. يمكنك بدء محادثة جديدة في أي وقت.",
                SentAtUtc = now,
                CreatedAtUtc = now
            }, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);
        }

        return await GetSessionAsync(userId, sessionId, cancellationToken);
    }

    private async Task<InternalBotResponse> BuildBotResponseAsync(
        Guid userId,
        Guid sessionId,
        string message,
        SendChatMessageRequest request,
        CancellationToken cancellationToken)
    {
        var intent = DetectIntent(message, request);

        if ((intent == ChatIntentTypes.LocationHelp || intent == ChatIntentTypes.Unknown) &&
            request.Latitude.HasValue &&
            request.Longitude.HasValue &&
            IsLocationOnlyMessage(message))
        {
            return await BuildLocationSavedResponseAsync(userId, request, cancellationToken);
        }

        return intent switch
        {
            ChatIntentTypes.HealthCard => await BuildHealthCardResponseAsync(userId, cancellationToken),
            ChatIntentTypes.EndSession => BuildEndSessionResponse(),
            ChatIntentTypes.NearestPharmacies => await BuildNearestPharmaciesResponseAsync(userId, message, request, cancellationToken),
            ChatIntentTypes.MedicineSearch => await BuildAiEnhancedMedicineSearchResponseAsync(userId, sessionId, message, request, cancellationToken),
            ChatIntentTypes.LocationHelp => request.Latitude.HasValue && request.Longitude.HasValue
                ? await BuildLocationSavedResponseAsync(userId, request, cancellationToken)
                : BuildLocationHelpResponse(),
            ChatIntentTypes.Greeting => BuildGreetingResponse(),
            _ => await BuildSmartPharmacyResponseAsync(sessionId, message, cancellationToken)
        };
    }

    private async Task<InternalBotResponse> BuildAiEnhancedMedicineSearchResponseAsync(
        Guid userId,
        Guid sessionId,
        string message,
        SendChatMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(BuildMedicineQueryFromChat(message)))
        {
            return await BuildMedicineSearchResponseAsync(userId, message, request, cancellationToken);
        }

        var platformResponseTask = BuildMedicineSearchResponseAsync(userId, message, request, cancellationToken);
        var aiResponseTask = smartPharmacyBotClient.AskAsync(message, sessionId.ToString("N"), cancellationToken);
        await Task.WhenAll(platformResponseTask, aiResponseTask);

        var platformResponse = await platformResponseTask;
        var aiResponse = await aiResponseTask;
        if (aiResponse is null || string.IsNullOrWhiteSpace(aiResponse.Answer))
        {
            return platformResponse;
        }

        var reply = platformResponse.MedicineResults.Count > 0
            ? $"{aiResponse.Answer.Trim()}{Environment.NewLine}{Environment.NewLine}{platformResponse.ReplyMessage}"
            : aiResponse.Answer.Trim();

        return AddAiDetails(platformResponse, reply, aiResponse);
    }

    private async Task<InternalBotResponse> BuildSmartPharmacyResponseAsync(
        Guid sessionId,
        string message,
        CancellationToken cancellationToken)
    {
        var aiResponse = await smartPharmacyBotClient.AskAsync(
            message,
            sessionId.ToString("N"),
            cancellationToken);

        if (aiResponse is null || string.IsNullOrWhiteSpace(aiResponse.Answer))
        {
            return BuildUnknownResponse(message);
        }

        return new InternalBotResponse
        {
            DetectedIntent = ChatIntentTypes.Unknown,
            ReplyMessage = aiResponse.Answer.Trim(),
            AiEngine = aiResponse.Engine,
            AiRetrievalConfidence = aiResponse.RetrievalConfidence,
            RequiresPharmacist = aiResponse.RequiresPharmacist,
            AiSources = aiResponse.Sources
        };
    }

    private static InternalBotResponse AddAiDetails(
        InternalBotResponse platformResponse,
        string replyMessage,
        SmartPharmacyBotResponseDto aiResponse) =>
        new()
        {
            DetectedIntent = platformResponse.DetectedIntent,
            ReplyMessage = replyMessage,
            RequiresLocation = platformResponse.RequiresLocation,
            ShouldEndSession = platformResponse.ShouldEndSession,
            NearbyPharmacies = platformResponse.NearbyPharmacies,
            MedicineResults = platformResponse.MedicineResults,
            HealthCard = platformResponse.HealthCard,
            LocationContext = platformResponse.LocationContext,
            SuggestedActions = platformResponse.SuggestedActions,
            AiEngine = aiResponse.Engine,
            AiRetrievalConfidence = aiResponse.RetrievalConfidence,
            RequiresPharmacist = aiResponse.RequiresPharmacist,
            AiSources = aiResponse.Sources
        };

    private async Task<InternalBotResponse> BuildNearestPharmaciesResponseAsync(
        Guid userId,
        string message,
        SendChatMessageRequest request,
        CancellationToken cancellationToken)
    {
        var take = ResolveTake(message, request.Take, 3);
        var nearbyRequest = new UserNearbyPharmaciesRequest
        {
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RadiusInMeters = ResolveRadiusInMeters(message, request.RadiusInMeters, 5000),
            Take = take,
            // Platform pharmacies carry verified inventory; paid Google Places
            // enrichment is intentionally disabled in the free-services mode.
            IncludeExternalFallback = false,
            ExternalTake = take,
            SortBy = ResolveSortBy(message, request.SortBy, SearchSortByOptions.Distance)
        };

        try
        {
            var locationContext = await userFeaturesService.GetLocationContextAsync(userId, nearbyRequest, cancellationToken);
            var nearbyPharmacies = locationContext.RegisteredNearbyPharmacies.Take(take).ToList();

            if (nearbyPharmacies.Count > 0)
            {
                var replyMessage = BuildNearestPharmaciesReply(nearbyPharmacies);
                if (locationContext.UsedExternalFallback && locationContext.ExternalNearbyPharmacies.Count > 0)
                {
                    replyMessage += $"{Environment.NewLine}وجدت أيضًا {locationContext.ExternalNearbyPharmacies.Count} مواقع إضافية من خرائط Google ضمن نفس النطاق.";
                }

                return new InternalBotResponse
                {
                    DetectedIntent = ChatIntentTypes.NearestPharmacies,
                    ReplyMessage = replyMessage,
                    NearbyPharmacies = nearbyPharmacies,
                    LocationContext = locationContext,
                    SuggestedActions = nearbyPharmacies
                        .Take(3)
                        .Select(x => new ChatBotActionDto
                        {
                            ActionType = "ViewPharmacyDetails",
                            Label = $"عرض {x.PharmacyName}",
                            Endpoint = $"/api/Users/me/pharmacies/{x.PharmacyId}",
                            HttpMethod = "GET",
                            RelatedEntityId = x.PharmacyId,
                            Notes = "يمكن تمرير latitude و longitude اختياريًا للحصول على المسافة الدقيقة."
                        })
                        .Concat(locationContext.ExternalNearbyPharmacies.Take(Math.Max(0, 3 - nearbyPharmacies.Count)).Select(BuildExternalMapAction))
                        .ToList()
                };
            }

            var externalNearby = locationContext.ExternalNearbyPharmacies.Take(take).ToList();
            if (externalNearby.Count > 0)
            {
                return new InternalBotResponse
                {
                    DetectedIntent = ChatIntentTypes.NearestPharmacies,
                    ReplyMessage = BuildExternalNearestPharmaciesReply(externalNearby),
                    LocationContext = locationContext,
                    SuggestedActions = externalNearby
                        .Take(3)
                        .Select(BuildExternalMapAction)
                        .ToList()
                };
            }

            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.NearestPharmacies,
                ReplyMessage = "لم أجد صيدليات ضمن النطاق الحالي. جرّب توسيع نطاق البحث أو أرسل موقعك الحالي بدقة أكبر.",
                SuggestedActions =
                [
                    new ChatBotActionDto
                    {
                        ActionType = "ExpandSearchRadius",
                        Label = "وسّع نطاق البحث",
                        Notes = "أرسل نفس الطلب مع RadiusInMeters أكبر مثل 10000 متر."
                    }
                ]
            };
        }
        catch (InvalidOperationException)
        {
            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.NearestPharmacies,
                RequiresLocation = true,
                ReplyMessage = "لأعرض لك أقرب الصيدليات أحتاج موقعك الحالي. أرسل latitude و longitude مع الرسالة أو حدّث موقعك أولًا.",
                SuggestedActions = [BuildUpdateLocationAction()]
            };
        }
    }

    private async Task<InternalBotResponse> BuildMedicineSearchResponseAsync(
        Guid userId,
        string message,
        SendChatMessageRequest request,
        CancellationToken cancellationToken)
    {
        var query = BuildMedicineQueryFromChat(message);
        if (string.IsNullOrWhiteSpace(query))
        {
            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.MedicineSearch,
                ReplyMessage = "اكتب اسم الدواء التجاري أو العلمي الذي تريد البحث عنه، ويفضل إضافة العيار والشكل الدوائي.",
                SuggestedActions =
                [
                    new ChatBotActionDto
                    {
                        ActionType = "ProvideMedicineName",
                        Label = "إدخال اسم الدواء",
                        Notes = "مثال: باراسيتامول 500 ملغ أقراص."
                    }
                ]
            };
        }

        var searchRequest = new UserMedicineSearchRequest
        {
            Query = query,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RadiusInMeters = ResolveRadiusInMeters(message, request.RadiusInMeters, 5000),
            MaxResults = 10,
            SortBy = ResolveSortBy(message, request.SortBy, SearchSortByOptions.BestMatch)
        };

        try
        {
            var medicineResults = await userFeaturesService.SearchMedicinesAsync(userId, searchRequest, cancellationToken);
            if (medicineResults.Count == 0)
            {
                return new InternalBotResponse
                {
                    DetectedIntent = ChatIntentTypes.MedicineSearch,
                    ReplyMessage = $"لم أجد نتائج للدواء \"{query}\" ضمن النطاق الحالي. يمكنك توسيع النطاق أو تجربة اسم علمي أو تجاري مختلف.",
                    SuggestedActions =
                    [
                        new ChatBotActionDto
                        {
                            ActionType = "ExpandSearchRadius",
                            Label = "جرّب نطاقًا أكبر",
                            Notes = "أرسل نفس الرسالة مع RadiusInMeters أكبر مثل 10000 متر."
                        },
                        new ChatBotActionDto
                        {
                            ActionType = "SearchByScientificName",
                            Label = "ابحث بالاسم العلمي",
                            Notes = "إذا كان لديك الاسم العلمي للدواء فستكون النتائج أدق."
                        }
                    ]
                };
            }

            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.MedicineSearch,
                ReplyMessage = BuildMedicineSearchReply(query, medicineResults),
                MedicineResults = medicineResults,
                NearbyPharmacies = medicineResults
                    .Select(x => x.Pharmacy)
                    .GroupBy(x => x.PharmacyId)
                    .Select(x => x.First())
                    .Take(3)
                    .ToList(),
                SuggestedActions = medicineResults
                    .Select(x => x.Pharmacy)
                    .DistinctBy(x => x.PharmacyId)
                    .Take(3)
                    .Select(x => new ChatBotActionDto
                    {
                        ActionType = "ViewPharmacyDetails",
                        Label = $"عرض {x.PharmacyName}",
                        Endpoint = $"/api/Users/me/pharmacies/{x.PharmacyId}",
                        HttpMethod = "GET",
                        RelatedEntityId = x.PharmacyId
                    })
                    .ToList()
            };
        }
        catch (InvalidOperationException)
        {
            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.MedicineSearch,
                RequiresLocation = true,
                ReplyMessage = "لأبحث لك عن الدواء حسب القرب والتوفر أحتاج موقعك الحالي. أرسل latitude و longitude مع الرسالة أو حدّث موقعك أولًا.",
                SuggestedActions = [BuildUpdateLocationAction()]
            };
        }
    }

    private async Task<InternalBotResponse> BuildHealthCardResponseAsync(Guid userId, CancellationToken cancellationToken)
    {
        var card = await userFeaturesService.GetHealthCardAsync(userId, cancellationToken);
        var hasData = card.DateOfBirth.HasValue ||
                      !string.IsNullOrWhiteSpace(card.BloodType) ||
                      card.Allergies.Count > 0 ||
                      card.ChronicConditions.Count > 0 ||
                      card.CurrentMedications.Count > 0 ||
                      !string.IsNullOrWhiteSpace(card.EmergencyContactName) ||
                      !string.IsNullOrWhiteSpace(card.EmergencyContactPhoneNumber) ||
                      !string.IsNullOrWhiteSpace(card.EmergencyNotes);

        if (!hasData)
        {
            return new InternalBotResponse
            {
                DetectedIntent = ChatIntentTypes.HealthCard,
                ReplyMessage = "بطاقتك الصحية ما زالت فارغة تقريبًا. يمكنك تعبئة الملف الصحي أولًا لنستفيد منه داخل النظام.",
                HealthCard = card,
                SuggestedActions =
                [
                    new ChatBotActionDto
                    {
                        ActionType = "UpdateMedicalProfile",
                        Label = "تحديث الملف الصحي",
                        Endpoint = "/api/Users/me/medical-profile",
                        HttpMethod = "PUT",
                        Notes = "أرسل زمرة الدم والحساسية والأمراض المزمنة وجهة اتصال الطوارئ."
                    }
                ]
            };
        }

        return new InternalBotResponse
        {
            DetectedIntent = ChatIntentTypes.HealthCard,
            ReplyMessage = BuildHealthCardReply(card),
            HealthCard = card,
            SuggestedActions =
            [
                new ChatBotActionDto
                {
                    ActionType = "RefreshHealthCard",
                    Label = "عرض البطاقة الصحية الكاملة",
                    Endpoint = "/api/Users/me/health-card",
                    HttpMethod = "GET"
                }
            ]
        };
    }

    private async Task<InternalBotResponse> BuildLocationSavedResponseAsync(Guid userId, SendChatMessageRequest request, CancellationToken cancellationToken)
    {
        await SaveUserLocationAsync(userId, request, cancellationToken);

        var locationText = $"{request.Latitude!.Value.ToString("0.#####", CultureInfo.InvariantCulture)}, {request.Longitude!.Value.ToString("0.#####", CultureInfo.InvariantCulture)}";
        return new InternalBotResponse
        {
            DetectedIntent = ChatIntentTypes.LocationHelp,
            ReplyMessage = $"تم حفظ موقعك الحالي بنجاح عند الإحداثيات {locationText}. يمكنك الآن أن تطلب أقرب الصيدليات أو تبحث عن دواء حسب موقعك.",
            SuggestedActions =
            [
                new ChatBotActionDto
                {
                    ActionType = "FindNearestPharmacies",
                    Label = "اعرض أقرب الصيدليات",
                    Notes = "يمكنك أيضًا أن تقول: أين أقرب 3 صيدليات؟"
                },
                new ChatBotActionDto
                {
                    ActionType = "SearchMedicine",
                    Label = "ابحث عن دواء",
                    Notes = "يمكنك أن تكتب اسم الدواء مباشرة مثل: Panadol Extra"
                }
            ]
        };
    }

    private static InternalBotResponse BuildGreetingResponse() =>
        new()
        {
            DetectedIntent = ChatIntentTypes.Greeting,
            ReplyMessage = BuildWelcomeMessage(),
            SuggestedActions =
            [
                BuildUpdateLocationAction(),
                new ChatBotActionDto
                {
                    ActionType = "FindNearestPharmacies",
                    Label = "اعرض أقرب الصيدليات",
                    Notes = "يمكنك أيضًا أن تقول: أين أقرب 3 صيدليات؟"
                },
                new ChatBotActionDto
                {
                    ActionType = "SearchMedicine",
                    Label = "ابحث عن دواء",
                    Notes = "يمكنك أيضًا أن تكتب اسم الدواء مباشرة مثل: Panadol"
                }
            ]
        };

    private static InternalBotResponse BuildLocationHelpResponse() =>
        new()
        {
            DetectedIntent = ChatIntentTypes.LocationHelp,
            RequiresLocation = true,
            ReplyMessage = "إذا أردت نتائج دقيقة، أرسل latitude و longitude مع الرسالة الحالية، أو حدّث موقعك عبر API الموقع أولًا ثم أعد الطلب.",
            SuggestedActions = [BuildUpdateLocationAction()]
        };

    private static InternalBotResponse BuildEndSessionResponse() =>
        new()
        {
            DetectedIntent = ChatIntentTypes.EndSession,
            ReplyMessage = "تم إنهاء المحادثة الحالية. يمكنك بدء محادثة جديدة في أي وقت عندما تحتاج المساعدة.",
            ShouldEndSession = true
        };

    private static InternalBotResponse BuildUnknownResponse(string? message = null)
    {
        var normalized = NormalizeForIntent(message ?? string.Empty);
        var asksForConsultation = ContainsAny(
            normalized,
            "استشارة", "استشاره", "نصيحة", "نصيحه", "مشكلة صحية", "مشكله صحيه",
            "consultation", "medical advice", "health advice");

        return new InternalBotResponse
        {
            DetectedIntent = ChatIntentTypes.Unknown,
            ReplyMessage = asksForConsultation
                ? "أكيد، احكي لي ما المشكلة أو الأعراض التي تشعر بها، متى بدأت، شدتها، وعمرك، واذكر الأمراض المزمنة والحساسيات والأدوية الحالية إن وجدت. سأعطيك معلومات عامة وآمنة وأوضح لك متى تحتاج مراجعة الطبيب أو الصيدلي، لكن لا أستطيع تشخيص الحالة أو وصف علاج شخصي."
                : "فهمت سؤالك، لكنه لا يبدو طلب بحث عن دواء. اكتب سؤالك الصحي أو الدوائي بشكل مباشر وسأجيبك بالمعلومات العامة المتاحة، أو اذكر الأعراض والتفاصيل الأساسية إذا كنت تريد استشارة عامة. لا تعتمد على الشات في الحالات الطارئة.",
            RequiresPharmacist = asksForConsultation,
            SuggestedActions =
            [
                new ChatBotActionDto
                {
                    ActionType = "DescribeHealthConcern",
                    Label = "اكتب تفاصيل الاستشارة",
                    Notes = "اذكر الأعراض ومدتها وشدتها والعمر والأمراض والأدوية والحساسيات."
                },
                new ChatBotActionDto
                {
                    ActionType = "SearchMedicine",
                    Label = "البحث عن دواء متوفر",
                    Notes = "إذا كنت تريد البحث في الصيدليات، اكتب: ابحث عن، ثم اسم الدواء."
                }
            ]
        };
    }

    private async Task SaveUserLocationAsync(Guid userId, SendChatMessageRequest request, CancellationToken cancellationToken)
    {
        if (!request.Latitude.HasValue || !request.Longitude.HasValue)
        {
            return;
        }

        var user = await context.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        UpdateUserLocation(user,
            request.Latitude.Value,
            request.Longitude.Value,
            accuracyMeters: null,
            source: string.IsNullOrWhiteSpace(request.Source) ? UserLocationSources.LiveRequest : request.Source);

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUserExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var exists = await context.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId, cancellationToken);

        if (!exists)
        {
            throw new KeyNotFoundException("User was not found.");
        }
    }

    private async Task<ChatSession> GetOwnedSessionForWriteAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        return await context.ChatSessions
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Chat session was not found.");
    }

    private static string ResolveFollowUpMessage(
        string message,
        IEnumerable<ChatMessage> messages)
    {
        if (!IsMedicineFollowUp(message))
        {
            return message;
        }

        var orderedMessages = messages
            .OrderBy(x => x.SentAtUtc)
            .ToList();
        string? medicine = null;
        DateTime? explicitMentionAt = null;

        // Find the last medicine the user named explicitly.
        foreach (var item in orderedMessages.Where(
                     x => x.SenderType == ChatSenderType.User))
        {
            var candidate = ExtractMedicineReference(item.Content);
            if (candidate is not null)
            {
                medicine = candidate;
                explicitMentionAt = item.SentAtUtc;
            }
        }

        if (explicitMentionAt.HasValue)
        {
            // Pin the subject to the first grounded result returned for that
            // explicit question. Later low-confidence answers cannot replace it.
            var canonicalMedicine = orderedMessages
                .Where(x =>
                    x.SenderType == ChatSenderType.System &&
                    x.SentAtUtc > explicitMentionAt.Value)
                .Select(x => ExtractMedicineReference(x.Content))
                .FirstOrDefault(x => x is not null);
            medicine = canonicalMedicine ?? medicine;
        }

        return medicine is null
            ? message
            : $"بخصوص دواء {medicine}: {message}";
    }

    private static bool IsMedicineFollowUp(string message)
    {
        var normalized = NormalizeForIntent(message);
        return ContainsAny(
            normalized,
            "ما مادته", "مادته الفعاله", "الماده الفعاله", "ما عياره", "عياره",
            "هل له بديل", "ما بديله", "بديله", "بدائل له", "اعراضه", "اثاره",
            "جرعته", "استعماله", "استطبابه", "هل يناسبني", "هل هو امن",
            "active ingredient", "its ingredient", "alternative", "substitute",
            "its dose", "side effects");
    }

    private static string? ExtractMedicineReference(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var namedMatch = MedicineNameInAnswerRegex().Match(text);
        if (namedMatch.Success)
        {
            return CollapseWhitespace(namedMatch.Groups["name"].Value).Trim();
        }

        var explicitQuestionMatch = MedicineInQuestionRegex().Match(text);
        if (explicitQuestionMatch.Success)
        {
            return CollapseWhitespace(explicitQuestionMatch.Groups["medicine"].Value).Trim();
        }

        return null;
    }

    private async Task<ChatSession> GetOwnedSessionAsync(Guid userId, Guid sessionId, bool includeMessages, CancellationToken cancellationToken)
    {
        IQueryable<ChatSession> query = context.ChatSessions;
        if (includeMessages)
        {
            query = query.Include(x => x.Messages);
        }

        return await query.FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Chat session was not found.");
    }

    private static ChatSessionSummaryDto MapSessionSummary(ChatSession session)
    {
        var lastMessage = session.Messages
            .OrderByDescending(x => x.SentAtUtc)
            .Select(x => x.Content)
            .FirstOrDefault();

        return new ChatSessionSummaryDto
        {
            SessionId = session.Id,
            Title = session.Title,
            StartedAtUtc = session.CreatedAtUtc,
            LastActivityAtUtc = session.LastActivityAtUtc,
            EndedAtUtc = session.EndedAtUtc,
            IsEnded = session.EndedAtUtc.HasValue,
            MessagesCount = session.Messages.Count,
            LastMessagePreview = TrimPreview(lastMessage)
        };
    }

    private static ChatSessionDetailsDto MapSessionDetails(ChatSession session) =>
        new()
        {
            SessionId = session.Id,
            Title = session.Title,
            StartedAtUtc = session.CreatedAtUtc,
            LastActivityAtUtc = session.LastActivityAtUtc,
            EndedAtUtc = session.EndedAtUtc,
            IsEnded = session.EndedAtUtc.HasValue,
            Messages = session.Messages
                .OrderBy(x => x.SentAtUtc)
                .Select(MapMessage)
                .ToList()
        };

    private static ChatMessageDto MapMessage(ChatMessage message) =>
        new()
        {
            MessageId = message.Id,
            SenderType = message.SenderType.ToString(),
            Content = message.Content,
            SentAtUtc = message.SentAtUtc
        };

    private static string SanitizeMessage(string message)
    {
        var normalized = CollapseWhitespace(NormalizeDigits(message ?? string.Empty)).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("Message cannot be empty.");
        }

        return normalized.Length <= 2000 ? normalized : normalized[..2000];
    }

    private static SendChatMessageRequest EnrichRequestWithLocation(SendChatMessageRequest request, string message)
    {
        if (request.Latitude.HasValue && request.Longitude.HasValue)
        {
            return request;
        }

        return TryExtractCoordinates(message, out var latitude, out var longitude)
            ? new SendChatMessageRequest
            {
                Message = request.Message,
                Latitude = latitude,
                Longitude = longitude,
                RadiusInMeters = request.RadiusInMeters,
                Take = request.Take,
                SortBy = request.SortBy,
                Source = request.Source
            }
            : request;
    }

    private static string DetectIntent(string message, SendChatMessageRequest request)
    {
        var normalized = NormalizeForIntent(message);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return ChatIntentTypes.Unknown;
        }

        if (ContainsAny(normalized, "بطاقتي الصحية", "البطاقه الصحيه", "البطاقة الصحية", "ملفي الصحي", "health card", "medical profile", "زمرة الدم", "زمره الدم", "الحساسية", "الحساسيه"))
        {
            return ChatIntentTypes.HealthCard;
        }

        if (ContainsAny(normalized, "انهي المحادثة", "انهاء المحادثه", "اغلاق المحادثة", "اغلاق المحادثه", "close chat", "end chat", "stop chat", "انهي", "اغلق"))
        {
            return ChatIntentTypes.EndSession;
        }

        if ((ContainsAny(normalized, "صيدلية", "صيدليه", "صيدليات", "صيدلياتي", "pharmacy", "pharmacies") && ContainsAny(normalized, "اقرب", "قريب", "قريبة", "القريبة", "near", "nearest")) ||
            ContainsAny(normalized, "الصيدليات القريبة", "الصيدليات القريبه", "nearby pharmacies"))
        {
            return ChatIntentTypes.NearestPharmacies;
        }

        if (IsExplicitMedicineSearch(normalized))
        {
            return ChatIntentTypes.MedicineSearch;
        }

        if (ContainsAny(normalized, "الموقع", "موقعي", "حدد موقعي", "حدد الموقع", "gps", "location", "my location"))
        {
            return ChatIntentTypes.LocationHelp;
        }

        if (ContainsAny(normalized, "مرحبا", "اهلا", "اهلاً", "السلام", "شلونك", "كيفك", "كيف الحال", "شو اخبارك", "hello", "hi", "how are you"))
        {
            return ChatIntentTypes.Greeting;
        }

        // A pronoun-based medicine follow-up is a knowledge question, not an
        // inventory search. Context resolution will attach the medicine name.
        if (IsMedicineFollowUp(normalized))
        {
            return ChatIntentTypes.Unknown;
        }

        return LooksLikeMedicineQuery(normalized)
            ? ChatIntentTypes.MedicineSearch
            : ChatIntentTypes.Unknown;
    }

    private static bool IsExplicitMedicineSearch(string normalizedMessage)
    {
        if (ContainsAny(
                normalizedMessage,
                "استشارة", "استشاره", "نصيحة", "نصيحه", "تأثير", "اثر", "أثر",
                "ماذا يحدث", "ماذا يحصل", "ما بصير", "شو بصير", "اضرار", "أضرار",
                "اعراض جانبية", "أعراض جانبية", "جرعة", "جرعه", "عدد موصوف", "وصفه الدكتور",
                "consultation", "advice", "side effect", "overdose", "dose"))
        {
            return false;
        }

        var hasSearchVerb = ContainsAny(
            normalizedMessage,
            "ابحث", "ابحث عن", "دور على", "وين الاقي", "وين ألاقي", "اريد شراء", "أريد شراء",
            "search", "search for", "find", "buy");
        var asksAvailability = ContainsAny(
            normalizedMessage,
            "هل يوجد", "هل في", "متوفر", "متوفر وين", "موجود وين", "وين موجود", "available", "in stock");
        var mentionsMedicine = ContainsAny(
            normalizedMessage,
            "دواء", "دوا", "حبوب", "شراب", "مرهم", "medicine", "drug", "tablet", "syrup");

        return asksAvailability || hasSearchVerb && mentionsMedicine;
    }

    private static bool LooksLikeMedicineQuery(string normalizedMessage)
    {
        var cleaned = CollapseWhitespace(normalizedMessage);
        if (string.IsNullOrWhiteSpace(cleaned) ||
            ContainsAny(
                cleaned,
                "مرحبا", "اهلا", "السلام", "شلونك", "كيفك", "كيف الحال", "شو اخبارك",
                "بطاقتي", "بطاقه", "ملفي", "الموقع", "موقعي", "صيدلية", "صيدليه", "صيدليات",
                "انهي", "اغلق", "ليش", "لماذا", "ماذا", "ما هي", "احكي", "اشرح", "شكرا",
                "اعراض", "أعراض", "مرض", "الكريب", "الزكام", "الحرارة", "الحمى",
                "الم", "ألم", "وجع", "يوجع", "يؤلمني", "يولمني", "راسي", "رأسي", "صداع",
                "مغص", "سعال", "كحة", "غثيان", "دوخة", "تعب", "حرارتي"))
        {
            return false;
        }

        if (cleaned.All(character => char.IsDigit(character) || char.IsWhiteSpace(character) || character is '.' or ',' or ';' or '/'))
        {
            return false;
        }

        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.Length is >= 1 and <= 4;
    }

    private static string BuildMedicineQueryFromChat(string message)
    {
        var query = NormalizeDigits(message);
        var phrases = new[]
        {
            "ابحث عن",
            "ابحث",
            "دواء اسمه",
            "دواء",
            "متوفر",
            "موجود",
            "هل يوجد",
            "اريد",
            "أريد",
            "وين ألاقي",
            "وين الاقي",
            "search for",
            "search",
            "find",
            "medicine",
            "available"
        };

        foreach (var phrase in phrases)
        {
            query = query.Replace(phrase, string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        query = CollapseWhitespace(query
            .Replace("؟", " ")
            .Replace("?", " ")
            .Replace("،", " ")
            .Replace(",", " "))
            .Trim();

        return query;
    }

    private static int ResolveRadiusInMeters(string message, int? requestedRadius, int fallback)
    {
        if (requestedRadius.HasValue)
        {
            return requestedRadius.Value;
        }

        var normalized = NormalizeDigits(message);
        var kilometersMatch = RadiusKilometersRegex().Match(normalized);
        if (kilometersMatch.Success && int.TryParse(kilometersMatch.Groups["value"].Value, out var kilometers))
        {
            return Math.Clamp(kilometers * 1000, 100, 50000);
        }

        var metersMatch = RadiusMetersRegex().Match(normalized);
        if (metersMatch.Success && int.TryParse(metersMatch.Groups["value"].Value, out var meters))
        {
            return Math.Clamp(meters, 100, 50000);
        }

        return fallback;
    }

    private static int ResolveTake(string message, int? requestedTake, int fallback)
    {
        if (requestedTake.HasValue)
        {
            return requestedTake.Value;
        }

        var normalized = NormalizeDigits(message);
        var takeMatch = TakeRegex().Match(normalized);
        if (takeMatch.Success && int.TryParse(takeMatch.Groups["value"].Value, out var take))
        {
            return Math.Clamp(take, 1, 10);
        }

        return fallback;
    }

    private static string ResolveSortBy(string message, string? requestedSortBy, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(requestedSortBy))
        {
            return NormalizeSortBy(requestedSortBy, fallback);
        }

        var normalized = NormalizeForIntent(message);
        if (ContainsAny(normalized, "مفتوح", "open"))
        {
            return SearchSortByOptions.OpenNow;
        }

        if (ContainsAny(normalized, "تقييم", "الأفضل", "best", "rating"))
        {
            return SearchSortByOptions.Rating;
        }

        if (ContainsAny(normalized, "أرخص", "ارخص", "سعر", "price", "cheap"))
        {
            return SearchSortByOptions.PriceLowToHigh;
        }

        if (ContainsAny(normalized, "أقرب", "اقرب", "near", "distance"))
        {
            return SearchSortByOptions.Distance;
        }

        return fallback;
    }

    private static string NormalizeSortBy(string sortBy, string fallback)
    {
        var match = SearchSortByOptions.All.FirstOrDefault(x => x.Equals(sortBy.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? fallback;
    }

    private static string BuildSessionTitle(string message, string intent)
    {
        return intent switch
        {
            ChatIntentTypes.HealthCard => "البطاقة الصحية",
            ChatIntentTypes.NearestPharmacies => "الصيدليات القريبة",
            ChatIntentTypes.MedicineSearch => $"بحث: {TrimPreview(BuildMedicineQueryFromChat(message), 40)}",
            ChatIntentTypes.EndSession => "جلسة منتهية",
            _ => TrimPreview(message, 60) ?? DefaultSessionTitle
        };
    }

    private static string BuildWelcomeMessage()
    {
        return "أهلًا بك. أستطيع مساعدتك في 3 أمور رئيسية: البحث عن دواء متوفر، عرض أقرب الصيدليات من موقعك، وعرض بطاقتك الصحية. يمكنك مثلًا أن تقول: ابحث عن Panadol، أو أين أقرب 3 صيدليات؟";
    }

    private static string BuildNearestPharmaciesReply(IReadOnlyList<UserPharmacySummaryDto> pharmacies)
    {
        var builder = new StringBuilder();
        builder.AppendLine("وجدت لك أقرب الصيدليات الحالية:");

        foreach (var pharmacy in pharmacies.Take(5).Select((item, index) => new { item, index }))
        {
            builder.Append("- ")
                .Append(pharmacy.index + 1)
                .Append(". ")
                .Append(pharmacy.item.PharmacyName)
                .Append(" | ")
                .Append(FormatDistanceMeters(pharmacy.item.DistanceMeters))
                .Append(" | ")
                .Append(NormalizePharmacyStatusText(pharmacy.item.StatusText, pharmacy.item.IsOpenNow));

            if (!string.IsNullOrWhiteSpace(pharmacy.item.Area))
            {
                builder.Append(" | ").Append(pharmacy.item.Area);
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    private static string BuildExternalNearestPharmaciesReply(IReadOnlyList<UserNearbyPharmacyMapItemDto> pharmacies)
    {
        var builder = new StringBuilder();
        builder.AppendLine("وجدت مواقع صيدليات قريبة من خرائط Google:");

        foreach (var pharmacy in pharmacies.Take(5).Select((item, index) => new { item, index }))
        {
            builder.Append("- ")
                .Append(pharmacy.index + 1)
                .Append(". ")
                .Append(pharmacy.item.Name)
                .Append(" | ")
                .Append(FormatDistanceMeters(pharmacy.item.DistanceMeters))
                .Append(" | ")
                .Append(pharmacy.item.IsOpenNow ? "مفتوحة الآن" : "مغلقة الآن");

            if (!string.IsNullOrWhiteSpace(pharmacy.item.Address))
            {
                builder.Append(" | ").Append(pharmacy.item.Address);
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    private static string BuildMedicineSearchReply(string query, IReadOnlyList<NearbyMedicineResultDto> results)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"وجدت نتائج مناسبة للدواء \"{query}\":");

        foreach (var result in results.Take(5).Select((item, index) => new { item, index }))
        {
            builder.Append("- ")
                .Append(result.index + 1)
                .Append(". ")
                .Append(result.item.Pharmacy.PharmacyName)
                .Append(" | ")
                .Append(FormatDistanceMeters(result.item.Pharmacy.DistanceMeters))
                .Append(" | ")
                .Append(result.item.Pharmacy.IsOpenNow ? "مفتوحة الآن" : "مغلقة الآن")
                .Append(" | ")
                .Append(result.item.MedicineName)
                .AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    private static string BuildHealthCardReply(UserHealthCardDto card)
    {
        var lines = new List<string>
        {
            "هذه أهم معلومات بطاقتك الصحية:"
        };

        if (card.DateOfBirth.HasValue)
        {
            lines.Add($"- تاريخ الميلاد: {card.DateOfBirth.Value:yyyy-MM-dd}");
        }

        if (!string.IsNullOrWhiteSpace(card.BloodType))
        {
            lines.Add($"- زمرة الدم: {card.BloodType}");
        }

        if (card.Allergies.Count > 0)
        {
            lines.Add($"- الحساسية: {string.Join("، ", card.Allergies)}");
        }

        if (card.ChronicConditions.Count > 0)
        {
            lines.Add($"- الأمراض المزمنة: {string.Join("، ", card.ChronicConditions)}");
        }

        if (card.CurrentMedications.Count > 0)
        {
            lines.Add($"- الأدوية الحالية: {string.Join("، ", card.CurrentMedications)}");
        }

        if (!string.IsNullOrWhiteSpace(card.EmergencyContactName) || !string.IsNullOrWhiteSpace(card.EmergencyContactPhoneNumber))
        {
            lines.Add($"- جهة الطوارئ: {card.EmergencyContactName} {card.EmergencyContactPhoneNumber}".Trim());
        }

        if (!string.IsNullOrWhiteSpace(card.EmergencyNotes))
        {
            lines.Add($"- ملاحظات طبية: {card.EmergencyNotes}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static ChatBotActionDto BuildUpdateLocationAction() =>
        new()
        {
            ActionType = "UpdateLocation",
            Label = "تحديث الموقع",
            Endpoint = "/api/Users/me/location",
            HttpMethod = "PUT",
            Notes = "أرسل latitude و longitude مع AccuracyMeters اختياريًا. ويمكن أن يكون Source مثل BrowserGps أو Manual."
        };

    private static ChatBotActionDto BuildExternalMapAction(UserNearbyPharmacyMapItemDto pharmacy) =>
        new()
        {
            ActionType = "OpenGoogleMaps",
            Label = $"فتح {pharmacy.Name}",
            Url = pharmacy.GoogleMapsUrl,
            Notes = pharmacy.Address
        };

    private static bool IsLocationOnlyMessage(string message)
    {
        var normalized = NormalizeForIntent(message);
        return !ContainsAny(normalized,
            "صيدلية", "صيدليه", "صيدليات", "pharmacy", "pharmacies",
            "دواء", "ابحث", "medicine", "search",
            "بطاقتي", "بطاقه", "بطاقة", "health card",
            "انهي", "اغلق");
    }

    private static bool TryExtractCoordinates(string message, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;

        var normalized = NormalizeDigits(message ?? string.Empty);
        foreach (var match in new[] { NamedCoordinateRegex().Match(normalized), CoordinatePairRegex().Match(normalized) })
        {
            if (!match.Success)
            {
                continue;
            }

            if (TryParseCoordinate(match.Groups["lat"].Value, out latitude) &&
                TryParseCoordinate(match.Groups["lng"].Value, out longitude) &&
                latitude is >= -90 and <= 90 &&
                longitude is >= -180 and <= 180)
            {
                return true;
            }
        }

        latitude = 0;
        longitude = 0;
        return false;
    }

    private static bool TryParseCoordinate(string rawValue, out double value)
    {
        var normalized = rawValue.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static void UpdateUserLocation(
        AppUser user,
        double latitude,
        double longitude,
        double? accuracyMeters = null,
        string? source = null)
    {
        user.CurrentLatitude = latitude;
        user.CurrentLongitude = longitude;

        if (accuracyMeters.HasValue)
        {
            user.CurrentLocationAccuracyMeters = accuracyMeters;
        }

        if (!string.IsNullOrWhiteSpace(source))
        {
            user.CurrentLocationSource = UserLocationSources.NormalizeOrDefault(source, UserLocationSources.LiveRequest);
        }
        else if (string.IsNullOrWhiteSpace(user.CurrentLocationSource))
        {
            user.CurrentLocationSource = UserLocationSources.Unknown;
        }

        user.LastLocationUpdatedAtUtc = DateTime.UtcNow;
    }

    private static string? NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var normalized = CollapseWhitespace(title).Trim();
        return normalized[..Math.Min(normalized.Length, 200)];
    }

    private static string? TrimPreview(string? value, int maxLength = 80)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = CollapseWhitespace(value).Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength].TrimEnd() + "...";
    }

    private static string NormalizePharmacyStatusText(string? statusText, bool isOpenNow)
    {
        if (string.IsNullOrWhiteSpace(statusText))
        {
            return isOpenNow ? "مفتوحة الآن" : "مغلقة الآن";
        }

        var normalized = statusText.Trim();
        return normalized switch
        {
            "Open now" => "مفتوحة الآن",
            "Closed now" => "مغلقة الآن",
            "No working hours" => "لا توجد ساعات دوام محددة",
            _ => normalized
        };
    }
    private static string FormatDistanceMeters(double distanceMeters)
    {
        if (distanceMeters >= 1000)
        {
            return $"{distanceMeters / 1000:0.##} كم";
        }

        return $"{Math.Round(distanceMeters)} م";
    }

    private static bool ContainsAny(string source, params string[] values) =>
        values.Any(value => source.Contains(NormalizeForIntent(value)));

    private static string NormalizeForIntent(string value)
    {
        var normalized = NormalizeDigits(value ?? string.Empty)
            .Replace('أ', 'ا')
            .Replace('إ', 'ا')
            .Replace('آ', 'ا')
            .Replace('ؤ', 'و')
            .Replace('ئ', 'ي')
            .Replace('ى', 'ي')
            .Replace('ة', 'ه')
            .Replace("؟", " ")
            .Replace("?", " ")
            .Replace("،", " ")
            .Replace(",", " ")
            .Replace(".", " ")
            .Replace("!", " ")
            .Replace("؛", " ")
            .Replace(";", " ");

        return CollapseWhitespace(normalized).Trim().ToLowerInvariant();
    }

    private static string CollapseWhitespace(string value) =>
        MultiWhitespaceRegex().Replace(value, " ");

    private static string NormalizeDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            builder.Append(character switch
            {
                '\u0660' => '0',
                '\u0661' => '1',
                '\u0662' => '2',
                '\u0663' => '3',
                '\u0664' => '4',
                '\u0665' => '5',
                '\u0666' => '6',
                '\u0667' => '7',
                '\u0668' => '8',
                '\u0669' => '9',
                '\u06F0' => '0',
                '\u06F1' => '1',
                '\u06F2' => '2',
                '\u06F3' => '3',
                '\u06F4' => '4',
                '\u06F5' => '5',
                '\u06F6' => '6',
                '\u06F7' => '7',
                '\u06F8' => '8',
                '\u06F9' => '9',
                _ => character
            });
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiWhitespaceRegex();

    [GeneratedRegex(@"(?<value>\d+)\s*(كم|كيلو|km)", RegexOptions.IgnoreCase)]
    private static partial Regex RadiusKilometersRegex();

    [GeneratedRegex(@"(?<value>\d+)\s*(متر|m)", RegexOptions.IgnoreCase)]
    private static partial Regex RadiusMetersRegex();

    [GeneratedRegex(@"(?<value>\d+)\s*(صيدليات|pharmacies|pharmacy)", RegexOptions.IgnoreCase)]
    private static partial Regex TakeRegex();

    [GeneratedRegex(@"(?:lat(?:itude)?|خط\s*العرض)\s*[:=]?\s*(?<lat>-?\d{1,2}(?:[.,]\d+)?)\D{0,30}(?:lng|lon|longitude|خط\s*الطول)\s*[:=]?\s*(?<lng>-?\d{1,3}(?:[.,]\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex NamedCoordinateRegex();

    [GeneratedRegex(@"(?<lat>-?\d{1,2}(?:[.,]\d+)?)\s*[,;/]\s*(?<lng>-?\d{1,3}(?:[.,]\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex CoordinatePairRegex();

    [GeneratedRegex(@"(?:الاسم\s*التجاري|اسم\s*الدواء)\s*:\s*(?<name>[^\r\n•]+?)\s*(?=•|\r|\n|$)", RegexOptions.IgnoreCase)]
    private static partial Regex MedicineNameInAnswerRegex();

    [GeneratedRegex(@"(?:عن|دواء\s+اسمه|دواء)\s+(?<medicine>[\p{L}\p{N}][\p{L}\p{N}\s+./-]{1,80}?)(?=[؟?!.،,\r\n]|$)", RegexOptions.IgnoreCase)]
    private static partial Regex MedicineInQuestionRegex();

    private sealed class InternalBotResponse
    {
        public string DetectedIntent { get; init; } = ChatIntentTypes.Unknown;
        public string ReplyMessage { get; init; } = string.Empty;
        public bool RequiresLocation { get; init; }
        public bool ShouldEndSession { get; init; }
        public IReadOnlyList<UserPharmacySummaryDto> NearbyPharmacies { get; init; } = [];
        public IReadOnlyList<NearbyMedicineResultDto> MedicineResults { get; init; } = [];
        public UserHealthCardDto? HealthCard { get; init; }
        public UserLocationContextDto? LocationContext { get; init; }
        public IReadOnlyList<ChatBotActionDto> SuggestedActions { get; init; } = [];
        public string? AiEngine { get; init; }
        public string? AiRetrievalConfidence { get; init; }
        public bool RequiresPharmacist { get; init; }
        public IReadOnlyList<SmartPharmacySourceDto> AiSources { get; init; } = [];
    }
}

