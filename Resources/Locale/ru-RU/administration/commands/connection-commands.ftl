cmd-grant_connect_bypass-desc = Временно разрешает пользователю подключаться без обычных проверок.
cmd-grant_connect_bypass-help = Usage: grant_connect_bypass <user> [duration minutes]
    Temporarily grants a user the ability to bypass regular connections restrictions.
    The bypass only applies to this game server and will expire after (by default) 1 hour.
    They will be able to join regardless of whitelist, panic bunker, or player cap.
cmd-grant_connect_bypass-arg-user = <пользователь>
cmd-grant_connect_bypass-arg-duration = [время в минутах]
cmd-grant_connect_bypass-invalid-args = Expected 1 or 2 arguments
cmd-grant_connect_bypass-unknown-user = Пользователь «{ $user }» не найден.
cmd-grant_connect_bypass-invalid-duration = Недопустимая длительность: «{ $duration }».
cmd-grant_connect_bypass-success = Пользователю «{ $user }» разрешено подключаться без проверок.
