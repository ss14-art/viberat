bounty-console-menu-title = Консоль запросов
bounty-console-label-button-text = Распечатать этикетку
bounty-console-skip-button-text = Пропустить
bounty-console-time-label = Время: [color=orange]{ $time }[/color]
bounty-console-reward-label = Награда: [color=limegreen]${ $reward }[/color]
bounty-console-manifest-label = Манифест: [color=orange]{ $item }[/color]
bounty-console-manifest-entry =
    { $amount ->
        [1] { $item }
       *[other] { $item } x{ $amount }
    }
bounty-console-manifest-reward = Награда: ${ $reward }
bounty-console-description-label = [color=gray]{ $description }[/color]
bounty-console-claim-button-text = Претензия
bounty-console-claimed-by-none = Ни одного
bounty-console-claimed-by-unknown = неизвестный
bounty-console-claimed-by-label = Заявитель: {$claimers}
bounty-console-status-label = Status: {$status ->
        [OnShuttle] [color=limegreen]На шаттле[/color]
        [Waiting] Ждать
        [Undelivered] [color=orange]непоставленный[/color]
        *[other] {$status}
    }
bounty-console-status = {$status ->
        [OnShuttle] На шаттле
        [Waiting] Ждать
        [Undelivered] непоставленный
        *[other] {$status}
    }
bounty-console-status-tooltip = {$status ->
    [OnShuttle] This bounty is on the shuttle, ready to be delivered to the trade station.
    [Waiting] This bounty is waiting to be fulfilled.
    [Undelivered] This bounty has not yet been sent out for fulfilment.
    *[other] {$status}
    }
bounty-console-id-label = ID №{ $id }
bounty-console-flavor-left = Запросы, полученные от местных недобросовестных торговцев.
bounty-console-flavor-right = v1.4
bounty-manifest-header = [font size=14][bold]Официальный манифест запроса[/bold] (ID#{ $id })[/font]
bounty-manifest-list-start = Манифест:
bounty-console-tab-available-label = Доступные
bounty-console-tab-history-label = История
bounty-console-history-empty-label = История запросов не найдена
bounty-console-history-notice-completed-label = [color=limegreen]Выполнено[/color]
bounty-console-history-notice-skipped-label = [color=red]Пропущено[/color] { $id }
