FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY PhilosophersDinner/PhilosophersDinner.csproj ./PhilosophersDinner/
COPY PhilosopherWorker/PhilosopherWorker.csproj ./PhilosopherWorker/

RUN dotnet restore ./PhilosophersDinner/PhilosophersDinner.csproj \
 && dotnet restore ./PhilosopherWorker/PhilosopherWorker.csproj

COPY . .

RUN dotnet publish PhilosopherWorker  -c Release -o /app/out/worker \
 && dotnet publish PhilosophersDinner -c Release -o /app/out/launcher

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app

ARG APP_USER=philosophers
RUN groupadd --system ${APP_USER} \
 && useradd --system --gid ${APP_USER} --create-home ${APP_USER}

RUN apt-get update \
 && apt-get install -y --no-install-recommends wget \
 && rm -rf /var/lib/apt/lists/*

RUN mkdir -p /diag && chown -R ${APP_USER}:${APP_USER} /diag

EXPOSE 9090
EXPOSE 9091

COPY --from=build /app/out/launcher .
COPY --from=build /app/out/worker ./worker/

RUN chown -R ${APP_USER}:${APP_USER} /app

USER ${APP_USER}

ENTRYPOINT ["dotnet", "PhilosophersDinner.dll"]
