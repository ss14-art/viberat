#!/usr/bin/env bash
# // stopco-edit start
cd -- "$(dirname -- "$0")/../.." || exit 1
# // stopco-edit end
dotnet run --project Content.Server
read -p "Press enter to continue"
