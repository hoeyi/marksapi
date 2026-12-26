#!/usr/bin/env bash
#
# Run the docker compose build with appropriate prerequisites.

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)" || exit 1

# source the environment variables bound to build secrets, then build the image
source "$script_dir/load_nuget_creds.sh" github ${HOME}/.docker-env/nuget.env && \
    docker compose -f "$script_dir/docker-compose.yml" build marksapi
