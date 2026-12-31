<!-- // stopco-edit start -->
<div align="center">

<picture>
  <source media="(prefers-color-scheme: light)" srcset="https://github.com/user-attachments/assets/7d7a022a-497e-4c76-82ef-a5dbd9610e07">
  <img alt="Ratgore" width="250" src="https://github.com/user-attachments/assets/9aa757a9-a2fb-4228-b139-ba4ca4701205">
</picture>

**Русскоязычный форк Space Station 14**

[![GitHub](https://img.shields.io/badge/GitHub-viberat-24292f?style=for-the-badge&logo=github&logoColor=white)](https://github.com/ss14-art/viberat)
[![.NET SDK](https://img.shields.io/badge/.NET%20SDK-10-512bd4?style=for-the-badge&logo=dotnet&logoColor=white)](./global.json)
[![Steam](https://img.shields.io/badge/Steam-SS14-1b2838?style=for-the-badge&logo=steam&logoColor=white)](https://store.steampowered.com/app/1255460/Space_Station_14/)
[![Ask DeepWiki](https://img.shields.io/badge/Ask-Deepwiki-blue?style=for-the-badge&logo=Wikipedia&logoColor=white)](https://deepwiki.com/ss14-art/viberat)

[О проекте](#о-проекте) · [Быстрый старт](#быстрый-старт) · [Участие](#участие) · [Ресурсы для разработчиков](#ресурсы-для-разработчиков) · [Лицензия](#лицензия) · [English](./README-EN.md)

</div>

---

## О проекте

**Ratgore** - это форк [Space Station 14](https://github.com/space-wizards/space-station-14), космического симулятора на движке Robust Toolbox. Проект добавляет уникальные механики, контент и улучшения геймплея с фокусом на атмосферу и уникальный игровой опыт.

## Быстрый старт

Нужны [Git](https://git-scm.com/downloads) и [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) версии **10.0.100 или новее в линейке 10.0**. Точная версия указана в [`global.json`](./global.json).

**Windows:** PowerShell. **Linux:** [установка SDK](https://learn.microsoft.com/en-us/dotnet/core/install/linux), клиент запускайте в графическом сеансе. **macOS:** [установка SDK](https://learn.microsoft.com/en-us/dotnet/core/install/macos), Arm64 для Apple Silicon или x64 для Intel.

### 1. Скачать и собрать

```sh
git clone https://github.com/ss14-art/viberat.git
cd viberat
git submodule update --init --recursive
dotnet build SpaceStation14.slnx -c Tools
```

### 2. Запустить сервер

```sh
dotnet run --project Content.Server/Content.Server.csproj -c Tools
```

### 3. Запустить клиент

Откройте второй терминал в папке `viberat` после запуска сервера.

```sh
dotnet run --project Content.Client/Content.Client.csproj -c Tools -- --connect --connect-address localhost:1212
```

Если клиент не подключился автоматически, дождитесь запуска сервера и подключитесь вручную к `localhost:1212`.

> [!TIP]
> Для локального запуска используется конфигурация `Tools`. Если выбираете `Debug` или `Release`, укажите её и при сборке, и при запуске обоих проектов.

## Участие

Нашли баг или хотите предложить идею? [Откройте задачу](https://github.com/ss14-art/viberat/issues/new/choose). Шаблон PR доступен в [репозитории](./.github/PULL_REQUEST_TEMPLATE.md).

[Скачать клиент SS14](https://spacestation14.com/about/download/) · [Документация SS14](https://docs.spacestation14.io/)

## Ресурсы для разработчиков

| Ресурс | Описание |
| --- | --- |
| [GitHub](https://github.com/ss14-art/viberat) | Исходный код, задачи и PR. |
| [Скрипты запуска](./Scripts) | Скрипты для Windows и Linux. |

## Лицензия

Тексты [AGPL-3.0](./LICENSE/LICENSE-AGPLv3.TXT) и [MIT](./LICENSE/LICENSE-MIT.TXT) находятся в папке LICENSE. Изменения проекта после состояния `69746ca5e986ab9d4691aa6562e9b2a99a30c958` распространяются по AGPL-3.0. Код в этом состоянии и до него распространяется по MIT. Исходные лицензии и уведомления об авторских правах сохраняют силу. Условия для отдельных файлов указаны в заголовках по спецификации REUSE или в файлах `.license`.

Большинство медиафайлов распространяется по лицензии [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), если не указано иное. Лицензия и сведения об авторских правах указаны в метаданных ресурса. [Пример](https://github.com/space-wizards/space-station-14/blob/master/Resources/Textures/Objects/Tools/crowbar.rsi/meta.json).

В [лицензионном соглашении с участниками (CLA)](./CLA.TXT) стороной соглашения указан stopco.ru. Вопросы по лицензированию: [als@stopco.ru](mailto:als@stopco.ru).

> [!NOTE]
> Некоторые ресурсы распространяются по некоммерческой лицензии [CC-BY-NC-SA 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) или аналогичным некоммерческим лицензиям. Перед коммерческим использованием проверьте условия и исключите ресурсы, на которые у вас нет необходимых прав.
<!-- // stopco-edit end -->
