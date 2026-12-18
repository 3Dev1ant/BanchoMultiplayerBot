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

Unofficial pre-compiled release of [matte-ek/BanchoMultiplayerBot](https://github.com) bundled with the [BanchoMultiplayerBot.Web](https://github.com) frontend into a single executable.

### What's changed in this build:
- **Single-process hosting:** The Blazor WebAssembly frontend is served directly by the backend on `http://localhost:5000` (no separate web server needed).
- **Working Lobby Configuration:** Added missing `/api/behavior/{lobbyId}/{name}` endpoints and fixed UI data bindings & the **Save** button on `/lobby/{id}/configure`.
- **Included Database Schema:** Added `init_database.sql` so you don't need `.NET SDK` or `dotnet-ef` to set up PostgreSQL.

---

### Requirements
1. **Windows x64** with [.NET 9.0 ASP.NET Core Runtime](https://microsoft.com) installed.
2. **PostgreSQL** (with **pgAdmin 4** or `psql`).

---

### Setup & Launch Guide

#### 1. Database Setup (PostgreSQL)
1. Open **pgAdmin 4** and create a new empty database named `banchobot`.
2. Open **Query Tool** for the `banchobot` database, load `init_database.sql` from the archive, and execute it (`F5`) to create all required tables.

#### 2. osu! API & IRC Credentials
1. Go to your [osu! Account Settings](https://ppy.sh):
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
