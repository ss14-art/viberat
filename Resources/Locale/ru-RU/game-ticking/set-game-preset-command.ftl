set-game-preset-command-description = Установить игровой пресет для указанного количества предстоящих раундов. Может отображать имя и описание другого пресета, чтобы обмануть игроков.
set-game-preset-command-help-text = setgamepreset <id> [количество раундов, по умолчанию 1]
set-game-preset-command-hint-1 = <id>
set-game-preset-command-hint-2 = [количество раундов]
set-game-preset-command-hint-3 = [пресет для обмана]
set-game-preset-optional-argument-not-integer = Если приведен аргумент 2, то это должно быть число.
set-game-preset-preset-error = Не удаётся найти игровой пресет "{ $preset }"
set-game-preset-decoy-error = If argument 3 is provided it must be a valid preset. Невозможно найти предустановленную игру".{$preset}"
set-game-preset-preset-set-finite =
    Установлен пресет "{ $preset }" на { $rounds ->
        [one] следующий раунд
        [few] следующие { $rounds } раунда
       *[other] следующие { $rounds } раундов
    }.
set-game-preset-preset-set-finite-with-decoy =
    Установлен пресет "{ $preset }" на { $rounds ->
        [one] следующий раунд
        [few] следующие { $rounds } раунда
       *[other] следующие { $rounds } раундов
    }, отображая в лобби { $decoy }.
