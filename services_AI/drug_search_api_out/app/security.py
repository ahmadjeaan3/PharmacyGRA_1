import secrets

from fastapi import Header, HTTPException, status

from app.config import settings


def require_service_api_key(
    x_api_key: str | None = Header(default=None, alias="X-API-Key"),
) -> None:
    configured = (
        settings.service_api_key.get_secret_value()
        if settings.service_api_key is not None
        else None
    )

    if not configured:
        if settings.environment.lower() == "production":
            raise HTTPException(
                status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
                detail="Service API key is not configured.",
            )
        return

    if not x_api_key or not secrets.compare_digest(x_api_key, configured):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid service API key.",
        )
