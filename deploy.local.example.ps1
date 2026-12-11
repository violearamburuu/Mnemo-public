# Copy this file to deploy.local.ps1 (ignored by git) and fill in your server.
# deploy.ps1 loads it; environment variables with the same meaning are used when it is missing.

# SSH target with key auth (no password prompt). Env: MNEMO_DEPLOY_SERVER
$Server = 'user@your-server'

# Folder on the server for compose.yaml, .env, data/ and notes/, relative to the user's home. Env: MNEMO_DEPLOY_DIR
$RemoteDir = 'apps/mnemo'

# URLs printed after a successful deploy. Env: MNEMO_APP_URLS (separated by ;)
$AppUrls = @(
    'https://your-server.your-tailnet.ts.net:8443'
    'http://your-server:8090'
)
