
from flask import Flask, request, jsonify
from flask_cors import CORS
import logging
import os
from functools import wraps

# Optional: Load local .env (only for local development)
try:
    from dotenv import load_dotenv
    load_dotenv()
except ImportError:
    pass

# Import your custom modules
try:
    from process_speech_via_restapi import transcribe_audio_file
    from process_intent import get_intent_from_text
except ImportError as e:
    raise ImportError(f"Missing module: {e}. Ensure all modules are deployed!")

# Initialize Flask app
app = Flask(__name__)
CORS(app)

# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(levelname)s - %(message)s'
)
logger = logging.getLogger(__name__)

# Environment variables
API_KEY = os.environ.get('API_KEY')
SPEECH_KEY = os.environ.get('SPEECH_KEY')
SPEECH_REGION = os.environ.get('SPEECH_REGION')

# Validate environment variables
missing_env = []
for var_name, value in [('API_KEY', API_KEY), ('SPEECH_KEY', SPEECH_KEY), ('SPEECH_REGION', SPEECH_REGION)]:
    if not value:
        missing_env.append(var_name)

if missing_env:
    logger.error(f"Missing environment variables: {', '.join(missing_env)}")
    raise EnvironmentError("Required environment variables not set.")

# API key decorator
def require_api_key(f):
    @wraps(f)
    def decorated_function(*args, **kwargs):
        api_key = request.headers.get('X-API-Key') or request.headers.get('Authorization')
        if not api_key:
            return jsonify({'error': 'API key required', 'status': 'error'}), 401
        if api_key.startswith('Bearer '):
            api_key = api_key[7:]
        if api_key != API_KEY:
            return jsonify({'error': 'Invalid API key', 'status': 'error'}), 403
        return f(*args, **kwargs)
    return decorated_function

# Health check endpoint
@app.route('/health', methods=['GET'])
def health_check():
    return jsonify({'status': 'healthy', 'message': 'Service is running'}), 200

# Main API endpoint
@app.route('/api/process', methods=['POST'])
@require_api_key
def process_request():
    """
    Main endpoint to accept audio files and return transcription
    Expects an audio file in the request and optionally a system_prompt
    """
    try:
        # Check if an audio file was uploaded
        if 'audio' not in request.files:
            return jsonify({
                'error': 'No audio file provided',
                'status': 'error',
                'message': 'Please upload an audio file with key "audio"'
            }), 400
        
        audio_file = request.files['audio']
        
        if audio_file.filename == '':
            return jsonify({
                'error': 'Empty filename',
                'status': 'error',
                'message': 'The uploaded file has no filename'
            }), 400
        
        # Extract mandatory system_prompt from form data
        system_prompt = request.form.get('system_prompt', None)
        if not system_prompt:
            return jsonify({
                'error': 'Missing system_prompt',
                'status': 'error',
                'message': 'system_prompt is required in form data'
            }), 400
        
        logger.info(f"Using system prompt: {system_prompt[:100]}...")  # Log first 100 chars
        logger.info(f"Received audio file: {audio_file.filename}")
        
        # Pass the file stream directly - no disk I/O needed!
        transcription_result = transcribe_audio_file(SPEECH_KEY, SPEECH_REGION, audio_file.stream)
        
        # Debug logging to see what we're getting back
        logger.info(f"Transcription result: {transcription_result}")
        
        transcribed_text = transcription_result.get('text', '')
        logger.info(f"Extracted text: '{transcribed_text}'")

        analysis = get_intent_from_text(transcribed_text, system_prompt)

        # Build response with transcription metadata
        response = {
            'status': 'success',
            'filename': audio_file.filename,
            'transcription': transcribed_text,
            'analysis': analysis
        }
        
        # Add transcription metadata and any warnings/errors
        if not transcription_result.get('success', False):
            response['warning'] = 'Transcription may have issues'
            if 'error' in transcription_result:
                response['transcription_error'] = transcription_result['error']
        
        logger.info(f"Transcription completed successfully")
        return jsonify(response), 200
        
    except Exception as e:
        logger.error(f"Error processing audio: {e}")
        return jsonify({'error': str(e), 'status': 'error'}), 500

# Error handlers
@app.errorhandler(404)
def not_found(e):
    return jsonify({'error': 'Endpoint not found', 'status': 'error'}), 404

@app.errorhandler(405)
def method_not_allowed(e):
    return jsonify({'error': 'Method not allowed', 'status': 'error'}), 405

@app.errorhandler(500)
def internal_error(e):
    logger.error(f"Internal server error: {e}")
    return jsonify({'error': 'Internal server error', 'status': 'error'}), 500

# Run app locally for development
if __name__ == '__main__':
    port = int(os.environ.get('PORT', 8080))
    debug = os.environ.get('FLASK_ENV', '') != 'production'
    app.run(debug=debug, host='0.0.0.0', port=port)

