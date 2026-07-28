# Smart Pharmacy Bot Integration

The platform backend now uses the FastAPI service in:

`D:\Project_F\AI2\smart_pharmacy_bot_v3`

The existing `/api/Chat` contract remains unchanged for the frontend. General
pharmaceutical questions and medicine searches are enhanced by the AI service,
while location, nearby pharmacy, health-card, and session operations continue to
use the platform database and services.

If the AI service is disabled, unavailable, times out, or returns invalid JSON,
the backend automatically falls back to the local assistant.

## Local startup

On the current Windows development machine, the bot can be started directly
with:

```powershell
& "D:\Project_F\AI2\smart_pharmacy_bot_v3\start-bot.ps1"
```

Keep that terminal open while using the platform. The script detects an
already-running service and avoids starting a duplicate process.

1. In `D:\Project_F\AI2\smart_pharmacy_bot_v3`, create and activate a Python
   virtual environment and install `requirements.txt`.
2. Create `.env` from `D:\Project_F\AI2\env.example`.
3. Set `GEMINI_API_KEY`. If `APP_API_KEY` is set, use the same value in the
   backend configuration shown below.
4. Start the AI service with one worker:

   `uvicorn app:app --host 127.0.0.1 --port 8000 --workers 1`

5. Start the ASP.NET backend and the frontend normally.

## Backend configuration

The default settings are:

```json
"SmartPharmacyBot": {
  "Enabled": true,
  "BaseUrl": "http://127.0.0.1:8000",
  "ApiKey": "",
  "TimeoutSeconds": 90
}
```

Store a non-empty API key outside source control:

```powershell
dotnet user-secrets set "SmartPharmacyBot:ApiKey" "same-value-as-APP_API_KEY" --project PharmacyGRA_1/PharmacyGRA_1.csproj
```

Use `SmartPharmacyBot__...` environment variables for deployments.
