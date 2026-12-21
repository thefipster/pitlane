#!/usr/bin/env bash
# build-image.sh <image-ref> <version> <revision>
#
# Builds the container image into the local Docker daemon. The version and commit end up in the
# assembly's informational version and in the image labels.
set -euo pipefail

image="${1:?usage: build-image.sh <image-ref> <version> <revision>}"
version="${2:?usage: build-image.sh <image-ref> <version> <revision>}"
revision="${3:?usage: build-image.sh <image-ref> <version> <revision>}"

# --pull: a stale cached base image would bring back vulnerabilities that are already fixed.
docker build --pull \
  --build-arg "VERSION=$version" \
  --build-arg "REVISION=$revision" \
  --label "org.opencontainers.image.title=Pitlane" \
  --label "org.opencontainers.image.source=https://github.com/thefipster/pitlane" \
  --label "org.opencontainers.image.version=$version" \
  --label "org.opencontainers.image.revision=$revision" \
  --tag "$image" \
  .
