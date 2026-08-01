#!/bin/sh
set -eu

# Replace runtime API URL placeholder in the built frontend.
API_URL="${VITE_API_URL:-}"
HTML_INDEX="/usr/share/nginx/html/index.html"

if [ -f "$HTML_INDEX" ]; then
  # Use a delimiter that is unlikely to appear in URLs.
  # Note: placeholder token is intentionally unescaped in the template index.html.
  sed -i "s|__VITE_API_URL__|$API_URL|g" "$HTML_INDEX"
fi

exec nginx -g "daemon off;"
