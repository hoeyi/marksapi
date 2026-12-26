#!/usr/bin/env bash
#
# Load NuGet credentials from a .env file into the current shell.
# This script must be sourced: source load-nuget-creds.sh [KEY] [FILE]

#######################################
# Parse the NuGet credential entry and export its username and password.
# Globals:
#   USERNAME (exported)
#   PASSWORD (exported)
# Arguments:
#   $1 - Nuget key to parse. Case sensitive.
#   $2 - Path to the .env file (default: .env)
# Outputs:
#   Writes error messages to stderr.
# Returns:
#   0 on success, 1 if the file is not found, 2 on a parsing error or missing argument.
#######################################
load_nuget_creds() {

  local key=$"NuGetPackageSourceCredentials_${1}"
  local file="${2:-.env}"
  local line
  local value

  [[ -n "${1:-}" ]] || { echo "Missing argument: key name" >&2; return 2; }
  [[ -f "$file" ]] || { echo "File not found: $file" >&2; return 1; }

  while IFS= read -r line || [[ -n "$line" ]]; do
    # Tolerate CRLF line endings.
    line="${line%$'\r'}"
    [[ "$line" == "$key="* ]] || continue

    value="${line#*=}"
    # Strip matching surrounding quotes.
    if [[ "$value" =~ ^\"(.*)\"$ || "$value" =~ ^\'(.*)\'$ ]]; then
      value="${BASH_REMATCH[1]}"
    fi

    [[ "$value" =~ ^Username=([^\;]+)\;Password=(.+)$ ]] || break
    export GITHUB_USER="${BASH_REMATCH[1]}" GITHUB_PAT="${BASH_REMATCH[2]}"
    return 0
  done < "$file"

  echo "Missing or malformed $key in $file" >&2
  return 2
}

load_nuget_creds "$@"