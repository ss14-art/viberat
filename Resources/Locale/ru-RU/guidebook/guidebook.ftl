guidebook-window-title = Руководство
guidebook-placeholder-text = Выберите запись.
guidebook-placeholder-text-2 = Если вы новичок, откройте раздел «Впервые в игре?»
guidebook-filter-placeholder-text = Фильтр
guidebook-toc-header = Таблица содержимого
guidebook-history-back = ◀
guidebook-history-back-tooltip = Назад
guidebook-history-forward = ▶
guidebook-history-forward-tooltip = Вперед
guidebook-parser-error = Ошибка разбора
guidebook-error-message = Сообщение об ошибке
guidebook-monkey-unspin = Отперевернуть обезьяну
guidebook-monkey-disco = Диско обезьяна
guidebook-nested-effect-description =
    {$chance ->
        [1] { $effect }
        *[other] Есть { NATURALPERCENT($chance, 2) } шанс { $effect }
    }{ $conditionCount ->
        [0] .
        *[other] {" "}когда { $conditions }.
    }
