# The images of the agents. One program, two sizes:
#   slim  for agents that only read and write files
#   full  for agents that also build and test the product: .NET, Node, Python and a browser
# Foundry runs linux/amd64 and expects the port 8088.

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Factory.Core/Factory.Core.csproj src/Factory.Core/packages.lock.json src/Factory.Core/
COPY src/Factory.Host/Factory.Host.csproj src/Factory.Host/packages.lock.json src/Factory.Host/
RUN dotnet restore src/Factory.Host --locked-mode
COPY src/Factory.Core src/Factory.Core
COPY src/Factory.Host src/Factory.Host
RUN dotnet publish src/Factory.Host --no-restore --configuration Release --output /out

# What an agent is allowed to know and to do. It is part of the image, so an agent cannot change it.
FROM scratch AS rules
COPY agents /agents
COPY skills /skills
COPY line.yml /line.yml
COPY template/factory/ownership.yml /ownership.yml

# uv installs the Python version and the packages that the scripts of the gates need, in both images.
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS uv
RUN apt-get update && apt-get install --yes --no-install-recommends python3-venv \
    && python3 -m venv /tmp/uv && /tmp/uv/bin/pip install --no-cache-dir uv==0.14.0 && cp /tmp/uv/bin/uv /uv

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS slim
COPY --from=uv /uv /usr/local/bin/uv
COPY template/factory/requirements.txt /tmp/requirements.txt
RUN apt-get update && apt-get install --yes --no-install-recommends git ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && export UV_PYTHON_INSTALL_DIR=/opt/python \
    && uv venv --python 3.13 /opt/factory \
    && uv pip install --python /opt/factory --no-cache --require-hashes -r /tmp/requirements.txt \
    && rm /tmp/requirements.txt /usr/local/bin/uv \
    && useradd --create-home --uid 10001 factory
COPY --from=rules / /app/factory
COPY --from=build /out /app
ENV PATH=/opt/factory/bin:$PATH FACTORY_PYTHON=/opt/factory/bin/python ASPNETCORE_HTTP_PORTS=8088
USER factory
WORKDIR /home/factory
EXPOSE 8088
ENTRYPOINT ["dotnet", "/app/Factory.Host.dll"]

# The version has to match @playwright/test in template/src/e2e/package.json.
FROM mcr.microsoft.com/playwright:v1.63.0-noble AS full
COPY --from=build /usr/share/dotnet /usr/share/dotnet
COPY --from=uv /uv /usr/local/bin/uv
COPY template/factory/requirements-dev.txt /tmp/requirements.txt
RUN ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet \
    && export UV_PYTHON_INSTALL_DIR=/opt/python \
    && uv venv --python 3.13 /opt/factory \
    && uv pip install --python /opt/factory --no-cache --require-hashes -r /tmp/requirements.txt \
    && rm /tmp/requirements.txt \
    && useradd --create-home --uid 10001 factory
COPY --from=rules / /app/factory
COPY --from=build /out /app
ENV PATH=/opt/factory/bin:$PATH FACTORY_PYTHON=/opt/factory/bin/python ASPNETCORE_HTTP_PORTS=8088 \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright DOTNET_CLI_TELEMETRY_OPTOUT=1
USER factory
WORKDIR /home/factory
EXPOSE 8088
ENTRYPOINT ["dotnet", "/app/Factory.Host.dll"]
