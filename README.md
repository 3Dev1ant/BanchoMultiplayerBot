# Bancho Multiplayer Bot

Multiplayer bot for osu! written in C#, powered by [BanchoSharp](https://github.com/hburn7/BanchoSharp)

## Introduction

This bot provides auto host rotate functionality in osu! lobbies, of which I personally run 4. I started running a few lobbies back
in 2022 with other osu! bots, but wasn't happy with the features provided, thus BanchoMultiplayerBot was created.

## Libraries

* [BanchoSharp](https://github.com/hburn7/BanchoSharp) by [hburn7 (Stage)](https://github.com/hburn7) - Bancho client library used to interact with bancho
* [osu.NET](https://github.com/minisbett/osu.NET) by [minisbett](https://github.com/minisbett) - osu!api library used to interact with the osu!api
* [rosu-pp](https://github.com/MaxOhn/rosu-pp) by [MaxOhn](https://github.com/MaxOhn) - Performance point calculating library used to calculate performance points

(And also the "bigger" ones such as the ASP.NET stack, SeriLog, EntityFrameworkCore, Newtonsoft.Json, Moq, prometheus-net)

## Additional Thanks
[hburn7 (Stage)](https://github.com/hburn7) for BanchoSharp and other help

[iWeeti](https://github.com/iWeeti) for a [very nice statistics website](https://github.com/iWeeti/weetisoft-osu) built for the bot

[bitknox](https://github.com/bitknox) for giving me cool ideas for the project and additional help


## BanchoMultiplayerBot v2.0.0 (All-in-One Windows x64 Build)

Unofficial pre-compiled release of [matte-ek/BanchoMultiplayerBot](https://github.com/matte-ek/BanchoMultiplayerBot) bundled with the [BanchoMultiplayerBot.Web](https://github.com/matte-ek/BanchoMultiplayerBot.Web) frontend into a single executable.

### What's changed in this build:
- **Single-process hosting:** The Blazor WebAssembly frontend is served directly by the backend on `http://localhost:5000` (no separate web server needed).
- **Working Lobby Configuration:** Added missing `/api/behavior/{lobbyId}/{name}` endpoints and fixed UI data bindings & the **Save** button on `/lobby/{id}/configure`.
- **Included Database Schema:** Added `init_database.sql` so you don't need `.NET SDK` or `dotnet-ef` to set up PostgreSQL.

---

### Requirements
1. **Windows x64** with [.NET 9.0 ASP.NET Core Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) installed.
2. **PostgreSQL** (with **pgAdmin 4** or `psql`).

---

### Setup & Launch Guide

#### 1. Database Setup (PostgreSQL)
1. Open **pgAdmin 4** and create a new empty database named `banchobot`.
2. Open **Query Tool** for the `banchobot` database, load `init_database.sql` from the archive, and execute it (`F5`) to create all required tables.

#### 2. osu! API & IRC Credentials
1. Go to your [osu! Account Settings](https://osu.ppy.sh/home/account/edit):
   - Scroll to **Legacy IRC** and copy your IRC username and password.
   - Scroll to **OAuth** → click **New OAuth Application**, set **Application Callback URL** to:
     `http://localhost:5000/api/auth/osu-callback`
   - Copy the **Client ID** and **Client Secret**.
2. Open `appsettings.json` in the bot folder and fill in your PostgreSQL password, osu! IRC credentials, and OAuth keys.

#### 3. First Run & Admin Access
1. Run `BanchoMultiplayerBot.Host.WebApi.exe`.
2. Open `http://localhost:5000` in your browser and log in with osu!. *(On the first login attempt, access will be denied because your account is not marked as an administrator yet).*
3. Open **pgAdmin 4** → `banchobot` → `Schemas` → `public` → `Tables` → `Users` → **View/Edit Data** → **All Rows**.
4. Find your username, set `Administrator` to **`true`**, and save changes (`F6`).
5. Refresh `http://localhost:5000` and log in again.

> **Note:** After changing behavior settings (like star rating limits) on the web UI and clicking **Save**, restart `BanchoMultiplayerBot.Host.WebApi.exe` so the active lobby reloads the new rules.


---

---

## Build from Source

If you want to compile the project from scratch, note that `BanchoMultiplayerBot` references local builds of forked dependencies (`..\..\forks\...`).

### 1. Folder Structure & Dependencies

Create a working directory (e.g. `Projects\`) with a `forks\` subfolder alongside the main repositories:

```text
Projects/
├── forks/
│   ├── osu.NET/
│   └── BanchoSharp/
├── BanchoMultiplayerBot/
└── BanchoMultiplayerBot.Web/
```

#### 1.1 Clone and build `osu.NET` from matte-ek's fork (`master` branch, `net9.0`)

```powershell
mkdir forks && cd forks
git clone https://github.com/matte-ek/osu.NET.git
dotnet build .\osu.NET\osu.NET\osu.NET.csproj -c Release -f net9.0
```

#### 1.2 Clone and build `BanchoSharp` from matte-ek's fork (`bancho-multiplayer-bot` branch, `net8.0`)

> **Important:** You must switch to the `bancho-multiplayer-bot` branch (which adds `TcpClient` support) and set `<TargetFramework>net8.0</TargetFramework>` in `BanchoSharp.csproj` before building.

```powershell
git clone https://github.com/matte-ek/BanchoSharp.git
cd BanchoSharp
git checkout bancho-multiplayer-bot
(Get-Content .\BanchoSharp\BanchoSharp.csproj) -replace 'net6.0', 'net8.0' | Set-Content .\BanchoSharp\BanchoSharp.csproj
dotnet build .\BanchoSharp\BanchoSharp.csproj -c Release
```

### 2. Build Backend (`BanchoMultiplayerBot.Host.WebApi`)

```powershell
cd ..\..\BanchoMultiplayerBot
dotnet publish .\BanchoMultiplayerBot.Host.WebApi\BanchoMultiplayerBot.Host.WebApi.csproj -c Release -o ".\ReleaseBuild"
```

### 3. Build Frontend (`BanchoMultiplayerBot.Web`) & Bundle

1. Install the WebAssembly workload (once):

```powershell
dotnet workload install wasm-tools
```

2. Publish the frontend and copy its `wwwroot` into the backend folder:

```powershell
cd ..\BanchoMultiplayerBot.Web
dotnet publish .\BanchoMultiplayerBot.Web\BanchoMultiplayerBot.Web.csproj -c Release -o ".\WebBuild"

Copy-Item -Recurse -Force ".\WebBuild\wwwroot" "..\BanchoMultiplayerBot\ReleaseBuild\wwwroot"
Set-Content "..\BanchoMultiplayerBot\ReleaseBuild\wwwroot\appsettings.json" '{"BackendUrl": "http://localhost:5000"}'
Remove-Item "..\BanchoMultiplayerBot\ReleaseBuild\wwwroot\appsettings.json.gz" -ErrorAction SilentlyContinue
Remove-Item "..\BanchoMultiplayerBot\ReleaseBuild\wwwroot\appsettings.json.br" -ErrorAction SilentlyContinue
```

### 4. Build Performance Points Service matte-ek's fork (`rosu-pp`)

Requires [Rust](https://rustup.rs) installed:

```powershell
cd ..
git clone https://github.com/matte-ek/performance-points-service
cd performance-points-service
```
To use the latest PP calculation algorithm, open Cargo.toml inside `performance-points-service\` and update rosu-pp under [dependencies] to:
```toml
rosu-pp = { git = "https://github.com/MaxOhn/rosu-pp", branch = "pp-update" }
```
Then build and copy the executable:
```powershell
cargo build --release
Copy-Item ".\target\release\performance-points-service.exe" "..\BanchoMultiplayerBot\ReleaseBuild\performance-points-service.exe"
```

### 5. Generate Database Migration Script

```powershell
cd ..\BanchoMultiplayerBot
dotnet tool install --global dotnet-ef --version 9.*
dotnet ef migrations script --project BanchoMultiplayerBot.Database --startup-project BanchoMultiplayerBot.Host.WebApi --output ".\ReleaseBuild\init_database.sql"
```
