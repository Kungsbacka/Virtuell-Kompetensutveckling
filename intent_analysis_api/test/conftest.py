#!/usr/bin/env python3
"""Shared pytest configuration for API verification tests."""

from __future__ import annotations

import os
import sys
from pathlib import Path

import pytest
from dotenv import load_dotenv


TEST_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = TEST_DIR.parent
AUDIO_FILE = TEST_DIR / "test_audio.wav"

SYSTEM_PROMPT = (
    "Du ar en elev pa en skola. Din uppgift ar att forsta lararens mening "
    "och identifiera vilket av foljande intents som bast beskriver inneborden "
    "av vad lararen sager. Du ska endast svara med en enda intent-nyckel.\n\n"
    "Tillatna intents:\n"
    "greet, whats_happening, how_can_i_help, what_are_you_doing, "
    "quiet, stop_it, time_request, unknown"
)

TARGET_ENV_VAR_MAP = {
    "local": None,
    "staging": "STAGING_API_BASE_URL",
    "production": "PRODUCTION_API_BASE_URL",
}


if not load_dotenv(PROJECT_ROOT / ".env", override=True):
    print("Warning: .env file not found. Make sure to create one according to .env.example")
    sys.exit(1)


def pytest_addoption(parser: pytest.Parser) -> None:
    parser.addoption(
        "--target",
        action="store",
        default="local",
        choices=sorted(TARGET_ENV_VAR_MAP),
        help="Target environment to test: local, staging, or production.",
    )
    parser.addoption(
        "--base-url",
        action="store",
        default=None,
        help="Optional explicit base URL override for the target environment.",
    )


@pytest.fixture(scope="session")
def target(request: pytest.FixtureRequest) -> str:
    return request.config.getoption("target")


@pytest.fixture(scope="session")
def base_url(request: pytest.FixtureRequest, target: str) -> str:
    explicit_base_url = request.config.getoption("base_url")
    if explicit_base_url:
        return explicit_base_url.rstrip("/")

    if target == "local":
        return "http://localhost:8080"

    env_var_name = TARGET_ENV_VAR_MAP[target]
    base_url_value = os.environ.get(env_var_name or "")
    if not base_url_value:
        pytest.fail(
            f"{env_var_name} not set. Define it in .env or pass --base-url for the {target} target."
        )
    return base_url_value.rstrip("/")


@pytest.fixture(scope="session")
def api_key() -> str:
    value = os.environ.get("API_KEY")
    if not value:
        pytest.fail("API_KEY not set. Copy .env.example to .env and fill in values.")
    return value


@pytest.fixture(scope="session")
def headers(api_key: str) -> dict[str, str]:
    return {"X-API-Key": api_key}


@pytest.fixture(scope="session")
def audio_path() -> Path:
    if not AUDIO_FILE.exists():
        pytest.skip(f"Test audio file not found: {AUDIO_FILE}")
    return AUDIO_FILE


@pytest.fixture(scope="session")
def system_prompt() -> str:
    return SYSTEM_PROMPT