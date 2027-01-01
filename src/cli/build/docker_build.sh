#!/usr/bin/env bash
#
# Run the docker compose build with appropriate prerequisites.

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)" || exit 1

# Source the NuGet credentials into env variables then run docker build.
source ~/.docker-env/nuget.env && 
    docker compose -f "$script_dir/docker-compose.yml" build marksapi
