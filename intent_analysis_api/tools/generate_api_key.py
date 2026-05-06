#!/usr/bin/env python3
"""
Simple script to generate secure API keys
"""

import secrets
import string

def generate_api_key(length=32):
    """Generate a secure random API key"""
    alphabet = string.ascii_letters + string.digits + '-_'
    api_key = ''.join(secrets.choice(alphabet) for _ in range(length))
    return api_key

if __name__ == "__main__":
    print("API Key Generator")
    print("=" * 20)
    
    # Generate different length keys
    for length in [16, 32, 64]:
        key = generate_api_key(length)
        print(f"Length {length:2d}: {key}")
    
    print("\nRecommendation: Use 32+ character keys for production")
    print("Copy one of the above keys to your .env file:")
    print("API_KEY=<paste-key-here>")