#!/usr/bin/env bash
# scan-image.sh <image-ref> <out-dir>
#
# Scans a locally built image with Trivy. Writes sbom.json (CycloneDX) and vulnerabilities.txt
# (every finding) to <out-dir>, then fails on a CRITICAL or HIGH vulnerability that has a fix.
#
# Vulnerabilities without a fix don't fail the scan, because nothing can be done about them yet.
# Deliberate exceptions go in ci/.trivyignore: one ID per line, with a comment saying why. The
# reports still list them.
#
# Trivy gets no Docker socket: the image is copied into its container. Copying also works where a
# bind mount would not, because CI jobs on Forgejo are containers next to this one, on the host's
# daemon.
set -euo pipefail

# Pinned by digest, because this container sees every release image. Update by hand.
TRIVY_IMAGE=ghcr.io/aquasecurity/trivy:0.77.0@sha256:6c905f47039ccead7e05e9c452b9a880e02d5a410d7eb6b70fa71fd9f7f54a36

image="${1:?usage: scan-image.sh <image-ref> <out-dir>}"
out="${2:?usage: scan-image.sh <image-ref> <out-dir>}"
summary="${GITHUB_STEP_SUMMARY:-/dev/null}"
ignore_file="$(dirname "${BASH_SOURCE[0]}")/.trivyignore"
mkdir -p "$out"

# Keeps Git Bash on Windows from rewriting the container paths below.
export MSYS_NO_PATHCONV=1

# The named volume keeps the vulnerability database between runs on the same machine.
container=$(docker run --detach --volume trivy-cache:/root/.cache/trivy --entrypoint sleep "$TRIVY_IMAGE" 1800)
trap 'docker rm --force "$container" >/dev/null' EXIT

docker save "$image" | docker exec -i "$container" sh -c 'cat >/tmp/image.tar'
if [ -f "$ignore_file" ]; then
  docker exec -i "$container" sh -c 'cat >/tmp/trivyignore' <"$ignore_file"
else
  docker exec "$container" touch /tmp/trivyignore
fi

scan() {
  docker exec "$container" trivy image --input /tmp/image.tar --quiet "$@"
}

scan --format cyclonedx >"$out/sbom.json"
scan --scanners vuln --format table >"$out/vulnerabilities.txt"

echo "All findings, by target:"
grep -E '^Total: ' "$out/vulnerabilities.txt" || echo "none"

echo "Gate: CRITICAL and HIGH with a fix available"
if scan --scanners vuln --severity CRITICAL,HIGH --ignore-unfixed --ignorefile /tmp/trivyignore \
  --exit-code 1 --format table >"$out/gate.txt"; then
  echo "passed"
  echo "### ✅ Image scan: no fixable CRITICAL or HIGH vulnerabilities" >>"$summary"
else
  cat "$out/gate.txt"
  {
    echo "### ❌ Image scan failed"
    echo '```'
    cat "$out/gate.txt"
    echo '```'
  } >>"$summary"
  echo "::error::the image scan failed; update the base image or package, or add an exception to ci/.trivyignore"
  exit 1
fi
