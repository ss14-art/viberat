roles-antag-rev-head-name = Глава революции
roles-antag-rev-head-objective = Assume control of the station by converting people to your cause and eliminating all members of Command.
head-rev-role-greeting =
    Ты - революционер. You are tasked with removing all of Command from power through death, restraint, or conversion.
    The Syndicate has sponsored you with a flash that converts others to your cause. Beware, this won't work on those with eye protection or mindshield implants. Remember that Command and Security are implanted with mindshields as part of the hiring process.
    Вива-ла-революсьон!
head-rev-briefing =
    Use flashes to convert people to your cause.
    Kill, restrain, or convert all members of Command to take over the station.
head-rev-break-mindshield = Имплант "Щит разума" был уничтожен!
roles-antag-rev-name = Революционер
roles-antag-rev-objective = Ensure the safety of the head revolutionaries, and follow their orders to help them assume control of the station.
rev-break-control =
    { $name } { GENDER($name) ->
        [male] вспомнил, кому он верен
        [female] вспомнила, кому она верна
        [epicene] вспомнили, кому они верни
       *[neuter] вспомнило, кому оно верно
    } на самом деле!
rev-role-greeting =
    Вы - Революционер. Вам поручено защищать глав революции и помогать им захватить станцию.
    Революция должна работать вместе, чтобы убить, арестовать или конвертировать всех членов командования.
    Viva la revolución!
rev-briefing = Помогите главам революции убить, арестовать или конвертировать всех членов командования, чтобы захватить станцию.
rev-title = Революционеры
rev-description = Революционеры скрывающиеся среди экипажа стремятся обратить других на свою сторону и свергнуть командование.
rev-not-enough-ready-players = Недостаточно игроков готовы к игре! { $readyPlayersCount } игроков из необходимых { $minimumPlayers } готовы. Нельзя запустить пресет Революционеры.
rev-no-one-ready = Нет готовых игроков! Нельзя запустить пресет Революционеры.
rev-no-heads = Нет кандидатов на роль главы революции. Нельзя запустить пресет Революционеры.
rev-won = Главы революции выжили и уничтожили весь командный состав станции.
rev-lost = Все главы революции погибли, а командование выжило.
rev-stalemate = И командование и главы революции погибли. Это ничья.
rev-reverse-stalemate = И командование и главы революции выжили.
rev-headrev-count =
    { $initialCount ->
        [one] Глава революции был один:
       *[other] Глав революции было { $initialCount }:
    }
rev-headrev-name-user = [color=#5e9cff]{ $name }[/color] ([color=gray]{ $username }[/color]) конвертировал { $count } { $count ->
        [one] члена
        [few] члена
       *[other] членов
    } экипажа
rev-headrev-name = [color=#5e9cff]{ $name }[/color] конвертировал { $count } { $count ->
        [one] члена
        [few] члена
       *[other] членов
    } экипажа
rev-deconverted-title = Разконвертированы!
rev-deconverted-text =
    Со смертью последнего главы революции, революция оканчивается.
    Вы больше не революционер, так что ведите себя хорошо.
rev-deconverted-confirm = Подтвердить
