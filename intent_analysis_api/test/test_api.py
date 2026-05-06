#!/usr/bin/env python3
"""Pytest verification suite for the Audio Transcription Service API."""

from pathlib import Path

import pytest
import requests


def assert_status(response: requests.Response, expected_status: int) -> None:
    """Assert status code and include useful diagnostics on mismatch."""
    if response.status_code != expected_status:
        pytest.fail(
            "\n".join(
                [
                    f"Expected status {expected_status}, got {response.status_code}",
                    f"URL: {response.request.method} {response.url}",
                    f"Response headers: {dict(response.headers)}",
                    f"Response body: {response.text[:1000]}",
                ]
            )
        )


def test_health_check(base_url: str) -> None:
    """GET /health should return 200 without authentication."""
    response = requests.get(f"{base_url}/health", timeout=30)
    assert_status(response, 200)
    assert response.json()["status"] == "healthy"


def test_audio_upload_success(base_url: str, audio_path: Path, headers: dict[str, str], system_prompt: str) -> None:
    """POST /api/process with valid key, audio, and system_prompt should return 200."""
    with audio_path.open("rb") as audio_file:
        response = requests.post(
            f"{base_url}/api/process",
            files={"audio": audio_file},
            data={"system_prompt": system_prompt},
            headers=headers,
            timeout=120,
        )
    assert_status(response, 200)
    data = response.json()
    assert data["status"] == "success"
    assert "transcription" in data
    assert "analysis" in data


def test_missing_system_prompt_returns_400(base_url: str, audio_path: Path, headers: dict[str, str]) -> None:
    """POST without system_prompt should return 400."""
    with audio_path.open("rb") as audio_file:
        response = requests.post(
            f"{base_url}/api/process",
            files={"audio": audio_file},
            headers=headers,
            timeout=120,
        )
    assert_status(response, 400)


def test_missing_api_key_returns_401(base_url: str, system_prompt: str) -> None:
    """POST without API key should return 401."""
    response = requests.post(
        f"{base_url}/api/process",
        data={"system_prompt": system_prompt},
        timeout=30,
    )
    assert_status(response, 401)


def test_invalid_api_key_returns_403(base_url: str, system_prompt: str) -> None:
    """POST with wrong API key should return 403."""
    response = requests.post(
        f"{base_url}/api/process",
        data={"system_prompt": system_prompt},
        headers={"X-API-Key": "wrong-key"},
        timeout=30,
    )
    assert_status(response, 403)


def test_missing_audio_returns_400(base_url: str, headers: dict[str, str]) -> None:
    """POST without audio file should return 400."""
    response = requests.post(
        f"{base_url}/api/process",
        data={"system_prompt": "Test"},
        headers=headers,
        timeout=30,
    )
    assert_status(response, 400)


def test_unknown_endpoint_returns_404(base_url: str) -> None:
    """GET to non-existent path should return 404."""
    response = requests.get(f"{base_url}/invalid-endpoint", timeout=30)
    assert_status(response, 404)