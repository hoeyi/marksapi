# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for layer caching
# Since context is /src, we copy from cli/*.csproj
COPY ./cli/*.csproj ./cli/

# Copy all project files (handles nested .csproj files)
COPY ./cli ./cli
COPY ./nuget.config ./cli
COPY ./lib ./lib

# Set working directory to the project root for publishing
WORKDIR /src/cli

# Uncomment to verify secret mounting if troubleshooting an image.
# RUN --mount=type=secret,id=NuGetPackageSourceCredentials_github,target=/run/secrets/NuGetPackageSourceCredentials_github \
#     cat /run/secrets/NuGetPackageSourceCredentials_github

# Restore dependencies. Requires NuGetPackageSourceCredentials_github be defined as 
# environment variable for the build process.
# See https://learn.microsoft.com/en-us/nuget/consume-packages/consuming-packages-authenticated-feeds#credentials-in-environment-variables.
RUN --mount=type=secret,id=NuGetPackageSourceCredentials_github,\
    env=NuGetPackageSourceCredentials_github,required=true \
    # Restore the project name the project and nuget.config file explicitly.
    dotnet restore marksapi.csproj --no-cache -v normal --configfile ./nuget.config

# Publish the application
# -p IncludeSourceRevision=true approach to commit tagging likely
# does not work because git directory is in parent.
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Final Runtime Image
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

WORKDIR /app
ENV PATH="$PATH:/app"

# Copy the published output from the build stage
COPY --from=build /app/publish .

# Add execute permission to the app.
RUN chmod +x /app/marksapi

# No ENTRYPOINT defined; container runs interactively
# Example usage: docker run -it <image-name> bash
# Within container:
# ```bash
# $ marksapi --version
# ```