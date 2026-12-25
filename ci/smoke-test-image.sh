#!/usr/bin/env bash
# smoke-test-image.sh <image-ref>
#
# Starts the image with an empty data volume and expects the home page and the Blazor script to answer.
# This is the only check of the built image itself: it starts, the migrations apply, Kestrel serves and the
# pages can become interactive. Without the script every page still renders, but no form or button works.
set -euo pipefail

CURL_IMAGE=curlimages/curl:8.24.0
TIMEOUT=60

image="${1:?usage: smoke-test-image.sh <image-ref>}"

container=$(docker run --detach "$image")
# --volumes also removes the anonymous /data volume.
trap 'docker rm --force --volumes "$container" >/dev/null' EXIT

fail() {
  echo "::error::smoke test failed: $1"
  docker logs --tail 40 "$container" 2>&1
  exit 1
}

# probe <path> prints the HTTP status. It shares the app's network namespace, so no published port is needed.
probe() {
  docker run --rm --network "container:$container" "$CURL_IMAGE" \
    --silent --output /dev/null --write-out '%{http_code}' --max-time 5 "http://127.0.0.1:8080$1" 2>/dev/null || true
}

docker pull --quiet "$CURL_IMAGE" >/dev/null
deadline=$((SECONDS + TIMEOUT))
while [ "$SECONDS" -lt "$deadline" ]; do
  [ "$(docker inspect --format '{{.State.Running}}' "$container")" = true ] || fail "the container exited"
  code=$(probe /)
  case "$code" in
    200)
      script_code=$(probe /_framework/blazor.web.js)
      [ "$script_code" = 200 ] || fail "the Blazor script answered ${script_code:-nothing}"
      echo "smoke test passed: the home page and the Blazor script answered 200"
      exit 0
      ;;
    "" | 000) sleep 1 ;;
    *) fail "the home page answered $code" ;;
  esac
done
fail "no answer within ${TIMEOUT}s"
