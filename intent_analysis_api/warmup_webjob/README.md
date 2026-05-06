# Warmup WebJob

Azure WebJob that runs inside the App Service to keep the Speech Service resource warm. It sends a silent audio sample every 30 minutes to prevent the resource from going idle.

## Files

| File | Description |
|------|-------------|
| `warmup.py` | Sends a 1-second silent WAV to the Speech Service endpoint |
| `settings.job` | Cron schedule configuration (`0 */30 * * * *` = every 30 minutes) |
| `requirements.txt` | Python dependencies for the WebJob |

## How It Works

1. Generates a 1-second silent WAV file in memory
2. Sends it to the Azure Speech Service Fast Transcription API
3. Logs the result (success/failure)
4. Repeats every 30 minutes via the cron schedule

## Deployment

WebJobs are deployed manually through the Azure Portal:

1. Install dependencies locally into this folder:
   ```bash
   cd warmup_webjob
   pip install -r requirements.txt -t .
   ```
2. Zip the entire `warmup_webjob` folder (including installed packages)
3. In the Azure Portal, navigate to **App Service → Settings → WebJobs**
4. Click **Add** → name the job → upload the zip → select **Triggered** type → set the cron schedule
5. Click **Create**
6. Verify by checking the WebJob logs after the first scheduled run

## Environment Variables

The WebJob reads from the App Service's environment (set automatically by the Bicep deployment):

| Variable | Description |
|----------|-------------|
| `SPEECH_KEY` | Azure Speech Service key |
| `SPEECH_REGION` | Azure Speech Service region |
