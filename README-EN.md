<div align="center">

<picture>
  <source media="(prefers-color-scheme: light)" srcset="./Resources/Textures/Logo/logo.png">
  <img alt="Ratgore" width="600" src="./Resources/Textures/Logo/logo.png">
</picture>

**Russian-language fork of Space Station 14**

[![GitHub](https://img.shields.io/badge/GitHub-viberat-24292f?style=for-the-badge&logo=github&logoColor=white)](https://github.com/ss14-art/viberat)
[![.NET SDK](https://img.shields.io/badge/.NET%20SDK-10-512bd4?style=for-the-badge&logo=dotnet&logoColor=white)](./global.json)
[![Steam](https://img.shields.io/badge/Steam-SS14-1b2838?style=for-the-badge&logo=steam&logoColor=white)](https://store.steampowered.com/app/1255460/Space_Station_14/)
[![Ask DeepWiki](https://img.shields.io/badge/Ask-Deepwiki-blue?style=for-the-badge&logo=Wikipedia&logoColor=white)](https://deepwiki.com/ss14-art/viberat)

[About](#about) · [Quick start](#quick-start) · [Participation](#participation) · [Developer resources](#developer-resources) · [License](#license) · [Русский](./README.md)

</div>

---

## About

**Ratgore** is a fork of [Space Station 14](https://github.com/space-wizards/space-station-14), a space simulation game built on the Robust Toolbox engine. The project adds unique mechanics, content, and gameplay improvements with a focus on atmosphere and the player experience.

## Quick start

Install [Git](https://git-scm.com/downloads) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) **10.0.100 or newer in the 10.0 line**. The exact version is specified in [`global.json`](./global.json).

**Windows:** PowerShell. **Linux:** [SDK installation](https://learn.microsoft.com/en-us/dotnet/core/install/linux), run the client in a graphical session. **macOS:** [SDK installation](https://learn.microsoft.com/en-us/dotnet/core/install/macos), Arm64 for Apple Silicon or x64 for Intel.

### 1. Download and build

```sh
git clone https://github.com/ss14-art/viberat.git
cd viberat
git submodule update --init --recursive
dotnet build SpaceStation14.slnx -c Tools
```

### 2. Start the server

```sh
dotnet run --project Content.Server/Content.Server.csproj -c Tools
```

### 3. Start the client

Open a second terminal in the `viberat` directory after starting the server.

```sh
dotnet run --project Content.Client/Content.Client.csproj -c Tools -- --connect --connect-address localhost:1212
```

If the client does not connect automatically, wait for the server to start and connect manually to `localhost:1212`.

> [!TIP]
> Local launch uses the `Tools` configuration. If you choose `Debug` or `Release`, use it when building and running both projects.

## Participation

Found a bug or have an idea? [Open an issue](https://github.com/ss14-art/viberat/issues/new/choose). The PR template is available in the [repository](./.github/PULL_REQUEST_TEMPLATE.md).

[Download the SS14 client](https://spacestation14.com/about/download/) · [SS14 documentation](https://docs.spacestation14.io/)

## Developer resources

| Resource | Description |
| --- | --- |
| [GitHub](https://github.com/ss14-art/viberat) | Source code, issues, and PRs. |
| [Launch scripts](./Scripts) | Scripts for Windows and Linux. |

## License

The [AGPL-3.0](./LICENSE/LICENSE-AGPLv3.TXT) and [MIT](./LICENSE/LICENSE-MIT.TXT) license texts are in the LICENSE directory. Project changes after the state at `69746ca5e986ab9d4691aa6562e9b2a99a30c958` are distributed under AGPL-3.0. Code at that state and earlier is distributed under MIT. Original licenses and copyright notices remain in effect. Terms for individual files are specified in REUSE headers or `.license` files.

Most media files are distributed under [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) unless otherwise stated. License and copyright information is recorded in the resource metadata. [Example](https://github.com/space-wizards/space-station-14/blob/master/Resources/Textures/Objects/Tools/crowbar.rsi/meta.json).

[The Contributor License Agreement (CLA)](./CLA.TXT) names stopco.ru as the agreement party. Licensing inquiries: [als@stopco.ru](mailto:als@stopco.ru).

> [!NOTE]
> Some resources use the noncommercial [CC-BY-NC-SA 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) license or similar noncommercial licenses. Before commercial use, review the terms and exclude resources for which you lack the necessary rights.
