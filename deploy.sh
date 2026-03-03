#!/bin/bash
set -e  # stop on any error — don't push if build fails, don't deploy if push fails

# ─────────────────────────────────────────────────────────────────────────────
# MarketPal Deploy Script
#
# Usage:
#   ./deploy.sh          deploy both services
#   ./deploy.sh api      deploy API only
#   ./deploy.sh web      deploy web only
#
# Secrets:
#   Copy .env.deploy.example to .env.deploy and fill in real values.
#   .env.deploy is gitignored — never commit real secrets.
# ─────────────────────────────────────────────────────────────────────────────

PROJECT_ID="marketpal-dev"
REGION="us-central1"
REGISTRY="${REGION}-docker.pkg.dev/${PROJECT_ID}"

API_SERVICE="marketpal-api"
WEB_SERVICE="marketpal-web"

API_IMAGE="${REGISTRY}/${API_SERVICE}/${API_SERVICE}:latest"
WEB_IMAGE="${REGISTRY}/${WEB_SERVICE}/${WEB_SERVICE}:latest"

# Resolve paths relative to this script's location
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
API_DIR="${SCRIPT_DIR}"                         # Dockerfile lives at the solution root
WEB_DIR="${SCRIPT_DIR}/../../marketpal-web"     # adjust if your folder structure differs

# ─────────────────────────────────────────────────────────────────────────────
# Load secrets
# ─────────────────────────────────────────────────────────────────────────────

ENV_FILE="${SCRIPT_DIR}/.env.deploy"

if [ ! -f "${ENV_FILE}" ]; then
    echo "❌  Missing .env.deploy"
    echo "    Copy .env.deploy.example to .env.deploy and fill in the values."
    exit 1
fi

# shellcheck source=.env.deploy.example
source "${ENV_FILE}"

# ─────────────────────────────────────────────────────────────────────────────

deploy_api() {
    echo ""
    echo "── API ──────────────────────────────────────────────────────────────"

    echo "▶  Building image..."
    docker build --platform linux/amd64 -t "${API_IMAGE}" "${API_DIR}"

    echo "▶  Pushing to Artifact Registry..."
    docker push "${API_IMAGE}"

    echo "▶  Deploying to Cloud Run..."
    # ^|^ sets | as the delimiter so semicolons inside the connection string are safe
    gcloud run deploy "${API_SERVICE}" \
        --image "${API_IMAGE}" \
        --region "${REGION}" \
        --platform managed \
        --project "${PROJECT_ID}" \
        --update-env-vars "^|^ConnectionStrings__DefaultConnection=${DB_CONNECTION}|Fmp__ApiKey=${FMP_API_KEY}" \
        --add-cloudsql-instances "${CLOUD_SQL_INSTANCE}"
}

deploy_web() {
    echo ""
    echo "── Web ──────────────────────────────────────────────────────────────"

    echo "▶  Building image..."
    docker build --platform linux/amd64 -t "${WEB_IMAGE}" "${WEB_DIR}"

    echo "▶  Pushing to Artifact Registry..."
    docker push "${WEB_IMAGE}"

    echo "▶  Deploying to Cloud Run..."
    gcloud run deploy "${WEB_SERVICE}" \
        --image "${WEB_IMAGE}" \
        --region "${REGION}" \
        --platform managed \
        --project "${PROJECT_ID}"
}

# ─────────────────────────────────────────────────────────────────────────────

TARGET="${1:-both}"

case "${TARGET}" in
    api)  deploy_api ;;
    web)  deploy_web ;;
    both) deploy_api && deploy_web ;;
    *)
        echo "Unknown target: ${TARGET}"
        echo "Usage: ./deploy.sh [api|web|both]"
        exit 1
        ;;
esac

echo ""
echo "✅  Deploy complete"
