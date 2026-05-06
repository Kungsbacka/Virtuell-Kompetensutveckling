import os
import time
from openai import AzureOpenAI
from dotenv import load_dotenv

# Load environment variables once at module import
load_dotenv()

# Initialize client once at module level (reused across requests)
subscription_key = os.getenv("OPENAI_KEY")
endpoint = os.getenv("OPENAI_ENDPOINT")
model_name = os.getenv("OPENAI_MODEL_NAME", "gpt-4.1-mini")
deployment = os.getenv("OPENAI_DEPLOYMENT_NAME", "gpt-4.1-mini")
api_version = "2024-12-01-preview"

# Validate required environment variables
_missing = [v for v in ['OPENAI_KEY', 'OPENAI_ENDPOINT'] if not os.getenv(v)]
if _missing:
    raise EnvironmentError(f"Missing required environment variables: {', '.join(_missing)}")

# Create a single, reusable client instance
client = AzureOpenAI(
    api_version=api_version,
    azure_endpoint=endpoint,
    api_key=subscription_key,
)

def get_intent_from_text(transcribed_text, system_prompt):
    """
    Get intent from transcribed text using Azure OpenAI.
    
    Args:
        transcribed_text (str): The text to analyze for intent
        system_prompt (str): System prompt for the AI (required)
    """
    start_time = time.time()
    
    if not system_prompt:
        raise ValueError("system_prompt is required and cannot be empty")
    
    response = client.chat.completions.create(
        messages=[
            {
                "role": "system",
                "content": system_prompt,
            },
            {
                "role": "user",
                "content": transcribed_text,
            }
        ],
        max_completion_tokens=13107,
        temperature=0,
        top_p=1.0,
        frequency_penalty=0.0,
        presence_penalty=0.0,
        model=deployment
    )
    
    duration = time.time() - start_time
    print(f"Request Duration: {duration:.3f} seconds")
    
    return response.choices[0].message.content.strip()



